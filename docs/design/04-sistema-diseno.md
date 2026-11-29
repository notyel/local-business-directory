# 04 · Sistema de diseño

> v2: los nombres de color de este documento (Sol, Brasa, Piedra, Tinta) son de la propuesta v1. Equivalencias
> vigentes: Sol → `amarillo`, Brasa → `rojo`, Piedra → `gris`, Tinta → `carbon`. La estructura de componentes sigue
> vigente; la implementación está en `Styles/components/*.css` y los parciales en `Views/Shared/*/`. Formularios:
> ver `docs/development/frontend-architecture.md` (estructura `form-card` / `form-section` / `field`).

Componentes reutilizables de Nayuba. Cada componente indica su **parcial Razor** sugerido (en `Views/Shared/Components`
o `Views/Shared/_*.cshtml`) y sus **clases de componente** Tailwind (definidas con `@layer components` / `@utility` en
`Styles/app.css`). Los tokens están en [tokens/tailwind-theme.css](tokens/tailwind-theme.css).

## 0. Reglas de consistencia

1. **Solo tokens.** Ningún HEX, tamaño o sombra literal en las vistas. Si falta un valor, se agrega al token y a este
   documento.
2. **Un primario por vista.** Máximo un botón `btn-primary` visible por sección.
3. **Amarillo = marca y acción; rojo = énfasis puntual.** Nunca dos botones rellenos amarillo y rojo juntos.
4. **Texto sobre amarillo siempre Tinta.** Texto "amarillo" sobre blanco solo con `sol-700`+.
5. **Estado nunca solo con color:** abierto/cerrado, error, seleccionado y favorito llevan icono o texto.
6. **Tarjetas con borde en reposo, sombra solo al flotar.**
7. **Radios fijos por familia:** control 12, tarjeta 16, contenedor flotante 24, chip/pin/avatar pill.
8. **Objetivo táctil ≥44 px** en todo elemento interactivo en móvil (aunque el visual sea menor, se amplía el área).
9. **HTML semántico primero:** `<button>`, `<a href>`, `<dialog>`, `<details>`, `<label for>`; ARIA solo para completar.
10. **Componentes = parciales.** Si un patrón aparece dos veces, se convierte en parcial con modelo tipado.
11. **Mejora progresiva:** todo componente funciona como HTML de servidor; el JS (módulos en `wwwroot/js`) se adjunta por
    `data-*` (p. ej. `data-autocomplete`, `data-map`).

## 1. Header y navegación — `_Layout`, `_Header`, `_BottomNav`

| Elemento | Especificación |
| --- | --- |
| Contenedor | 72 px escritorio / 56 px móvil, fondo blanco, borde inferior `piedra-200`; al hacer scroll añade `shadow-sm` |
| Logo | Lockup de 28 px de alto; en móvil solo isotipo + palabra |
| Enlaces | Inter 500 15 px, Tinta; activo con barra inferior de 3 px `sol-400` y peso 600 |
| Selector de ubicación | Botón ghost con icono pin, texto truncado a 16 caracteres |
| Avatar | 36 px, iniciales Jakarta 700 sobre `sol-100`, menú `<details>` con `shadow-lg` y `radius-lg` |
| Barra inferior móvil | 64 px, 5 ítems, icono 24 + etiqueta 11 px/600; activo: icono relleno + pastilla `sol-400` |
| Accesibilidad | Enlace "Saltar al contenido", `aria-current="page"`, `<nav aria-label>` distintos para principal e inferior |

## 2. Footer — `_Footer`

Fondo `piedra-900`, títulos de columna blancos Inter 600 14 px, enlaces `piedra-300` → blanco en hover. Padding 64 px
escritorio / 40 px móvil. En móvil cada columna es un `<details>`. Logo versión sobre oscuro.

## 3. Botones — clases `btn-*`

