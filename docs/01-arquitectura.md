# Arquitectura de la plataforma

## Alcance

La solución implementa cuatro microservicios para una plataforma básica de comercio electrónico: catálogo, usuarios, pedidos y notificaciones. Cada servicio tiene su propia base de datos, su propio ciclo de despliegue y una única responsabilidad de negocio. El alcance excluye el front-end y una pasarela de pago real; el pago se resuelve con una pasarela simulada detrás de la interfaz `IPaymentGateway`.

## Estilo arquitectónico

Se eligió una arquitectura de microservicios porque el caso exige servicios independientes con base de datos propia, despliegue autónomo y escalabilidad por servicio. Un monolito habría concentrado las cuatro responsabilidades en un solo despliegue y habría obligado a escalar todo el sistema ante un pico de pedidos, que es el escenario que el caso pide evaluar.

![Diagrama de contenedores](img/01-contenedores.png)

*Figura 1.* Contenedores de la solución y sus dependencias.

Cada servicio sigue Clean Architecture con cuatro proyectos y dependencias que apuntan hacia el dominio:

| Capa | Contenido | Depende de |
| --- | --- | --- |
| Domain | Entidades y reglas (`Product`, `Order`, `User`, `NotificationRecord`) | Nada externo |
| Application | Comandos, consultas y puertos (MediatR, DTO, `Result`) | Domain y SharedKernel |
| Infrastructure | EF Core, HttpClient con Polly, MassTransit, MailKit | Application |
| Api | Minimal APIs, Swagger, JWT, métricas, health checks | Application e Infrastructure |

![Capas de un microservicio](img/03-capas-servicio.png)

*Figura 2.* Dependencias entre capas dentro de un servicio.

La separación permite probar los casos de uso con dobles de prueba sin base de datos ni broker. Las 19 pruebas unitarias aprovechan esta propiedad.

## Comunicación

La comunicación combina dos mecanismos. Pedidos consulta y reserva stock en el catálogo por HTTP/REST porque necesita la respuesta antes de continuar con el cobro. La confirmación del pedido se publica como evento `OrderConfirmedIntegrationEvent` en RabbitMQ y el servicio de notificaciones la consume de forma asíncrona. Así, un fallo del correo no retrasa ni revierte la venta.

![Secuencia de creación de pedido](img/02-secuencia-pedido.png)

*Figura 3.* Secuencia de creación de pedido, incluido el camino de rechazo del pago.

| Interacción | Protocolo | Sincronía | Resiliencia |
| --- | --- | --- | --- |
| Cliente → servicios | HTTP/REST + JWT | Síncrona | ProblemDetails, validación de entrada |
| Pedidos → Catálogo | HTTP/REST | Síncrona | Polly: 3 reintentos exponenciales con jitter, circuit breaker y timeout de 3 s |
| Pedidos → Notificaciones | RabbitMQ (MassTransit) | Asíncrona | Reintentos del consumidor (3 cada 2 s) y cola de errores |
| Notificaciones → SMTP | SMTP (MailKit) | Síncrona | Registro del fallo y reintento del mensaje por MassTransit |

El pipeline de Polly se configura en `Orders.Infrastructure/DependencyInjection.cs`. Los reintentos usan espera exponencial con jitter y un máximo de tres intentos; el circuit breaker se abre cuando la mitad de las muestras de 10 segundos fallan, con un mínimo de cinco llamadas; el timeout corta a los 3 segundos. El cliente aplica además un fallback explícito: si el catálogo no responde, devuelve `null` o `false` y el pedido falla con un mensaje controlado en lugar de propagar la excepción.

## Datos

Cada servicio administra su base de datos y ningún otro servicio la consulta directamente. En Docker Compose los cuatro esquemas viven en una sola instancia de SQL Server para reducir el consumo del entorno, pero son bases separadas (`CatalogDb`, `UsersDb`, `OrdersDb`, `NotificationsDb`). En producción correspondería una instancia por servicio o, como mínimo, credenciales y respaldos independientes.

El esquema se crea con `EnsureCreated` al arrancar, con reintentos cada tres segundos porque el contenedor de SQL Server tarda en aceptar conexiones. Esta decisión simplifica la entrega; un entorno productivo usaría migraciones versionadas.

## Seguridad

El servicio de usuarios emite JWT firmados con HMAC-SHA256. El token incluye `sub`, `email`, `name`, `role` y `jti`, y vence a los 60 minutos. Pedidos valida el mismo token con la clave, el emisor y la audiencia compartidos, y toma el identificador y el correo de los claims, sin una llamada adicional al servicio de usuarios. Las contraseñas se guardan con PBKDF2-SHA256, 100,000 iteraciones y sal aleatoria de 16 bytes por usuario; la comparación usa tiempo constante.

Los endpoints de pedidos exigen autenticación. Un pedido solo es visible para su dueño: la consulta filtra por `UserId` y devuelve 404 cuando el pedido pertenece a otro usuario, para no revelar su existencia.

## Observabilidad

Cada servicio expone `/health` (incluye la verificación de base de datos) y `/metrics` en formato Prometheus. `prometheus-net` registra automáticamente latencia y conteo de peticiones por código de respuesta, y cada servicio añade contadores de negocio: pedidos confirmados y fallidos, conflictos de stock, logins rechazados y correos enviados.

Los errores se devuelven como ProblemDetails (RFC 7807) con un `traceId`, lo que facilita correlacionar una respuesta con el log del servicio.

## Decisiones registradas

| ADR | Decisión | Alternativa descartada |
| --- | --- | --- |
| 0001 | Microservicios con base de datos por servicio | Monolito modular |
| 0002 | Clean Architecture y CQRS con MediatR | Controladores con lógica en el endpoint |
| 0003 | REST para stock y eventos para notificaciones | Todo REST o todo mensajería |
| 0004 | Polly para resiliencia HTTP | Reintentos manuales |
| 0005 | MailKit con MailHog para correo | Envío a un proveedor real desde el primer día |

El detalle está en `docs/adr/`.

## Riesgos y evolución

El riesgo principal es la entrega del evento: se publica después de guardar el pedido, así que una caída de RabbitMQ en ese instante deja la venta confirmada sin correo. El patrón outbox transaccional, con una tabla de mensajes pendientes publicada por un proceso aparte, cierra esa brecha. Otros riesgos son la dependencia de una única instancia de SQL Server y la ausencia de una API Gateway que centralice autenticación, cuotas y trazabilidad; ambas se resuelven con infraestructura, sin cambiar el código de los servicios.
