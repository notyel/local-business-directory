# US-005 · Autenticación externa (Google, Microsoft, Facebook)

**Prioridad:** P1 · **Dependencias:** US-003 · **Actor:** visitante

## Descripción
Como visitante quiero ingresar con mi cuenta de Google u otra red para no crear otra contraseña.

## Objetivo y valor de negocio
Reducir la fricción de registro y aumentar la conversión a usuarios activos.

## Contexto y alcance
- Tabla `external_logins` (provider, provider_key, provider_email).
- Proveedores habilitados solo si tienen `ClientId`/`ClientSecret` configurados.
- Vincular y desvincular proveedores desde el perfil.

## Reglas de negocio
- Si existe un `external_login` para (proveedor, clave) → inicia sesión con ese usuario.
- Si no existe y el correo del proveedor está verificado y coincide con un usuario local verificado →
  se vincula automáticamente.
- Si el correo coincide con una cuenta local no verificada o el proveedor no garantiza la verificación →
  se pide iniciar sesión con la cuenta local y vincular desde el perfil.
- Si el correo no existe → se crea un usuario nuevo (correo verificado si el proveedor lo garantiza).
- No se puede desvincular el último método de acceso (sin contraseña y un solo proveedor).

## Criterios de aceptación
1. Los botones de proveedor aparecen solo para los proveedores configurados.
2. El retorno del proveedor crea una sesión propia (`user_sessions.auth_method = <proveedor>`).
3. La lógica de vinculación cumple las reglas anteriores (probada con un esquema de prueba).
4. Desvincular el último método muestra un error.

## Validaciones y escenarios alternativos
- El usuario cancela en el proveedor → regresa al ingreso con un mensaje.
- Usuario bloqueado → no inicia sesión.

## Requisitos técnicos
`Microsoft.AspNetCore.Authentication.Google`, `.MicrosoftAccount`, `.Facebook`; esquema temporal
`External`.

## Seguridad
`state`, PKCE y cookie de correlación de los manejadores oficiales; sin vinculación automática insegura.

## Tareas
- [x] Entidad `ExternalLogin` y `IExternalAuthService`.
- [x] Registro condicional de proveedores y controlador de retorno.
- [x] Gestión de proveedores vinculados en el perfil.
- [x] Pruebas con proveedor simulado en integración (esquema de autenticación de prueba).
