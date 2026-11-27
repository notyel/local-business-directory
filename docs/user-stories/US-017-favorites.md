# US-017 · Favoritos

**Prioridad:** P1 · **Dependencias:** US-013 · **Actor:** usuario registrado

## Descripción
Como usuario quiero guardar negocios como favoritos y consultarlos después.

## Objetivo y valor de negocio
Retención y recurrencia de visitantes.

## Contexto y alcance
- Botón corazón en la ficha y en las tarjetas (alternar con `fetch()`, sin recarga).
- Página "Mis favoritos" paginada.
- Contador `favorite_count` en el negocio.

## Reglas de negocio
- Un favorito por usuario y negocio (PK compuesta); la operación es idempotente.
- Anónimos son enviados al ingreso con `returnUrl`.

## Criterios de aceptación
1. Alternar dos veces deja el estado original y el contador correcto.
2. "Mis favoritos" muestra solo negocios publicados del usuario.
3. Petición sin token CSRF → 400.

## Validaciones y escenarios alternativos
- Negocio inexistente o no publicado → 404.

## Requisitos técnicos
`IFavoriteService`.

## Seguridad
CSRF en peticiones `fetch()`.

## Tareas
- [x] Entidad y servicio.
- [x] Botón y página.
- [x] Pruebas.
