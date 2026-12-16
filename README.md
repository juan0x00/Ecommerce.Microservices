# Plataforma de comercio electrónico con microservicios (.NET 10)

Implementación del Caso Práctico 103 de la asignatura Arquitectura de Software (MIS 103). Cuatro microservicios independientes, cada uno con su propia base de datos, Clean Architecture, CQRS con MediatR, resiliencia HTTP con Polly, mensajería asíncrona con RabbitMQ y notificaciones por correo con MailKit.

## Servicios

| Servicio | Puerto | Base de datos | Responsabilidad |
| --- | --- | --- | --- |
| Catálogo (`Ecommerce.Catalog.Api`) | 8081 | CatalogDb | CRUD de productos y reserva/liberación de stock |
| Usuarios (`Ecommerce.Users.Api`) | 8082 | UsersDb | Registro, login con JWT y perfiles |
| Pedidos (`Ecommerce.Orders.Api`) | 8083 | OrdersDb | Creación y estado de pedidos, validación de stock, pago simulado y publicación de eventos |
| Notificaciones (`Ecommerce.Notifications.Api`) | 8084 | NotificationsDb | Consume `OrderConfirmed` y envía correos por SMTP |

Infraestructura de apoyo: SQL Server 2022, RabbitMQ 3.13, MailHog (captura de correos) y Prometheus.

## Arquitectura

![Diagrama de contenedores](docs/img/01-contenedores.png)

Cada servicio sigue la misma estructura de capas, con dependencias que apuntan hacia el dominio:

```
Ecommerce.<Servicio>.Domain          Entidades y reglas de negocio (sin dependencias externas)
Ecommerce.<Servicio>.Application     Casos de uso (MediatR), DTO y puertos
Ecommerce.<Servicio>.Infrastructure  EF Core, HttpClient + Polly, MassTransit, MailKit
Ecommerce.<Servicio>.Api             Minimal APIs, Swagger, JWT, métricas y health checks
```

Diagramas adicionales en `docs/img/`: secuencia de creación de pedido, capas de un servicio y despliegue en Docker Compose.

## Documentación

| Documento | Contenido |
| --- | --- |
| `docs/Informe_Caso_Practico_103.docx` (y su versión en PDF) | Informe de evaluación con portada oficial, APA 7, figuras y tablas de pruebas y métricas |
| `docs/01-arquitectura.md` | Visión de la arquitectura, comunicación, resiliencia, seguridad y decisiones |
| `docs/02-microservicios.md` | Ficha de cada servicio: propósito, tecnologías, endpoints, interacciones y escalabilidad |
| `docs/adr/` | Registro de decisiones de arquitectura (microservicios, CQRS, REST y eventos, Polly, MailKit) |
| `docs/evidencias/prueba-e2e.txt` | Salida de la prueba de extremo a extremo y métricas capturadas |

## Requisitos

- Docker Desktop o Docker Engine con Compose v2.
- Opcional para desarrollo sin contenedores: .NET SDK 10.0.

## Puesta en marcha

```bash
cp .env.example .env          # ajuste la contraseña de SQL Server y la clave JWT
docker compose up --build     # primera ejecución: compila las cuatro imágenes
```

Cuando los contenedores estén saludables:

| Recurso | URL |
| --- | --- |
| Catálogo (Swagger) | http://localhost:8081/swagger |
| Usuarios (Swagger) | http://localhost:8082/swagger |
| Pedidos (Swagger) | http://localhost:8083/swagger |
| Notificaciones (Swagger) | http://localhost:8084/swagger |
| Correos capturados (MailHog) | http://localhost:8025 |
| RabbitMQ (consola) | http://localhost:15672 (guest / guest) |
| Prometheus | http://localhost:9090 |

Cada servicio expone además `/health` y `/metrics`.

## Flujo de prueba

```bash
# 1. Crear un producto
curl -X POST http://localhost:8081/api/products \
  -H "Content-Type: application/json" \
  -d '{"name":"Laptop Pro 14","description":"16GB RAM","price":1500,"stock":5}'

# 2. Registrar usuario y obtener token
curl -X POST http://localhost:8082/api/users/register \
  -H "Content-Type: application/json" \
  -d '{"fullName":"Juan Coronado","email":"juan@correo.com","password":"Password123"}'

TOKEN=$(curl -s -X POST http://localhost:8082/api/users/login \
  -H "Content-Type: application/json" \
  -d '{"email":"juan@correo.com","password":"Password123"}' | jq -r .accessToken)

# 3. Crear pedido (reemplace PRODUCT_ID por el id devuelto en el paso 1)
curl -X POST http://localhost:8083/api/orders \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{"items":[{"productId":"PRODUCT_ID","quantity":2}]}'

# 4. Ver el correo en MailHog y la notificación registrada
curl http://localhost:8084/api/notifications/order/ORDER_ID
```

Casos de rechazo incluidos en la simulación: un correo terminado en `@rechazo.test` o un total mayor a 50,000 hace que la pasarela simulada rechace el pago; el pedido queda en `PaymentFailed` y el stock reservado se libera.


## Flujo de prueba EJECUTE ESTE FLUJO DE PRUEBAS EN CASO DE QUE EL PRIMERO NO FUNCIONE
# ============================================================
# 1. Crear un producto (Products API :8081)
# ============================================================
$productBody = @{
    name        = "Laptop Pro 14"
    description = "16GB RAM"
    price       = 1500
    stock       = 5
} | ConvertTo-Json

