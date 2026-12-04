# Blog

Motor portado de nakanaba-web (`ContentService` + Markdig). Los artículos se siguen escribiendo en Markdown, pero
ya no se leen del disco en cada consulta: un indexador los lleva a tablas de PostgreSQL y las páginas, la búsqueda y el
sitemap solo consultan la base.

## Dónde van los archivos

```
src/LocalBusinessDirectory.Web/Content/Blog/      ← Blog:ContentPath
├── posts/{año}/MM-DD-slug.md                      ← artículos (los que empiezan por _ se ignoran: borradores)
└── authors/{slug}.md                              ← autores con perfil (/blog/autor/{slug})
```

Las imágenes van en `wwwroot/img/blog/`. El build publica `Content/Blog/**/*.md` junto a la aplicación.

## Front matter de un artículo

```yaml
---
title: "Título (obligatorio, máx. 200)"
description: "Resumen para tarjetas y buscadores (obligatorio, máx. 400)"
date: 2026-11-25              # si se omite, sale del nombre del archivo; si es futura, queda programado
updated: 2026-11-28           # opcional: muestra "Actualizado el…"
updateNote: "Qué cambió"      # opcional
category: "Tu ficha en Nayuba"
tags: "ficha, fotos"          # o lista YAML
author: "Nombre o slug"       # enlaza con authors/{slug}.md; sin él firma Blog:DefaultAuthor
heroImage: "/img/blog/x.webp"
thumbnailImage: "/img/blog/x-thumb.webp"   # por defecto, heroImage
imageAlt: "Texto alternativo"              # por defecto, el título
municipio: "13001"              # opcional (código DANE): enlaza los lugares registrados de ese municipio
hideCta: true                 # oculta el llamado "Registra tu negocio"
---
```

En el cuerpo funcionan los marcadores `{{sitio.nombre}}`, `{{sitio.url}}`, `{{plan.{código}.precio}}`,
`{{plan.{código}.nombre}}` y `{{planes.desde}}`, y el ancho de tablas con `<!-- ancho: 30 70 -->` en la línea anterior.

### Imágenes

```
:::imagen-mosaico
![Texto alternativo](/img/blog/a.webp "Pie | Autor · CC BY-SA 4.0"){fuente="https://commons.wikimedia.org/…"}
![Otra](/img/blog/b.webp "Pie")
:::
```

Bloques: `imagen-horizontal`, `imagen-vertical`, `imagen-columnas`, `imagen-panoramica`, `imagen-mosaico` (la primera foto
manda; de 2 a 5) e `imagen-carrusel`, con `[pequena|mediana|grande]` opcional. Todas abren el visor a pantalla completa.
Después de `|` va el crédito y `fuente` (solo https) es su enlace.

### Lugares registrados

Con `municipio`, el indexador enlaza a `/lugares/{slug}` los títulos que son el nombre de un lugar publicado (aunque estén
numerados) y la primera mención de cada lugar en los párrafos. Ignora tildes y mayúsculas, y los nombres repetidos no se
enlazan. Registrar, renombrar o retirar un lugar vuelve a procesar los artículos de su municipio en la siguiente revisión.

```
:::lugar Las Bóvedas
![Arcos](/img/blog/a.webp "Pie | Crédito")

### Las Bóvedas

Texto de la tarjeta.
:::
```

`:::lugar` arma una tarjeta con las fotos y el texto; si el lugar está registrado agrega «Ver la ficha de…».

## Modelo de datos

| Tabla | Contenido |
|---|---|
| `blog_posts` | Metadatos, `markdown`, `html` y `plain_text` ya renderizados, índice (`toc_json`), palabras y minutos de lectura, `content_hash`, `source_path`. `search_vector` es un `tsvector` generado (título A, descripción + categoría + etiquetas B, cuerpo C, en español y sin tildes) con índice GIN. |
| `blog_categories`, `blog_tags`, `blog_post_tags` | Términos normalizados por slug; los huérfanos se borran al indexar. |
| `blog_authors` | Perfil del autor (`links_json`). |

## Indexación

`BlogIndexer` compara la huella de cada archivo (SHA-256 del contenido + valores de los marcadores + `RendererVersion`)
con `content_hash` y solo analiza los nuevos o cambiados; borra los que ya no existen. Corre en una transacción con
`pg_try_advisory_xact_lock`, así dos instancias no indexan a la vez y nadie lee un índice a medias. Un archivo con
errores conserva su versión anterior y el error se ve en `/admin/blog` y en el log.

`BlogIndexHostedService` lo ejecuta al arrancar, al detectar cambios en la carpeta (sondeo cada pocos segundos) y cada
`Blog:RescanMinutes` (recoge cambios de precio en los marcadores). En `/admin/blog` hay botones para indexar los
cambios o reindexar todo. Si cambias el renderizado (extensiones de Markdig, post-proceso del HTML), sube
`BlogMarkdownProcessor.RendererVersion` para que todo se vuelva a procesar.

Los programados no necesitan reindexar: la consulta filtra `published_on <= hoy` (hora de Colombia).
`Blog:ShowScheduled` (activo en desarrollo) los muestra con su aviso y `noindex`.

## Búsqueda

`/blog/buscar?q=` usa `websearch_to_tsquery('spanish', f_unaccent(q))` sobre `search_vector`, ordenado por `ts_rank`
(admite "frases", `-excluir` y `o`). Si no hay coincidencias, sugiere títulos parecidos con `word_similarity` (pg_trgm)
para los errores de escritura.

## Rutas

| Ruta | |
|---|---|
| `/blog` | Portada paginada (`?pagina=`), categorías y temas |
| `/blog/{año}/{mes}/{día}/{slug}` | Artículo; variantes (ceros, mayúsculas, fecha vieja) redirigen con 301 |
| `/blog/{año}/{mes}/{día}/{slug}.md` | Versión Markdown (enlazada con `rel="alternate"` y en `/llms.txt`) |
| `/blog/categoria/{slug}`, `/blog/etiqueta/{slug}` (noindex), `/blog/autor/{slug}` | Listados |
| `/blog/buscar?q=` | Búsqueda (noindex) |
| `/sitemaps/blog.xml` | Incluido en `/sitemap.xml` |

## Diferencias con nakanaba-web

- No se portaron los diagramas Mermaid pre-renderizados (`tools/blog/diagrams.mjs`), el glosario, las secciones
  "negocio/tecnología" ni las llamadas a la acción por categoría: eran propias de ese sitio. Un bloque ` ```mermaid `
  se muestra como código.
- Los autores pasan de una lista en C# (`BlogAuthors`) a archivos `authors/{slug}.md`.
- Los relacionados se eligen por etiquetas en común y categoría (antes, solo categoría y fecha).
