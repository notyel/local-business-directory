# US-016 · Reseñas y calificaciones

**Prioridad:** P0 · **Dependencias:** US-013 · **Actor:** usuario con correo verificado

## Descripción
Como usuario quiero calificar un negocio con estrellas y dejar un comentario, y poder editarlo o
eliminarlo después.

## Objetivo y valor de negocio
Reputación confiable que ayuda a decidir y motiva a los negocios a mejorar.

## Contexto y alcance
- Formulario en la ficha: calificación 1–5 (obligatoria) y comentario (20–2.000 caracteres).
- Una reseña por usuario y negocio; si ya existe se muestra en modo edición.
- Listado paginado (10) con orden: recientes, mejor, peor calificación; distribución por estrellas.
- "Mis reseñas" en el perfil.
- Notificación por correo al propietario cuando recibe una reseña nueva.

## Reglas de negocio
- Requiere correo verificado.
- El propietario no puede reseñar su negocio.
- Editar actualiza `edited_at` y muestra "(editada)".
- Promedio y cantidad se recalculan solo con reseñas `Published`, en la misma transacción.
- Máximo 10 reseñas nuevas por usuario cada 24 h (antispam).

## Criterios de aceptación
1. Crear una reseña actualiza `rating_average` y `review_count` del negocio.
2. Una segunda reseña del mismo usuario para el mismo negocio actualiza la existente (no se duplica; la
   base de datos tiene índice único).
3. El propietario recibe 400/mensaje al intentar reseñar su negocio.
4. Eliminar la reseña recalcula el promedio.
5. Las reseñas ocultas por moderación no se muestran ni cuentan.

## Validaciones y escenarios alternativos
- Calificación fuera de 1–5 o comentario corto → errores de validación.

## Requisitos técnicos
`IReviewService`; paginación y orden de reseñas por enlaces en la ficha.

## Seguridad
Texto plano codificado; CSRF; antispam.

## Tareas
- [x] Entidad, configuración e índice único.
- [x] Servicio de reseñas con recálculo.
- [x] Vistas y notificación.
- [x] Pruebas.