| Variante | Fondo | Texto | Borde | Hover | Uso |
| --- | --- | --- | --- | --- | --- |
| `btn-primary` | `sol-400` | Tinta | — | `sol-500` | Acción principal (Buscar, Guardar, Cómo llegar, Ingresar) |
| `btn-accent` | `brasa-600` | Blanco | — | `brasa-700` | Conversión comercial (Registra tu negocio, Mejorar plan) |
| `btn-dark` | Tinta | Blanco | — | `piedra-800` | Acción fuerte sobre fondos amarillos o fotos; botón flotante Mapa |
| `btn-secondary` | Blanco | Tinta | `piedra-300` | fondo `piedra-50` | Acciones secundarias (Llamar, Compartir, Filtros) |
| `btn-ghost` | Transparente | Tinta | — | fondo `piedra-100` | Navegación, acciones terciarias |
| `btn-danger` | Blanco | `brasa-700` | `brasa-200` | fondo `brasa-50` | Destructivo (siempre con confirmación) |
| `btn-icon` | Igual a la variante | — | — | — | Cuadrado 44 px, `aria-label` obligatorio |

Tamaños: `btn-sm` 36 px / 14 px, por defecto 44 px / 15 px, `btn-lg` 52 px / 16 px. Radio 12 px, Inter 600, gap
icono-texto 8 px. **Deshabilitado:** opacidad 50 %, `cursor: not-allowed`. **Cargando:** spinner de 16 px que reemplaza
el icono, texto se mantiene, `aria-busy="true"`, deshabilitado. **Pressed (primario):** `sol-600`.

## 4. Buscador — `_SearchBar` (variantes `hero`, `compact`, `fullscreen`)

- `hero`: altura 64 px, `radius-xl`, borde `piedra-300`, `shadow-md`; dos campos separados por divisor vertical y botón
  primario `btn-lg` dentro del contenedor.
- `compact` (header): 44 px, un campo + botón icono; el campo Dónde se colapsa en el selector de ubicación.
- `fullscreen` (móvil): `<dialog>` a pantalla completa, input con autofocus, botón Cancelar, listas de recientes,
  categorías y "Usar mi ubicación".
- Autocompletado: panel `radius-lg`, `shadow-lg`, grupos con rótulo `caption` `piedra-500`, ítem 44 px con icono,
  coincidencia resaltada en `<mark>` con fondo `sol-200`. ARIA: `role="combobox"`, `aria-expanded`,
  `aria-activedescendant`, `role="listbox"`.

## 5. Filtros — `_FilterBar`, `_FilterSheet`

- **Chip de filtro** (`chip`): pill 36 px (área 44), borde `piedra-300`, Inter 500 14 px.
  - Seleccionado: fondo `sol-100`, borde `sol-700`, texto `sol-900`, icono check 16 px.
  - Con menú (Distancia ▾, Precio ▾): abre popover `radius-lg` con opciones radio y botón Aplicar.
  - Contador de filtros activos en el botón Filtros: círculo 18 px Tinta con número blanco.
- **Hoja de filtros (móvil)** y **panel "Más filtros" (escritorio):** `<dialog>` — bottom sheet `radius-xl` superior en
  móvil, panel lateral 400 px en escritorio. Secciones: Categoría, Distancia (1, 3, 5, 10, 25 km), Calificación mínima,
  Abierto ahora (switch), Precio ($ a $$$$), Servicios. Pie fijo: "Limpiar" (ghost) + "Mostrar N resultados" (primario).
- Los filtros son un `<form method="get">`: sin JS se envían con el botón; con JS se aplican al instante.
- **Filtros activos** debajo de la barra: chips con "×" para quitar cada uno + "Limpiar todo".

## 6. Tarjetas de negocio — `_BusinessCard` (variantes `vertical`, `horizontal`, `compact`, `map`)

