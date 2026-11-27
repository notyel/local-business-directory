# US-003 · Registro e inicio de sesión con cuenta propia

**Prioridad:** P0 · **Dependencias:** US-001, US-002 · **Actor:** visitante

## Descripción
Como visitante quiero crear una cuenta con correo y contraseña e iniciar sesión de forma segura para
guardar favoritos, escribir reseñas y registrar negocios.

## Objetivo y valor de negocio
Identificar a los usuarios con un modelo propio y controlado (sin tablas de ASP.NET Core Identity).

## Contexto y alcance
- Tablas `users`, `password_credentials`, `user_sessions`, `roles`, `user_roles`, `login_attempts`.
- Registro, inicio de sesión ("Recordarme"), cierre de sesión.
- Cookie `__Host-lbd.auth` con validación de sesión de servidor en cada petición.

## Reglas de negocio
- Correo único (comparación normalizada, sin distinción de mayúsculas).
- Contraseña de 10 a 128 caracteres, distinta del correo y fuera de la lista de contraseñas comunes.
- 5 intentos fallidos consecutivos bloquean la cuenta 15 min (el bloqueo se duplica en reincidencia,
  máx. 24 h).
- Usuarios `Blocked` o `Deleted` no pueden iniciar sesión.
- Al registrarse se envía el correo de verificación (US-004).

## Criterios de aceptación
1. Un registro válido crea el usuario con hash PBKDF2 (nunca la contraseña en claro) e inicia sesión.
2. Un correo ya registrado muestra un error de validación sin crear otro usuario.
3. Inicio de sesión correcto crea una fila en `user_sessions` y una cookie `HttpOnly; Secure; SameSite=Lax`.
4. Credenciales incorrectas muestran "Correo o contraseña incorrectos" sin revelar si el correo existe.
5. Tras 5 fallos, incluso la contraseña correcta es rechazada hasta que vence el bloqueo.
6. Cerrar sesión revoca la sesión en base de datos; reutilizar la cookie antigua no autentica.
7. Los formularios rechazan peticiones sin token antifalsificación (400).
8. Más de 10 peticiones por minuto desde una IP a los endpoints de autenticación devuelve 429.
9. `returnUrl` externo es ignorado (redirección a inicio).

## Validaciones y escenarios alternativos
- Campos vacíos o con formato inválido → errores por campo.
- Usuario bloqueado por un administrador → mensaje "Tu cuenta está suspendida".

## Requisitos técnicos
`PasswordHasher<User>` (Microsoft.Extensions.Identity.Core) con 210.000 iteraciones; cookie
authentication nativa; `RateLimiter`.

## Seguridad
Fijación de sesión, fuerza bruta, CSRF, enumeración de usuarios, redirección abierta (ver `security.md`).

## Tareas
- [x] Entidades y configuración de identidad.
- [x] `IAuthService` (registro, inicio y cierre de sesión, bloqueo).
- [x] Esquema de cookies y validación de sesión.
- [x] Vistas Registro/Ingreso, rate limiting.
- [x] Pruebas unitarias e integración.
