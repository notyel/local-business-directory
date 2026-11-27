# US-004 · Verificación de correo y recuperación de cuenta

**Prioridad:** P0 · **Dependencias:** US-003 · **Actor:** usuario registrado

## Descripción
Como usuario quiero verificar mi correo y poder restablecer mi contraseña si la olvido.

## Objetivo y valor de negocio
La verificación es requisito para registrar negocios y reseñar (autenticidad); la recuperación evita la
pérdida de cuentas.

## Contexto y alcance
- Tabla `user_tokens` con propósito, hash SHA-256, vencimiento y consumo.
- Flujos: verificar correo (enlace), reenviar verificación, "olvidé mi contraseña", restablecer.

## Reglas de negocio
- Token de verificación válido 24 h; de restablecimiento 1 h; un solo uso.
- Emitir un token invalida los anteriores pendientes del mismo propósito.
- "Olvidé mi contraseña" siempre muestra el mismo mensaje exista o no el correo.
- Restablecer la contraseña revoca todas las sesiones, rota el security stamp y desbloquea la cuenta.
- Restablecer la contraseña de una cuenta solo externa crea su credencial local.

## Criterios de aceptación
1. El enlace de verificación marca `email_verified_at` y muestra confirmación.
2. Un token usado, vencido o alterado muestra "Enlace inválido o vencido".
3. El usuario no verificado ve un aviso con la opción de reenviar el correo.
4. Tras restablecer la contraseña, las sesiones previas quedan revocadas y la nueva contraseña funciona.
5. Los tokens nunca se guardan en claro.

## Validaciones y escenarios alternativos
- Nueva contraseña que no cumple la política → error por campo.
- Usuario bloqueado: puede restablecer pero sigue sin poder ingresar.

## Requisitos técnicos
`IAccountRecoveryService`, `SecureTokens` (`RandomNumberGenerator`, `SHA256`), plantillas de correo (US-002).

## Seguridad
Tokens de 256 bits, comparación por hash, limitación de peticiones.

## Tareas
- [x] Entidad `UserToken` e `IAccountRecoveryService`.
- [x] Flujos y vistas de verificación y restablecimiento.
- [x] Pruebas de integración de extremo a extremo (lectura del correo del outbox).