| Zona | Contenido |
| --- | --- |
| Media | Foto 4:3 `radius-lg` (vertical) o 128×128 (horizontal); insignias sobre la foto arriba-izquierda; botón favorito 40 px arriba-derecha sobre círculo blanco |
| Título | Nombre Jakarta 700 17–18 px, 2 líneas máx. con `line-clamp`; enlace a todo el área de la tarjeta (`::after` absoluto) |
| Señales | `★ 4,6` (estrella `sol-500`, número Inter 600) · `(128)` `piedra-500` · categoría · distancia `tabular-nums` |
| Estado | "Abierto · cierra 10:00 p. m." (punto + texto `exito-600`) o "Cerrado · abre 7:00 a. m." (`piedra-600`) |
| Pie | Dirección corta `piedra-600`, 1 línea; en horizontal, acciones Llamar / Cómo llegar `btn-sm` |

- Contenedor: fondo blanco, borde `piedra-200`, `radius-lg`, padding 12–16 px. Hover: `shadow-md` y borde `piedra-300`;
  la foto escala 1.03 (si no hay reduced-motion).
- **Destacado:** borde `sol-400` 2 px + insignia Destacado. **Publicidad:** insignia "Publicidad" neutra, mismo formato
  para no engañar.
- `compact`: 72 px de alto, para carruseles de mapa móvil y negocios similares. `map`: tarjeta flotante sobre el mapa,
  `radius-xl`, `shadow-lg`, botón cerrar.

## 7. Tarjetas de categoría — `_CategoryCard`

Tarjeta blanca con borde, `radius-lg`, padding 16 px: icono 24 px dentro de círculo 48 px `sol-100` (icono Tinta) →
nombre Jakarta 700 16 px → "N negocios" `caption` `piedra-500`. Hover: fondo del círculo `sol-400`, `shadow-md`.
**Variante chip** (atajos del hero): pill con icono 20 px + nombre, borde `piedra-200`.

## 8. Calificaciones y reseñas — `_Stars`, `_RatingSummary`, `_ReviewCard`, `_ReviewForm`

- **Estrellas:** 5 SVG de 16/20 px; rellenas `sol-500`, vacías `piedra-300`, medias con `clipPath`. Siempre acompañadas
  del número ("4,6") y `aria-label="4,6 de 5 estrellas"`. Decimales con coma (es-CO).
- **Resumen:** número grande Jakarta 800 48 px + estrellas + "128 reseñas"; a la derecha barras de distribución 5→1
  (pista `piedra-100`, relleno `sol-400`, 8 px de alto, `radius-full`).
- **Tarjeta de reseña:** avatar 40 px, nombre 600, fecha relativa `piedra-500`, estrellas, texto `body` con "Leer más"
  tras 5 líneas, respuesta del propietario indentada sobre fondo `piedra-50` con etiqueta "Respuesta del negocio".
  Acciones: Útil (contador), Reportar.
- **Formulario de reseña:** selector de estrellas grande (radio buttons accesibles, 40 px cada uno, etiqueta textual
  "Excelente / Muy bueno / Normal / Malo / Muy malo"), textarea con contador de caracteres, Publicar (primario). Mensaje
  posterior: "Tu reseña está en revisión" si aplica moderación.

## 9. Insignias y etiquetas — clases `badge-*`

| Insignia | Estilo | Uso |
| --- | --- | --- |
| **Destacado** | Fondo `sol-400`, texto Tinta 600 12 px, Estrella Nayuba 12 px | Negocio con plan de destacado activo |
| **Verificado** | Fondo blanco, borde `piedra-200`, check `info-600` | Propiedad verificada |
| **Publicidad** | Fondo `piedra-100`, texto `piedra-700` | Anuncio pago (obligatorio, transparencia) |
| **Nuevo** | Fondo `brasa-50`, texto `brasa-800` | Negocio con <30 días |
| **Abierto / Cerrado** | Texto con punto de 8 px, sin fondo | Estado en tarjetas |
| Estados admin | Activo (éxito), Pendiente (advertencia), Suspendido (error), Borrador (neutro) | Tablas de gestión |

