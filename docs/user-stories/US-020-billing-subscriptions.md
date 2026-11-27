# US-020 · Órdenes de cobro y planes de suscripción

**Prioridad:** P1 · **Dependencias:** US-011, US-008 · **Actor:** propietario, administrador

## Descripción
Como propietario quiero contratar un plan de suscripción para mi negocio y como administrador quiero
confirmar los pagos y gestionar planes.

## Objetivo y valor de negocio
Ingresos recurrentes del directorio.

## Contexto y alcance
- Planes semilla: **Gratis** (5 fotos, 5 servicios, sin estadísticas avanzadas), **Profesional**
  (COP 49.900/mes, 20 fotos, 30 servicios, estadísticas, impulso 1) y **Premium** (COP 99.900/mes,
  50 fotos, 100 servicios, estadísticas, impulso 2).
- Contratación por 1, 3, 6 o 12 meses → orden de cobro `Pending` con número `ORD-000001` e instrucciones
  de pago (cuenta configurable en `Billing:PaymentInstructions`).
- "Mis pagos": órdenes, estado y vigencias.
- Admin: órdenes con filtro, confirmar pago (método, referencia) o anular; CRUD de planes.
- Al confirmar: la suscripción se activa; si ya hay una activa del mismo plan, la nueva vigencia comienza
  al terminar la actual.
- Trabajo diario: vence suscripciones (`Expired`) y avisa por correo 7 días antes del vencimiento.

## Reglas de negocio
- El plan efectivo de un negocio es el de su suscripción `Active` vigente; si no hay, el plan
  predeterminado (Gratis).
- Al vencer un plan, el contenido que excede los límites del plan gratuito se conserva pero no se
  permite agregar más hasta cumplir el límite.
- Solo una orden pendiente de suscripción por negocio.
- Importes en COP enteros.

## Criterios de aceptación
1. Contratar crea una orden `Pending` y una suscripción `PendingPayment`.
2. Confirmar el pago activa la suscripción con las fechas correctas y envía correo.
3. El límite de fotos/servicios refleja el plan activo.
4. El trabajo de vencimiento marca `Expired` las suscripciones vencidas.
5. Anular la orden cancela la suscripción pendiente.

## Validaciones y escenarios alternativos
- Plan inactivo → no contratable.
- Confirmar una orden ya pagada → error.

## Requisitos técnicos
`IBillingService`, `IPlanLimitService`, `IPlanAdminService`, `IMaintenanceService` (ejecutado por `MaintenanceHostedService`).

## Seguridad
Solo administradores confirman pagos; auditoría de confirmaciones.

## Tareas
- [x] Entidades de planes, suscripciones y órdenes.
- [x] Servicios y trabajo de vencimiento.
- [x] Vistas de propietario y administración.
- [x] Pruebas.
