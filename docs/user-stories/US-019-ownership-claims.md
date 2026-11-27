# US-019 · Reclamación de propiedad

**Prioridad:** P1 · **Dependencias:** US-010, US-008 · **Actor:** usuario con correo verificado,
administrador

## Descripción
Como dueño real de un negocio registrado por otra persona quiero reclamar su propiedad para
administrarlo.

## Objetivo y valor de negocio
Resolver el conflicto natural del registro libre y atraer a los dueños reales (potenciales clientes de
pago).

## Contexto y alcance
- Botón "¿Es tu negocio?" en la ficha.
- Solicitud: cargo/relación con el negocio, teléfono de contacto, evidencia (texto: NIT, registro
  mercantil, enlace a redes oficiales…).
- Cola administrativa: aprobar o rechazar con nota.
- Correo al solicitante con el resultado y al propietario anterior si lo hay.

## Reglas de negocio
- No se puede reclamar un negocio propio.
- Una solicitud pendiente por usuario y negocio.
- Aprobar transfiere la propiedad, rechaza automáticamente las demás solicitudes pendientes del mismo
  negocio y, si estaba `Unpublished` por falta de dueño, lo deja publicado.

## Criterios de aceptación
1. Tras aprobar, el solicitante ve el negocio en "Mis negocios" y el anterior dueño ya no puede editarlo.
2. Una segunda solicitud pendiente del mismo usuario es rechazada.
3. Las solicitudes y resoluciones quedan auditadas.

## Validaciones y escenarios alternativos
- Correo no verificado → se redirige a verificación.

## Requisitos técnicos
`IOwnershipClaimService`.

## Seguridad
Revisión humana obligatoria; auditoría.

## Tareas
- [x] Entidad y servicio.
- [x] Formulario y cola administrativa.
- [x] Pruebas.
