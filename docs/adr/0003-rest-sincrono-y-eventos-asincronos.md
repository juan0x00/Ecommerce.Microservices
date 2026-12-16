# ADR 0003: REST para stock y eventos para notificaciones

## Contexto

El pedido necesita conocer el stock antes de cobrar, mientras que el correo puede llegar unos segundos después.

## Decisión

Usar HTTP/REST entre Pedidos y Catálogo, y publicar `OrderConfirmedIntegrationEvent` en RabbitMQ para que Notificaciones lo consuma de forma asíncrona.

## Consecuencias

La reserva de stock es inmediata y el usuario recibe la respuesta en una sola llamada. El correo no bloquea la venta ni la revierte si falla, y el consumidor puede reintentar. El riesgo es que el evento se pierda si el broker cae justo después de guardar el pedido; el patrón outbox lo mitiga.
