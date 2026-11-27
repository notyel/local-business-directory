# US-008 · Administración base: panel, usuarios y auditoría

**Prioridad:** P0 · **Dependencias:** US-003 · **Actor:** administrador

## Descripción
Como administrador quiero un panel para ver el estado del directorio, gestionar usuarios y consultar la
auditoría de acciones.

## Objetivo y valor de negocio
Control operativo del directorio y trazabilidad de acciones sensibles.

## Contexto y alcance
- Área `Admin` protegida con la política `AdminOnly`.
- Panel con indicadores: usuarios, negocios por estado, reportes abiertos, reclamaciones pendientes,
  órdenes pendientes.
- Usuarios: búsqueda, paginación, bloquear/desbloquear (revoca sesiones), otorgar/quitar rol `Admin`.
- Auditoría: listado filtrable de `audit_logs`.
- Arranque: los correos de `Bootstrap:AdminEmails` reciben el rol `Admin` al iniciar la aplicación si
  existen y están verificados.

## Reglas de negocio
- Un administrador no puede bloquearse ni quitarse el rol a sí mismo.
- Debe existir siempre al menos un administrador activo.
- Toda acción administrativa genera un registro de auditoría.

## Criterios de aceptación
1. Un usuario sin rol `Admin` recibe 403 en `/admin`; un anónimo es redirigido al ingreso.
2. Bloquear un usuario revoca sus sesiones activas inmediatamente.
3. La auditoría muestra quién, qué, cuándo y sobre qué entidad.

## Validaciones y escenarios alternativos
- Intentar quitar el rol al último administrador → error.

## Requisitos técnicos
`IAdminUserService`, `IAuditService`, `IAdminDashboardService`.

## Seguridad
Autorización por política, CSRF, auditoría.

## Tareas
- [x] Política, layout de administración y panel.
- [x] Gestión de usuarios y roles.
- [x] Auditoría y arranque de administradores.
- [x] Pruebas.
