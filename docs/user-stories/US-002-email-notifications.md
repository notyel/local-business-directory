# US-002 · Notificaciones por correo

**Prioridad:** P0 · **Dependencias:** US-001 · **Actor:** sistema

## Descripción
Como plataforma quiero enviar correos transaccionales confiables para comunicar verificaciones,
recuperaciones de cuenta y eventos del negocio.

## Objetivo y valor de negocio
Garantizar que ninguna notificación se pierda por fallos transitorios del servidor SMTP y desacoplar el
envío de la petición web.

## Contexto y alcance
- Patrón *outbox*: los servicios encolan `email_messages` en la misma transacción del caso de uso.
- `EmailDispatcherService` (BackgroundService) envía pendientes cada 10 s con reintentos exponenciales
  (máx. 5).
- Transporte SMTP (MailKit) si `Email:Smtp:Host` está configurado; si no, escribe archivos `.eml` en
  `App_Data/mail` (desarrollo).
- Plantillas HTML + texto plano con la marca del directorio.

## Reglas de negocio
- Un correo fallido 5 veces queda en `Failed` con el último error.
- El contenido dinámico siempre se codifica en HTML.

## Criterios de aceptación
1. Al encolar un correo queda `Pending`; tras el ciclo del despachador queda `Sent` con `sent_at`.
2. Si el transporte falla, `attempts` aumenta y `next_attempt_at` se pospone.
3. Sin SMTP configurado, se genera un archivo `.eml` legible.
4. Las plantillas codifican caracteres HTML de los datos del usuario.

## Validaciones y escenarios alternativos
- Dirección de destino inválida: el servicio rechaza el encolado.

## Requisitos técnicos
MailKit, `IEmailQueue` e `IEmailTransport` (Application), `MailKitEmailTransport` y `EmailDispatcherHostedService` (Infrastructure).

## Seguridad
Credenciales SMTP solo por configuración segura; TLS (`StartTls`/`SslOnConnect`).

## Tareas
- [x] Entidad y configuración `EmailMessage`.
- [x] `IEmailQueue`, plantillas y transporte SMTP/archivo.
- [x] Despachador en segundo plano con reintentos.
- [x] Pruebas.
