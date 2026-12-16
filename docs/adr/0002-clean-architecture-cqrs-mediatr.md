# ADR 0002: Clean Architecture con CQRS y MediatR

## Contexto

Se necesitan casos de uso probables de forma aislada y un código que resista el cambio, con pruebas unitarias obligatorias.

## Decisión

Organizar cada servicio en cuatro capas (Domain, Application, Infrastructure, Api) con dependencias hacia el dominio, y separar lecturas de escrituras mediante comandos y consultas despachados por MediatR.

## Consecuencias

Las pruebas cubren los casos de uso con dobles de prueba, sin base de datos ni broker. Cada caso de uso queda en un archivo pequeño y con una sola responsabilidad. El costo es más archivos por operación y un salto indirecto al leer el código, que se compensa con nombres explícitos como `CreateOrder` o `ReserveStock`.