$product = Invoke-RestMethod -Uri "http://localhost:8081/api/products" `
                             -Method Post `
                             -ContentType "application/json" `
                             -Body $productBody

$PRODUCT_ID = $product.id
Write-Host "Producto creado: $PRODUCT_ID" -ForegroundColor Green


# ============================================================
# 2. Registrar usuario (Users API :8082)
# ============================================================
$registerBody = @{
    fullName = "Juan Coronado"
    email    = "juan@correo.com"
    password = "Password123"
} | ConvertTo-Json

Invoke-RestMethod -Uri "http://localhost:8082/api/users/register" `
                  -Method Post `
                  -ContentType "application/json" `
                  -Body $registerBody | Out-Null

Write-Host "Usuario registrado." -ForegroundColor Green


# ============================================================
# 3. Login y obtener el token
# ============================================================
$loginBody = @{
    email    = "juan@correo.com"
    password = "Password123"
} | ConvertTo-Json

$login = Invoke-RestMethod -Uri "http://localhost:8082/api/users/login" `
                           -Method Post `
                           -ContentType "application/json" `
                           -Body $loginBody

$TOKEN = $login.accessToken
Write-Host "Token obtenido (primeros 20 chars): $($TOKEN.Substring(0,20))..." -ForegroundColor Green


# ============================================================
# 4. Crear pedido (Orders API :8083)
# ============================================================
$orderBody = @{
    items = @(
        @{
            productId = $PRODUCT_ID
            quantity  = 2
        }
    )
} | ConvertTo-Json -Depth 5

$order = Invoke-RestMethod -Uri "http://localhost:8083/api/orders" `
                           -Method Post `
                           -Headers @{ Authorization = "Bearer $TOKEN" } `
                           -ContentType "application/json" `
                           -Body $orderBody

$ORDER_ID = $order.id
Write-Host "Pedido creado: $ORDER_ID  (status=$($order.status), total=$($order.total))" -ForegroundColor Green


# ============================================================
# 5. Ver la notificación registrada (Notifications API :8084)
# ============================================================
$notification = Invoke-RestMethod -Uri "http://localhost:8084/api/notifications/order/$ORDER_ID" `
                                  -Headers @{ Authorization = "Bearer $TOKEN" }

$notification | Format-List

## Pruebas

```bash
dotnet test     # 19 pruebas unitarias (xUnit + Moq)
```

Las pruebas cubren reglas de dominio, validaciones de casos de uso y las compensaciones de la saga de pedidos (liberación de stock cuando el pago falla o cuando una reserva intermedia falla).

La prueba de integración de extremo a extremo está en `docs/evidencias/prueba-e2e.txt`: 18 verificaciones ejecutadas contra los cuatro servicios en ejecución (registro, login, JWT, pedido confirmado, evento consumido, correo enviado, stock insuficiente y compensación por pago rechazado).

## Métricas

`prometheus-net` expone en `/metrics` la latencia y el conteo de peticiones HTTP por código de respuesta, además de métricas de negocio:

| Métrica | Significado |
| --- | --- |
| `catalog_products_created_total` | Productos creados |
| `catalog_stock_conflicts_total` | Reservas rechazadas por falta de stock |
| `users_registered_total` | Usuarios registrados |
| `users_login_failures_total` | Logins rechazados |
| `orders_created_total` | Pedidos confirmados |
| `orders_failed_total` | Pedidos rechazados por stock, catálogo o pago |
| `orders_cancelled_total` | Pedidos cancelados |
| `notifications_sent_total` | Correos enviados |
| `notifications_failed_total` | Correos fallidos |

## Decisiones de diseño

| Decisión | Motivo |
| --- | --- |
| Base de datos por servicio | Evita el acoplamiento por datos y permite evolucionar el esquema de cada servicio sin coordinar con los demás. En el compose comparten una instancia de SQL Server para simplificar el entorno, pero con bases separadas. |
| REST para consultas y eventos para notificar | La consulta de catálogo necesita respuesta inmediata (REST + Polly); la notificación admite latencia y se desacopla con RabbitMQ. |
| Polly con reintentos, circuit breaker y timeout | Evita fallos en cascada cuando el catálogo se degrada y libera rápido al cliente cuando el circuito está abierto. |
| Compensación manual en pedidos | Sin coordinador de sagas, el caso se resuelve liberando el stock reservado cuando el pago falla. |
| MailKit + MailHog | MailKit envía correo SMTP real; MailHog lo captura sin salir a Internet, lo que permite verificar el envío sin cuentas externas. |
| JWT emitido por Usuarios | Pedidos valida el mismo token con la clave compartida y toma `sub` y `email` de los claims, sin una llamada extra. |

## Modo SQLite para pruebas locales

Los servicios aceptan `Database__Provider=Sqlite` y una cadena `Data Source=archivo.db`. Sirve para ejecutar la solución en equipos sin SQL Server (por ejemplo ARM, donde SQL Server no tiene build para Linux) o para pruebas rápidas. La entrega con Docker usa SQL Server por defecto.

## Limitaciones y siguientes pasos

- El evento `OrderConfirmed` se publica después del `SaveChanges`. Si RabbitMQ cae justo en ese instante, el pedido queda confirmado sin notificación. La solución estándar es el patrón outbox transaccional.
- El pago es simulado; la interfaz `IPaymentGateway` permite sustituirlo por una pasarela real.
- El API Gateway no se incluyó: los servicios exponen sus propios puertos. Con un gateway (YARP u Ocelot) se centralizarían autenticación, cuotas y trazabilidad.
- No hay migraciones de EF Core: el esquema se crea con `EnsureCreated` para simplificar el arranque. En un entorno productivo correspondería migraciones versionadas.
