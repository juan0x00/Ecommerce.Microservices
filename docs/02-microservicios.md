# Documentación de los microservicios

## Catálogo

**Propósito.** Administrar el catálogo de productos y el stock disponible. Es la fuente de verdad del inventario: ningún otro servicio modifica existencias por su cuenta.

**Tecnologías.** .NET 10, Minimal APIs, MediatR, EF Core 10, SQL Server (`CatalogDb`), Swagger y prometheus-net.

**Modelo.** `Product` con `Id`, `Name`, `Description`, `Price`, `Stock`, `IsActive`, `CreatedAtUtc` y `UpdatedAtUtc`. Las reglas viven en la entidad: `Reserve` descuenta stock y rechaza cantidades mayores a la disponibilidad, `Release` lo devuelve y `Deactivate` aplica un borrado lógico para no romper pedidos históricos.

| Método | Ruta | Uso |
| --- | --- | --- |
| GET | `/api/products?search=&page=&pageSize=` | Listado paginado de productos activos |
| GET | `/api/products/{id}` | Consulta puntual (la usa Pedidos) |
| POST | `/api/products` | Crear producto |
| PUT | `/api/products/{id}` | Actualizar nombre, descripción y precio |
| DELETE | `/api/products/{id}` | Desactivar producto |
| POST | `/api/products/{id}/reserve` | Reservar stock (la usa Pedidos) |
| POST | `/api/products/{id}/release` | Liberar stock (compensación) |

**Interacciones.** Recibe llamadas de Pedidos y del cliente. No llama a otros servicios.

**Escalabilidad.** Es el servicio con más lecturas, así que escala horizontalmente sin estado. Con varias réplicas conviene mover el stock a una fila por producto con actualización optimista (columna de versión) para evitar sobreventa entre instancias, y añadir caché de lecturas con invalidación al reservar.

## Usuarios

**Propósito.** Registrar usuarios, autenticarlos y mantener sus perfiles. Es el emisor de los JWT que consume Pedidos.

**Tecnologías.** .NET 10, Minimal APIs, MediatR, EF Core 10, SQL Server (`UsersDb`), PBKDF2, JWT Bearer y Swagger.

**Modelo.** `User` con `Id`, `FullName`, `Email` (único), `PasswordHash`, `Role`, `CreatedAtUtc` y `UpdatedAtUtc`.

| Método | Ruta | Uso |
| --- | --- | --- |
| POST | `/api/users/register` | Registro con validación de correo y contraseña mínima de 8 caracteres |
| POST | `/api/users/login` | Devuelve JWT y perfil |
| GET | `/api/users/me` | Perfil del usuario autenticado |
| PUT | `/api/users/me` | Actualización del nombre |

**Interacciones.** Recibe llamadas del cliente. Pedidos valida sus tokens sin llamarlo, gracias a la clave compartida.

**Escalabilidad.** Escala horizontalmente porque el token es autocontenido y no guarda sesión en memoria. Con varias réplicas, el cifrado de contraseñas se mantiene igual y la unicidad de correo la garantiza el índice de la base.

## Pedidos

**Propósito.** Crear pedidos, validar stock, cobrar y comunicar la confirmación. Coordina la operación distribuida y compensa cuando algo falla.

**Tecnologías.** .NET 10, Minimal APIs, MediatR, EF Core 10, SQL Server (`OrdersDb`), HttpClient con Polly, MassTransit sobre RabbitMQ y prometheus-net.

**Modelo.** `Order` con `Id`, `UserId`, `CustomerEmail`, `Status` (`Pending`, `Confirmed`, `PaymentFailed`, `Cancelled`), `Total` y sus `OrderItem` (producto, nombre, precio unitario, cantidad). La entidad controla las transiciones de estado y rechaza, por ejemplo, confirmar dos veces o cancelar un pedido ya confirmado.

| Método | Ruta | Uso |
| --- | --- | --- |
| POST | `/api/orders` | Crea el pedido; requiere JWT |
| GET | `/api/orders/{id}` | Consulta un pedido del usuario |
| GET | `/api/orders` | Lista los pedidos del usuario |
| POST | `/api/orders/{id}/cancel` | Cancela un pedido pendiente y libera stock |

**Flujo.** Valida cada producto contra el catálogo, reserva el stock línea por línea, cobra con la pasarela simulada y, si el pago se aprueba, guarda el pedido como `Confirmed` y publica `OrderConfirmed`. Si el pago se rechaza, libera todo lo reservado y guarda el pedido como `PaymentFailed`. Si una reserva intermedia falla, libera las anteriores y no crea el pedido.

**Interacciones.** Llama al catálogo por REST y publica eventos en RabbitMQ. No llama directamente a notificaciones.

**Escalabilidad.** Escala horizontalmente; la base es el recurso a vigilar. Con varias réplicas, la reserva de stock debe ser atómica en el catálogo y la publicación de eventos debería pasar por outbox para no perder mensajes.

## Notificaciones

**Propósito.** Avisar al cliente cuando su pedido queda confirmado y dejar evidencia del envío.

**Tecnologías.** .NET 10, Minimal APIs, MediatR, EF Core 10, SQL Server (`NotificationsDb`), MassTransit como consumidor, MailKit y prometheus-net.

**Modelo.** `NotificationRecord` con `Id`, `OrderId`, `Recipient`, `Subject`, `Body`, `Status` (`Pending`, `Sent`, `Failed`), `Error`, `CreatedAtUtc` y `SentAtUtc`.

| Método | Ruta | Uso |
| --- | --- | --- |
| GET | `/api/notifications` | Últimas notificaciones |
| GET | `/api/notifications/order/{orderId}` | Notificaciones de un pedido |
| POST | `/api/notifications/test` | Correo de prueba para validar SMTP |

**Interacciones.** Consume `OrderConfirmed` de la cola `order-confirmed` y envía el correo por SMTP. En local el destino es MailHog, que captura el mensaje y lo muestra en su interfaz web.

**Idempotencia.** Antes de enviar, consulta si ya existe una notificación `Sent` para ese pedido. Si RabbitMQ reentrega el evento, no se duplica el correo.

**Escalabilidad.** Escala horizontalmente; la cola reparte los mensajes entre las réplicas. El cuello de botella es el proveedor SMTP, que conviene limitar con una cuota de envío y una cola de reintentos con espera progresiva.
