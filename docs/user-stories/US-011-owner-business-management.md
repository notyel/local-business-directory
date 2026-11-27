# US-011 · Gestión del negocio por el propietario

**Prioridad:** P0 · **Dependencias:** US-010 · **Actor:** propietario (usuario dueño del negocio)

## Descripción
Como propietario quiero editar la información de mi negocio, sus horarios, excepciones y servicios, y
poder despublicarlo o volver a publicarlo.

## Objetivo y valor de negocio
Fichas actualizadas y confiables, que es el principal valor para los visitantes.

## Contexto y alcance
- "Mis negocios": listado con estado, calificación y accesos de gestión.
- Edición de datos (mismas validaciones del registro). Cambiar el nombre regenera el *slug* y guarda el
  anterior en `business_slug_history` (redirección 301).
- Horarios semanales: varios intervalos por día, intervalos que cruzan medianoche, "cerrado".
- Excepciones por fecha (festivos, cierres temporales, horario especial).
- Servicios/productos: nombre, descripción, precio desde (COP), orden; límite según plan.
- Despublicar/republicar (no aplica a `Suspended` ni `UnderReview`).

## Reglas de negocio
- Solo el propietario (o un administrador) puede editar.
- Intervalos de un mismo día no pueden solaparse; máximo 3 intervalos por día.
- Excepciones solo para fechas presentes o futuras (máx. 365 días adelante).
- Límite de servicios: según plan activo (Gratis 5, Profesional 30, Premium 100).
- Cálculo de "Abierto ahora" en zona `America/Bogota`, considerando excepciones y cruces de medianoche.

## Criterios de aceptación
1. Un usuario que no es dueño recibe 404 al intentar editar.
2. Guardar horarios solapados muestra error.
3. Renombrar el negocio hace que la URL anterior responda 301 a la nueva.
4. Superar el límite de servicios del plan muestra error con invitación a mejorar el plan.
5. Un negocio despublicado no aparece en búsquedas ni en su ficha pública (404), salvo para su dueño.

## Validaciones y escenarios alternativos
- Horario con cierre igual a apertura → error.

## Requisitos técnicos
`IBusinessService` (datos, horarios, excepciones y servicios), `OpeningHours` (dominio).

## Seguridad
Verificación de propiedad en el servicio, no en la vista.

## Tareas
- [x] Servicios de edición, horarios, excepciones y servicios.
- [x] Vistas de gestión.
- [x] Pruebas unitarias del cálculo de horarios e integración.
