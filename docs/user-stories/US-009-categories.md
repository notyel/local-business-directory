# US-009 · Categorías comerciales jerárquicas

**Prioridad:** P0 · **Dependencias:** US-001, US-008 · **Actor:** administrador, visitante

## Descripción
Como administrador quiero mantener un catálogo jerárquico de categorías y como visitante quiero
explorar negocios por categoría.

## Objetivo y valor de negocio
Clasificación comercial consistente para búsqueda, SEO y publicidad segmentada.

## Contexto y alcance
- Jerarquía de dos niveles (categoría → subcategoría).
- Semilla inicial (Restaurantes, Salud, Belleza, Hogar, Automotor, Educación, Tecnología, Turismo,
  Servicios profesionales, Comercio, Mascotas, Deportes…) con subcategorías.
- CRUD administrativo: crear, editar, ordenar, activar/desactivar.
- Página pública `/categorias` y `/categorias/{slug}`.

## Reglas de negocio
- Nombre único dentro del mismo padre; *slug* único global.
- Una subcategoría no puede tener hijos.
- No se puede desactivar una categoría con negocios publicados como categoría principal sin reasignarlos
  (se informa la cantidad).

## Criterios de aceptación
1. La semilla crea las categorías sin duplicados al repetirse.
2. Crear una categoría con *slug* repetido genera un error.
3. Las categorías inactivas no aparecen en formularios ni páginas públicas.
4. `/categorias` muestra el conteo de negocios publicados por categoría.

## Validaciones y escenarios alternativos
- Intentar asignar como padre una subcategoría → error.

## Requisitos técnicos
`ICategoryService` con caché invalidada al modificar.

## Seguridad
Solo `Admin` modifica categorías.

## Tareas
- [x] Entidad, configuración y semilla.
- [x] Servicio y CRUD administrativo.
- [x] Páginas públicas.
- [x] Pruebas.
