# ADR 0004: Polly para la resiliencia HTTP

## Contexto

El caso pide retry y fallback en la comunicación entre servicios. La llamada de Pedidos al Catálogo es la más crítica.

## Decisión

Configurar un pipeline de Polly con tres reintentos exponenciales con jitter, circuit breaker, timeout de 3 segundos y un fallback explícito en el cliente del catálogo.

## Consecuencias

Los fallos transitorios se recuperan sin intervención y el circuit breaker evita martillar un servicio caído. El fallback convierte la excepción en un resultado controlado que el caso de uso traduce a un error 409 con mensaje claro. El costo es que un reintento alarga la respuesta; el timeout acota ese efecto.
