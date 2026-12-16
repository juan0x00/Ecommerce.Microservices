# ADR 0001: microservicios con base de datos propia

## Contexto

El caso exige cuatro servicios con lógica y base de datos independientes, y pide evaluar la escalabilidad horizontal ante picos de pedidos.

## Decisión

Dividir la plataforma en cuatro microservicios (Catálogo, Usuarios, Pedidos, Notificaciones), cada uno con su propio esquema de base de datos y su propio despliegue.

## Consecuencias

Cada servicio escala y se despliega por separado, y un fallo del correo no afecta la venta. Como contrapartida aumentan la complejidad operativa, la latencia entre servicios y la necesidad de tolerancia a fallos, que se cubre con Polly y con eventos. La consistencia entre servicios deja de ser transaccional y pasa a resolverse con compensaciones.
