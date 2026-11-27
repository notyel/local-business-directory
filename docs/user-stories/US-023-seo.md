# US-023 · SEO y URLs amigables

**Prioridad:** P1 · **Dependencias:** US-013, US-014 · **Actor:** visitante, motores de búsqueda

## Descripción
Como responsable del directorio quiero URLs amigables, páginas de aterrizaje por ubicación y categoría,
mapa del sitio y metadatos para posicionar orgánicamente.

## Objetivo y valor de negocio
Tráfico orgánico, principal canal de adquisición de un directorio.

## Contexto y alcance
- Páginas de aterrizaje: `/directorio/{departamento}`, `/directorio/{departamento}/{municipio}`,
  `/directorio/{departamento}/{municipio}/{categoria}` con título y descripción propios.
- `/sitemap.xml` (índice) y sub-mapas paginados de negocios (≤ 10.000 URL), categorías y ubicaciones con
  negocios.
- `/robots.txt` que excluye `/admin`, `/cuenta`, `/mis-negocios`, `/buscar?` con parámetros de orden.
- Meta `title`, `description`, `canonical`, Open Graph y Twitter Card en todas las páginas públicas;
  `noindex` en páginas privadas y resultados sin resultados.
- JSON-LD `LocalBusiness` (US-013) y `BreadcrumbList`.

## Reglas de negocio
- Solo se listan en el sitemap negocios `Published` y ubicaciones/categorías con al menos un negocio.
- `lastmod` = `updated_at` del negocio.

## Criterios de aceptación
1. `/sitemap.xml` es XML válido con los sub-mapas; los negocios publicados aparecen y los suspendidos no.
2. `/robots.txt` referencia el sitemap.
3. `/directorio/bolivar/cartagena-de-indias` lista negocios de Cartagena con migas de pan.
4. Cada página pública tiene una sola etiqueta `canonical`.

## Validaciones y escenarios alternativos
- *Slug* de ubicación inexistente → 404.

## Requisitos técnicos
`ISeoService`, metadatos en `_Layout`, caché en memoria de 1 h para el sitemap.

## Seguridad
Sin exposición de URLs privadas.

## Tareas
- [x] Rutas y páginas de aterrizaje.
- [x] Sitemap y robots.
- [x] Metadatos y JSON-LD.
- [x] Pruebas.
