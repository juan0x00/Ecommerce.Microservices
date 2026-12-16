# ADR 0005: MailKit con MailHog para el correo

## Contexto

El caso permite notificaciones por correo o simuladas. No conviene depender de un proveedor real durante el desarrollo ni en las pruebas.

## Decisión

Enviar correos con MailKit detrás de la interfaz `IEmailSender`. En desarrollo y en Docker Compose el destino es MailHog, un servidor SMTP que captura los mensajes y los muestra en una interfaz web en el puerto 8025. En pruebas se sustituye por un doble con Moq.

## Consecuencias

El código de envío es el de producción y solo cambia la configuración SMTP, lo que permite pasar a un proveedor real sin tocar el dominio. MailHog muestra el HTML tal como lo vería el cliente. La alternativa smtp4dev ofrece lo mismo con interfaz más completa; Papercut es más ligero pero solo para Windows.
