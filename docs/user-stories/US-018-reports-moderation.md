# US-018 · Reportes y moderación

**Prioridad:** P0 · **Dependencias:** US-016, US-008 · **Actor:** usuario registrado, administrador

## Descripción
Como usuario quiero reportar negocios o reseñas inapropiadas y como administrador quiero revisar los
reportes y moderar el contenido.

## Objetivo y valor de negocio
Mantener la calidad y confiabilidad de un directorio de registro libre.

## Contexto y alcance
- Reportar negocio: motivo (información falsa, duplicado, cerrado permanentemente, contenido
  inapropiado, fraude, otro) + detalle.
- Reportar reseña: motivo (ofensiva, spam, conflicto de interés, falsa, otro) + detalle.
- Cola administrativa de reportes abiertos con acciones: descartar, resolver; y acciones sobre el
  contenido: ocultar/restaurar reseña, suspender/restaurar/verificar/eliminar negocio, aprobar negocio
  `UnderReview`.
- Moderación directa de negocios y reseñas desde el área de administración (listados con filtros).
- Notificación al propietario cuando su negocio es suspendido o aprobado.

## Reglas de negocio
- Un usuario solo puede tener un reporte abierto por elemento.
- Resolver un reporte registra quién, cuándo y la nota; acción auditada.
- Suspender exige un motivo, visible para el propietario.

## Criterios de aceptación
1. Un segundo reporte abierto del mismo usuario sobre el mismo elemento es rechazado.
2. Ocultar una reseña la quita de la ficha y recalcula el promedio.
3. Suspender un negocio lo saca de la búsqueda y la ficha devuelve 404 para visitantes.
4. Aprobar un negocio `UnderReview` lo publica.
5. Cada acción queda en la auditoría.

## Validaciones y escenarios alternativos
- Reportar el propio negocio → no permitido.

## Requisitos técnicos
`IReportService`, `IModerationService`.

## Seguridad
Solo administradores moderan; CSRF; auditoría.

## Tareas
- [x] Entidad `Report` y servicio.
- [x] Formularios de reporte.
- [x] Cola y moderación administrativa.
- [x] Pruebas.