Altura 22–24 px, `radius-full`, padding 8–10 px, siempre con texto (no solo color).

## 10. Mapas — `_MapContainer`, `wwwroot/js/search-map.js`

- Google Maps JavaScript API cargado de forma diferida (`js/core/google-maps.js`, clave en el parcial `Maps/_GoogleMapsConfig`) solo cuando el mapa entra
  en pantalla o el usuario elige la vista mapa.
- **Estilo del mapa:** "silver" personalizado de baja saturación (vías blancas, agua gris azulado claro, POI de Google
  ocultos) para que los pines de Nayuba sean lo único con color.
- **Pines** (`AdvancedMarkerElement` con HTML propio):
  - Por defecto: pill Tinta con calificación en blanco ("4,6"), 28 px, sombra `shadow-md`.
  - Destacado: pill `sol-400` con estrella Tinta.
  - Seleccionado / hover: pill `brasa-600` blanco, escala 1.15, z-index superior.
  - Clúster: círculo blanco con borde Tinta 2 px y número.
  - Mi ubicación: punto `info-600` con halo pulsante.
- **Controles:** zoom y "Mi ubicación" en botones `btn-icon` blancos `shadow-md` abajo-derecha; "Buscar en esta zona"
  pill Tinta centrado arriba.
- **Accesibilidad:** el mapa es complementario: toda la información está en la lista. Los pines son botones con
  `aria-label` "Nombre, 4,6 estrellas".
- **Error / sin API key:** placeholder `piedra-100` con icono mapa y enlace "Abrir en Google Maps".

## 11. Formularios — `_Field`, clases `label`, `input`, `select`, `textarea`, `checkbox`, `switch`

- Etiqueta siempre visible arriba (Inter 500 14 px Tinta); nunca solo placeholder.
- Input 44 px (48 px en móvil), borde `piedra-300`, `radius-md`, texto 16 px, placeholder `piedra-400`.
- Foco: borde Tinta + halo `sol-300` 3 px. Error: borde `brasa-600` + mensaje con icono `brasa-700` 13 px y
  `aria-describedby`. Éxito (opcional): check `exito-600`.
- Ayuda bajo el campo `caption` `piedra-500`. Campos obligatorios marcados con texto "(obligatorio)" en formularios
  largos, no con asteriscos solos.
- Checkbox y radio 20 px con `accent-color: var(--color-tinta)`; switch 44×24 con pista `sol-400` activo + Tinta knob.
- Agrupaciones con `<fieldset>`/`<legend>`; formularios de una columna en móvil, máx. 2 columnas en escritorio.
- Validación: atributos `data-val` de ASP.NET (sin jQuery) mediante validación nativa HTML5 + mensajes de servidor.

## 12. Modales y hojas — `_Modal` sobre `<dialog>`

- Escritorio: centrado, ancho 480 (sm) / 640 (md) / 880 px (lg, galería), `radius-xl`, `shadow-lg`, padding 24 px.
- Móvil: bottom sheet de ancho completo, radio superior 24 px, asa de 36×4 px `piedra-300`, máx. 90 vh con scroll interno.
- Fondo: Tinta al 50 %. Cierre con Esc, botón × (`aria-label="Cerrar"`) y clic fuera (excepto en confirmaciones).
- Estructura: título h2 Jakarta 700 20 px → contenido → pie con acciones alineadas a la derecha (secundaria, primaria).
- **Confirmación destructiva:** título con el nombre del elemento, consecuencia en una frase, botón `btn-danger` relleno
  `brasa-600` dentro del modal ("Eliminar reseña").
- Foco atrapado (nativo de `<dialog>.showModal()`), retorno del foco al disparador.

## 13. Notificaciones — `_Flash`, `_Toast`, `_Alert`

