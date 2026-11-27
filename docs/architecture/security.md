# Seguridad

## 1. Autenticación propia (sin ASP.NET Core Identity)
No se usan las tablas ni el `UserManager`/`SignInManager` de Identity. El modelo es propio
(`users`, `password_credentials`, `external_logins`, `user_sessions`, `user_tokens`, `roles`,
`user_roles`, `login_attempts`) y la emisión de la cookie usa el manejador nativo de cookies de
ASP.NET Core (`AddAuthentication().AddCookie()`).

### 1.1 Contraseñas
- Hash con `PasswordHasher<T>` de `Microsoft.Extensions.Identity.Core` (componente probado; **no** usa
  tablas de Identity): PBKDF2-HMAC-SHA512, salt aleatorio de 128 bits, **210.000 iteraciones**
  (recomendación OWASP 2023+), formato versionado que permite rehash transparente al iniciar sesión.
- Política: 10–128 caracteres, distinta del correo, no incluida en la lista de contraseñas comunes.

### 1.2 Cookies
| Atributo | Valor |
| --- | --- |
| Nombre | `__Host-lbd.auth` (prefijo `__Host-`: exige `Secure`, `Path=/` y sin dominio) |
| `HttpOnly` | Sí |
| `Secure` | Siempre |
| `SameSite` | `Lax` (permite el retorno de OAuth y navegación de nivel superior) |
| Expiración | 8 horas por defecto; 30 días con "Recordarme" |
| Renovación | Deslizante (`SlidingExpiration`) |

La cookie solo contiene el identificador del usuario, el **identificador de sesión del servidor** y el
*security stamp*. En cada petición `OnValidatePrincipal` comprueba (con caché de 30 s) que la sesión no
esté revocada ni vencida y que el usuario esté activo; si no, rechaza el principal y borra la cookie.

### 1.3 Sesiones y revocación
- Cada inicio de sesión crea una fila nueva en `user_sessions` (**previene la fijación de sesión**: la
  cookie anterior se descarta y nunca se reutiliza un identificador).
- El usuario puede ver sus sesiones activas y cerrarlas individualmente o todas excepto la actual.
- Cambiar o restablecer la contraseña, bloquear al usuario o eliminar la cuenta revoca todas las sesiones
  y rota el *security stamp*.

### 1.4 Fuerza bruta
- Bloqueo por cuenta: 5 intentos fallidos → bloqueo de 15 minutos (exponencial hasta 24 h).
- Limitación de peticiones (`Microsoft.AspNetCore.RateLimiting`) por IP en inicio de sesión, registro,
  recuperación y verificación: ventana fija de 10 peticiones/minuto.
- Registro de intentos en `login_attempts` para auditoría.
- Mensajes genéricos que no revelan si un correo existe (inicio de sesión y recuperación).

### 1.5 Recuperación de cuenta y verificación de correo
- Tokens aleatorios de 256 bits (`RandomNumberGenerator`), enviados por correo y **almacenados solo como
  hash SHA-256**; un solo uso; vigencia de 24 h (verificación) y 1 h (restablecimiento).
- Emitir un token nuevo invalida los anteriores del mismo propósito.

### 1.6 Autenticación externa
- OAuth 2.0 / OpenID Connect con los manejadores oficiales (`Google`, `MicrosoftAccount`, `Facebook`),
  con `state` y PKCE gestionados por ASP.NET Core y cookie de correlación.
- El resultado externo se guarda en un esquema de cookie temporal (`External`, 10 min) y se transforma en
  una sesión propia.
- **Vinculación automática por correo** solo si el proveedor afirma que el correo está verificado
  (Google `email_verified`, Microsoft) y la cuenta local también lo tiene verificado. En otro caso se pide
  iniciar sesión con la cuenta local y vincular desde el perfil.
- No se puede desvincular el último método de acceso.

## 2. Autorización
- Roles: `Admin`. Política `AdminOnly` para el área de administración.
- Propiedad: los servicios verifican `business.OwnerId == currentUserId` (o rol `Admin`) en cada operación
  de escritura; los controladores nunca confían en identificadores ocultos del formulario.
- Requisito de correo verificado (`EmailVerified` claim + verificación en el servicio) para registrar
  negocios y escribir reseñas.

## 3. Protección web
- **CSRF**: `AutoValidateAntiforgeryTokenAttribute` global; `AntiforgeryFormTagHelper` inserta el token en
  todo formulario POST local; las peticiones `fetch()` envían el token en el encabezado
  `RequestVerificationToken`. Cookie `__Host-lbd.af` (`SameSite=Strict`). Única excepción: el *beacon* de
  analítica (`POST /a/evento`), que no modifica datos del usuario, valida el encabezado `Origin` y está
  limitado por IP.
- **Encabezados**: `Content-Security-Policy` con *nonce* por petición para scripts, `X-Content-Type-Options:
  nosniff`, `Referrer-Policy: strict-origin-when-cross-origin`, `X-Frame-Options: DENY`/`frame-ancestors
  'none'`, `Permissions-Policy` (geolocalización solo en el propio origen), HSTS fuera de desarrollo.
- **XSS**: Razor codifica toda la salida; no se renderiza HTML del usuario. Las descripciones se muestran
  como texto con saltos de línea.
- **Redirecciones abiertas**: `returnUrl` solo se acepta si `Url.IsLocalUrl`.
- **Archivos**: solo JPEG, PNG y WebP validados por firma (magic bytes) y tamaño (≤ 5 MB); nombre
  aleatorio; se sirven desde una ruta sin ejecución con `X-Content-Type-Options: nosniff`.
- **Inyección SQL**: solo consultas LINQ o SQL parametrizado.
- **Datos personales**: la analítica usa la cookie esencial `__Host-lbd.vid` (identificador aleatorio) y guarda
  solo su HMAC-SHA256 (`Analytics:VisitorHashKey`), nunca la IP. La eliminación de cuenta anonimiza los datos personales.
- **Auditoría**: acciones administrativas y eventos de seguridad en `audit_logs`.
