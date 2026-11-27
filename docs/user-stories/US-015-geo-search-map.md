# US-015 · Búsqueda geográfica y mapa interactivo

**Prioridad:** P0 · **Dependencias:** US-014 · **Actor:** visitante

## Descripción
Como visitante quiero buscar negocios cerca de mi ubicación actual, con un radio configurable, y verlos
en un mapa sincronizado con el listado.

## Objetivo y valor de negocio
Descubrimiento local inmediato ("cerca de mí"), diferenciador del directorio.

## Contexto y alcance
- Botón "Usar mi ubicación" (Geolocation API del navegador) que agrega `lat`, `lng` y `radio` a la
  búsqueda.
- Radio configurable: 1, 2, 5, 10, 25, 50 km (predeterminado 5 km).
- Resultados con distancia calculada y orden por distancia.
- Vista mapa: marcadores de los resultados; al mover el mapa, "Buscar en esta zona" recalcula con el
  centro del mapa; resaltar tarjeta ↔ marcador. Actualización parcial con `fetch()`.
- Funciona en todo el país, independiente del municipio seleccionado.

## Reglas de negocio
- Distancia geodésica (PostGIS `geography`, `ST_DWithin` + `ST_Distance`).
- Coordenadas fuera de Colombia → se ignora el filtro geográfico con aviso.
- Si el usuario niega el permiso de ubicación, se informa y se mantiene la búsqueda normal.

## Criterios de aceptación
1. Con centro en Cartagena y radio 5 km aparecen negocios de Cartagena y no los de Barranquilla.
2. El orden por distancia es ascendente y cada tarjeta muestra la distancia (m/km).
3. La consulta usa el índice GiST (verificado con `EXPLAIN` en prueba).
4. La vista de mapa actualiza la lista sin recargar la página.

## Validaciones y escenarios alternativos
- Radio no permitido → se normaliza al más cercano permitido.
- Sin clave de Google Maps → se muestra solo el listado con distancias.

## Requisitos técnicos
NetTopologySuite `IsWithinDistance`/`Distance` sobre `geography`, Maps JS API.

## Seguridad
La ubicación del visitante no se almacena.

## Tareas
- [x] Filtro geográfico en el servicio de búsqueda.
- [x] Vista de mapa y módulo JS.
- [x] Pruebas de distancia.