- **Toast** (resultado de una acción): abajo-centro en móvil (sobre la barra inferior), abajo-izquierda en escritorio;
  fondo Tinta, texto blanco, icono de estado en color, acción opcional ("Deshacer" en `sol-300`), 5 s, `role="status"`.
  Máximo uno visible; los nuevos reemplazan.
- **Alerta en línea** (estado de una sección o formulario): fondo semántico 50, borde semántico 200, icono + título 600 +
  texto; `role="alert"` solo para errores.
- **Banner de sistema** (mantenimiento, verificación de correo pendiente): ancho completo bajo el header, `info` o
  `advertencia`, descartable.
- Los mensajes `TempData` del servidor (`_Flash`) se muestran como toast si hay JS y como alerta si no.

## 14. Paginación — `_Pager`

- Escritorio: "Anterior" · 1 2 3 … 12 · "Siguiente"; página actual con fondo Tinta y texto blanco; resto `btn-ghost`
  40 px; texto "Mostrando 21–40 de 128".
- Móvil: solo "Anterior" / "Página 2 de 7" / "Siguiente" a ancho completo.
- Siempre enlaces `<a href>` con `rel="prev/next"` (SEO y sin JS); `aria-current="page"` en la actual.
- No se usa scroll infinito en resultados (rompe el footer, la accesibilidad y el retorno a la posición).

## 15. Estados vacíos — `_EmptyState`

Centrado, máx. 400 px: ilustración lineal 96 px (o icono 40 px en círculo `piedra-100` de 80 px) → título Jakarta 700
20 px → texto de una o dos líneas `piedra-600` → una acción primaria y opcionalmente una secundaria. Variante `compact`
(dentro de tarjetas y tablas) sin ilustración. El texto explica **por qué** está vacío y **qué hacer**.

## 16. Carga — `_Skeleton`, spinner

- Skeleton: bloques `piedra-100` con `radius` del componente real y pulso de opacidad 1 → .6 (1.2 s). Existe un skeleton
  por componente (tarjeta de negocio, fila de tabla, reseña) con las mismas dimensiones para evitar saltos.
- Spinner: anillo de 2 px Tinta con segmento `sol-400`, 16/24 px, solo dentro de botones o en cargas < 1 s.
- Regiones que se actualizan por fetch llevan `aria-busy="true"` y un `aria-live="polite"` con el resultado
  ("128 resultados").

## 17. Tablas (admin) — clase `table`

Contenedor tarjeta con `overflow-x: auto`; cabecera `piedra-50` con texto `caption` 600 `piedra-600`; filas 52 px,
divisores `piedra-200`, hover `piedra-50`; números alineados a la derecha con `tabular-nums`; primera columna con
avatar/miniatura + nombre; acciones en menú "⋯" (`<details>`). Selección con checkbox y barra de acciones masivas
`sol-100` cuando hay filas seleccionadas.

## 18. Mapeo con lo existente

| Parcial actual | Acción |
| --- | --- |
| `_BusinessCard`, `_Stars`, `_Pager`, `_Flash`, `_Breadcrumbs`, `_Icon`, `_OpenState`, `_AdSlot`, `_BarChart` | Re-estilizar con los nuevos tokens; conservar modelos |
| `_ProfileNav`, `_ManageNav`, `_AdminNav` | Reemplazar por los patrones de navegación de §1 y doc 02 |
| `.btn-primary` (teal), `brand-*` teal | Sustituir por la escala `sol`/`brasa`/`piedra` (ver tokens) |
| `meta theme-color #0f766e` | Cambiar a `#FFC61A` |
| Nuevos | `_SearchBar`, `_FilterBar`, `_FilterSheet`, `_CategoryCard`, `_ReviewCard`, `_RatingSummary`, `_Modal`, `_Toast`, `_EmptyState`, `_Skeleton`, `_BottomNav`, `_Footer` |
