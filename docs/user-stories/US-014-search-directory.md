# US-014 · Buscador y directorio público

**Prioridad:** P0 · **Dependencias:** US-013 · **Actor:** visitante

## Descripción
Como visitante quiero buscar negocios por texto, categoría y ubicación administrativa, con filtros y
ordenamiento, para encontrar lo que necesito.

## Objetivo y valor de negocio
Descubrimiento eficiente; principal fuente de tráfico hacia las fichas.

## Contexto y alcance
- Página de inicio con buscador, categorías principales y negocios destacados/mejor calificados.
- `/buscar?q=&categoria=&departamento=&municipio=&abierto=&verificado=&calificacion=&orden=&pagina=`.
- Búsqueda de texto completo en español sin tildes (nombre, descripción, servicios) con coincidencia
  aproximada por trigramas para nombres.
- Filtros: categoría (incluye subcategorías), departamento, municipio, "abierto ahora", verificados,
  calificación mínima.
- Orden: relevancia (predeterminado), mejor calificados, más reseñados, más recientes, nombre, distancia
  (cuando hay coordenadas, US-015).
- Paginación de 20 resultados (máx. 50).

## Reglas de negocio
- Solo negocios `Published`.
- La relevancia combina coincidencia textual + impulso del plan de suscripción activo; los destacados
  vigentes se muestran en un bloque superior (US-021) sin duplicarse en la lista.

## Criterios de aceptación
1. Buscar "panaderia" encuentra "Panadería La Espiga".
2. Filtrar por una categoría padre incluye negocios de sus subcategorías.
3. El filtro "abierto ahora" excluye negocios cerrados en la hora actual de Bogotá.
4. La paginación conserva los filtros.
5. Página fuera de rango → lista vacía con mensaje.

## Validaciones y escenarios alternativos
- Parámetros inválidos (página negativa, tamaño > 50) se normalizan.
- Sin resultados → sugerencias (quitar filtros, explorar categorías).

## Requisitos técnicos
`tsvector` generado + GIN, `pg_trgm`, `IDirectoryService` / `IDirectoryRepository`.

## Seguridad
Consultas parametrizadas; límite de longitud del término (100).

## Tareas
- [x] Servicio de búsqueda y repositorio con filtros.
- [x] Vistas de inicio y resultados.
- [x] Pruebas de integración de búsqueda.
