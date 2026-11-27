# US-021 · Negocios destacados

**Prioridad:** P1 · **Dependencias:** US-020, US-014 · **Actor:** propietario, administrador, visitante

## Descripción
Como propietario quiero destacar mi negocio en un ámbito geográfico por un tiempo para ganar
visibilidad.

## Objetivo y valor de negocio
Posicionamiento comercial pagado e independiente de la suscripción.

## Contexto y alcance
- Ofertas semilla: Destacado municipal 7/30 días, departamental 30 días, nacional 30 días (precios en COP,
  editables por el administrador).
- Contratación → orden `Pending` + destacado `PendingPayment`; al confirmar el pago se activa desde ese
  momento por la duración de la oferta.
- Presentación: bloque "Destacados" (máx. 3, rotación aleatoria) en resultados de búsqueda cuando el
  ámbito coincide con el filtro (municipio, departamento o nacional) y en la página de inicio
  (nacionales), con etiqueta "Destacado".
- Trabajo diario de vencimiento.

## Reglas de negocio
- Ámbito municipio/departamento = el del negocio.
- Un negocio no puede tener dos destacados activos del mismo ámbito superpuestos; la nueva vigencia se
  encadena al final de la actual.
- Solo negocios `Published` se muestran como destacados.

## Criterios de aceptación
1. Un destacado municipal activo aparece en el bloque al buscar en su municipio y no en otro municipio.
2. Un destacado vencido no aparece.
3. El negocio destacado no se repite en la lista normal de la misma página.

## Validaciones y escenarios alternativos
- Oferta inactiva → no contratable.

## Requisitos técnicos
Contratación en `IBillingService.RequestFeaturedAsync`; consulta en `IDirectoryRepository.GetFeaturedAsync` (integrada en `IDirectoryService`).

## Seguridad
Activación solo por confirmación administrativa del pago.

## Tareas
- [x] Entidades y semillas.
- [x] Servicio, contratación y vencimiento.
- [x] Integración en búsqueda e inicio.
- [x] Pruebas.
