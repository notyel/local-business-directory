# US-012 · Galería: logo, portada y fotografías

**Prioridad:** P1 · **Dependencias:** US-011 · **Actor:** propietario

## Descripción
Como propietario quiero subir el logo, la portada y fotos de mi negocio para mostrarlo mejor.

## Objetivo y valor de negocio
Las fichas con imágenes generan más confianza e interacción.

## Contexto y alcance
- Subida de logo (reemplaza), portada (reemplaza) y fotos de galería con leyenda y orden.
- Almacenamiento local configurable (`Storage:RootPath`) servido en `/media/...`.
- Eliminación y reordenamiento.

## Reglas de negocio
- Formatos JPEG, PNG o WebP validados por firma; máximo 5 MB.
- Límite de fotos de galería según plan: Gratis 5, Profesional 20, Premium 50.
- Al eliminar una imagen se borra también el archivo.

## Criterios de aceptación
1. Un archivo con extensión `.jpg` pero contenido no válido es rechazado.
2. Superar el límite de fotos del plan muestra error.
3. El logo y la portada aparecen en la ficha y en las tarjetas de resultados.
4. Las imágenes se muestran con `loading="lazy"`.

## Validaciones y escenarios alternativos
- Archivo vacío o > 5 MB → error.

## Requisitos técnicos
`IFileStorage` (Application) / `LocalFileStorage` (Infrastructure), `ImageSignature` (validación).

## Seguridad
Nombres aleatorios, sin SVG, `nosniff`, sin ejecución en la carpeta de medios, verificación de propiedad.

## Tareas
- [x] Entidad `BusinessImage` y almacenamiento.
- [x] Servicio de galería con límites.
- [x] Vistas de gestión de imágenes.
- [x] Pruebas.
