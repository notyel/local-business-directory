# US-013 · Ficha pública del negocio

**Prioridad:** P0 · **Dependencias:** US-011, US-012 · **Actor:** visitante

## Descripción
Como visitante quiero ver toda la información de un negocio en una URL clara para decidir si lo visito o
lo contacto.

## Objetivo y valor de negocio
Página de conversión del directorio: contacto, cómo llegar y reputación.

## Contexto y alcance
- URL `/negocios/{slug}`; *slugs* antiguos redirigen 301.
- Portada, logo, nombre, insignia "Verificado", categorías, calificación, descripción, dirección y
  municipio, mapa con marcador, botones de llamada, WhatsApp, correo, sitio web, "Cómo llegar" (Google
  Maps), redes, horarios con estado "Abierto ahora / Cerrado", servicios, galería, reseñas (US-016),
  favorito (US-017), reportar (US-018), reclamar (US-019).
- Datos estructurados JSON-LD `LocalBusiness`, meta descripción, Open Graph y *canonical*.

## Reglas de negocio
- Solo negocios `Published` son visibles; el propietario y los administradores ven los demás estados con
  un aviso.

## Criterios de aceptación
1. Un negocio publicado responde 200 con su nombre, dirección y JSON-LD válido.
2. Un negocio suspendido responde 404 para visitantes.
3. El estado "Abierto ahora" respeta la zona horaria de Bogotá y las excepciones del día.
4. Los enlaces de contacto usan `tel:`, `https://wa.me/` y `mailto:` correctos.

## Validaciones y escenarios alternativos
- *Slug* inexistente → 404.

## Requisitos técnicos
`IDirectoryService.GetDetailAsync`, parciales Razor reutilizables (`_BusinessCard`, `_Stars`, `_OpenState`, `_Breadcrumbs`).

## Seguridad
Salida codificada; enlaces externos con `rel="noopener nofollow ugc"`.

## Tareas
- [x] Consulta de detalle con proyección.
- [x] Vista y parciales.
- [x] Pruebas.
