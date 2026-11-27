# US-006 · Perfil, sesiones activas y eliminación de cuenta

**Prioridad:** P1 · **Dependencias:** US-003, US-004, US-005 · **Actor:** usuario registrado

## Descripción
Como usuario quiero administrar mi perfil, mi contraseña, mis sesiones abiertas y poder eliminar mi
cuenta.

## Objetivo y valor de negocio
Control y transparencia sobre la cuenta; cumplimiento de la Ley 1581 de 2012 (habeas data).

## Contexto y alcance
- Editar nombre visible.
- Cambiar contraseña (o crearla si la cuenta es solo externa).
- Ver sesiones activas (dispositivo, IP, último uso) y cerrarlas una a una o todas excepto la actual.
- Proveedores externos vinculados (US-005).
- Eliminar cuenta con confirmación de contraseña (o frase de confirmación si no tiene contraseña).

## Reglas de negocio
- Cambiar la contraseña exige la actual y revoca las demás sesiones.
- Eliminar la cuenta: estado `Deleted`, anonimiza correo y nombre, borra credenciales, logins externos,
  favoritos y reseñas (recalculando promedios), revoca sesiones. Sus negocios quedan sin propietario y
  `Unpublished` (pueden reclamarse).

## Criterios de aceptación
1. El nombre visible actualizado se muestra en el encabezado.
2. Contraseña actual incorrecta → error; correcta → sesiones restantes revocadas excepto la actual.
3. Cerrar una sesión desde la lista invalida esa cookie en la siguiente petición.
4. Tras eliminar la cuenta no es posible iniciar sesión y el correo puede registrarse de nuevo.

## Validaciones y escenarios alternativos
- Intentar cerrar una sesión ajena → no encontrada.

## Requisitos técnicos
`IProfileService` (perfil, contraseña, sesiones y eliminación), `IUserDataEraser`.

## Seguridad
Reautenticación para acciones sensibles; anonimización irreversible.

## Tareas
- [x] Servicios de perfil y sesiones.
- [x] Vistas de perfil, seguridad y sesiones.
- [x] Pruebas.
