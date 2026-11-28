# 01 · Identidad visual de Nayuba

## 1. Concepto

**"Sol de Cartagena, alcance nacional."**
La bandera de Cartagena de Indias se compone de marcos concéntricos —rojo por fuera, amarillo por dentro— y una estrella
de ocho puntas en el centro. Nayuba toma de ella tres ideas y las traduce a lenguaje de producto, sin reproducirla:

| Elemento de la bandera | Traducción en Nayuba | Dónde aparece |
| --- | --- | --- |
| Campo amarillo | **Amarillo Sol**, color de marca: luz, calidez, "aquí hay algo bueno" | Logo, botón primario, destacados, estrellas de calificación |
| Marco rojo | **Rojo Brasa**, color de contraste y énfasis puntual | Favoritos, notificaciones, conversión comercial, pin seleccionado |
| Estrella de ocho puntas | **Estrella Nayuba** (octograma formado por dos cuadrados) | Isotipo, insignia "Destacado", ícono de app |
| Marcos concéntricos | Ícono de app (rojo → amarillo → estrella) | Favicon, ícono PWA, redes sociales |

El verde de la bandera **no** forma parte de la identidad. Solo existe un verde funcional para el estado "Abierto ahora" y
mensajes de éxito, porque los usuarios ya asocian verde = disponible (ver §3.4).

**Personalidad:** cercana como un vecino que recomienda, confiable como un mapa, rápida como una app moderna.
**Tono de voz:** español colombiano neutro, tuteo, frases cortas. "Abierto ahora", "Cómo llegar", "Guardar". Nunca
jerga técnica ni mayúsculas sostenidas.

## 2. Logo

- **Isotipo:** pin de ubicación en Amarillo Sol con la Estrella Nayuba en Tinta en su centro. Une "lugar" (pin) con
  "Cartagena" (estrella) en una sola forma reconocible a 16 px.
- **Logotipo:** `nayuba` en minúsculas, Plus Jakarta Sans ExtraBold (800), tracking −2 %, color Tinta. Minúsculas =
  cercanía; peso alto = presencia comercial.
- **Ícono de app / favicon:** cuadrado redondeado Rojo Brasa → cuadrado interior Amarillo Sol → estrella Tinta. Es el
  único lugar donde aparecen los marcos concéntricos.

| Versión | Uso |
| --- | --- |
| Positiva (isotipo amarillo + texto Tinta) | Header, correos, documentos |
| Sobre oscuro (isotipo amarillo + texto blanco) | Footer, fondos Tinta |
| Monocroma Tinta | Impresión a una tinta, sellos, marcas de agua |
| Ícono de app | Favicon, PWA, avatar en redes |

**Reglas:** área de respeto = altura de la estrella alrededor del logo; tamaño mínimo 20 px de alto (isotipo) y 88 px de
ancho (lockup); no rotar, no aplicar sombras, no cambiar colores, no colocar sobre fotos sin una placa blanca.

Archivos: [`assets/nayuba-isotipo.svg`](assets/nayuba-isotipo.svg), [`assets/nayuba-logo.svg`](assets/nayuba-logo.svg),
[`assets/nayuba-app-icon.svg`](assets/nayuba-app-icon.svg). La versión final del logotipo debe convertir el texto a
contornos.

## 3. Color

### 3.1 Distribución

| Proporción aproximada | Color | Rol |
| --- | --- | --- |
| ~70 % | Blanco y Piedra 50 | Fondos y superficies |
| ~20 % | Tinta y escala Piedra | Texto, bordes, divisores, iconos |
| ~7 % | Amarillo Sol | Marca, acción primaria, destacados, calificación |
| ~3 % | Rojo Brasa | Énfasis puntual, favoritos, alertas, conversión |

La escala neutra se llama **Piedra** porque es cálida (ligeramente arena), inspirada en la piedra coralina de las
murallas. Un gris cálido armoniza con el amarillo; un gris azulado lo haría ver sucio.

### 3.2 Amarillo Sol — primario

| Token | HEX | Uso |
| --- | --- | --- |
| `sol-50` | `#FFFBEB` | Fondo de aviso suave, hover de filas destacadas |
| `sol-100` | `#FFF3C4` | Chip seleccionado, fondo de alerta de advertencia |
| `sol-200` | `#FFE68A` | Ilustraciones, resaltado de texto buscado (`<mark>`) |
| `sol-300` | `#FFD84D` | Halo de foco, decoración |
| **`sol-400`** | **`#FFC61A`** | **Color de marca.** Botón primario, isotipo, insignia Destacado, indicador activo |
| `sol-500` | `#F2B000` | Hover del primario, estrellas de calificación |
| `sol-600` | `#D19600` | Pressed del primario, iconos de advertencia |
| `sol-700` | `#8F6400` | Texto amarillo sobre blanco (5.26:1), borde de chip seleccionado |
| `sol-800` | `#7A5400` | Texto de alertas de advertencia (6.1:1 sobre `sol-100`) |
| `sol-900` | `#5C3F00` | Texto sobre `sol-100` cuando se requiere AAA (8.7:1) |

**Regla de oro:** el amarillo es fondo, nunca texto. `sol-400` sobre blanco da 1.57:1; por eso **todo texto sobre
amarillo es Tinta** (11.7:1) y cuando se necesita "texto amarillo" se usa `sol-700` o superior.

### 3.3 Rojo Brasa — secundario

| Token | HEX | Uso |
| --- | --- | --- |
| `brasa-50` | `#FFF1F2` | Fondo de alerta de error |
| `brasa-100` | `#FFE0E3` | Fondo de botón destructivo en hover |
| `brasa-200` | `#FFC2C8` | Bordes de error suaves |
| `brasa-300` | `#FF8F9B` | Ilustración |
| `brasa-400` | `#F25567` | Ilustración |
| `brasa-500` | `#E43A4F` | Corazón de favorito (relleno) |
| **`brasa-600`** | **`#D7263D`** | **Color secundario.** Botón de conversión, pin seleccionado, contador de notificaciones (blanco: 4.96:1) |
| `brasa-700` | `#B81D33` | Hover del botón rojo, texto de error (6.44:1) |
| `brasa-800` | `#93182A` | Texto de error sobre `brasa-50` (7.95:1) |
| `brasa-900` | `#6E1420` | Reservado |

El rojo **no compite** con el amarillo: nunca aparecen dos botones rellenos amarillo y rojo lado a lado. El rojo se usa
para lo que debe sobresalir del contexto (un favorito activo, un pin seleccionado sobre el mapa, un contador) y para la
acción comercial "Registra tu negocio", que es otra audiencia (propietarios) y debe distinguirse de la búsqueda.

### 3.4 Semánticos

| Rol | Fondo | Borde | Texto / icono | Justificación |
| --- | --- | --- | --- | --- |
| Éxito / Abierto | `#ECF8F1` | `#A7DDC0` | `#12804F` (4.97:1) · `#0B6640` sobre fondo | Convención universal "disponible"; solo funcional, nunca decorativo |
| Información | `#EEF4FF` | `#B9CEF7` | `#2257D6` (6.17:1) · `#1A44A8` sobre fondo | Azul neutro para avisos del sistema; se distingue de marca |
| Advertencia | `sol-100` | `sol-300` | `sol-800` (6.1:1), icono `sol-600` | Reutiliza la marca: advertencia ≈ "atención", sin color nuevo |
| Error / destructivo | `brasa-50` | `brasa-200` | `brasa-700` / `brasa-800` | Reutiliza el secundario; siempre acompañado de icono y texto |
| Cerrado | `piedra-100` | `piedra-200` | `piedra-600` | Cerrado no es un error: se comunica en neutro |

Como el error comparte familia con el rojo de marca, **todo mensaje de error lleva icono** (círculo con exclamación) y
texto explícito; los botones destructivos son siempre de contorno y piden confirmación en modal.

### 3.5 Neutros — Piedra y Tinta

| Token | HEX | Uso | Contraste sobre blanco |
| --- | --- | --- | --- |
| `white` | `#FFFFFF` | Fondo principal, tarjetas | — |
| `piedra-50` | `#F7F6F3` | Fondo de secciones alternas, fondo del panel admin | — |
| `piedra-100` | `#EFEDE8` | Placeholder de imagen, skeleton, chips neutros | — |
| `piedra-200` | `#E2DFD8` | Bordes y divisores por defecto | — |
| `piedra-300` | `#CBC7BD` | Bordes de inputs, bordes fuertes | 1.69 (solo decorativo) |
| `piedra-400` | `#A29D92` | Iconos deshabilitados, placeholder de input | 2.70 (no para texto informativo) |
| `piedra-500` | `#78736A` | Texto terciario/metadatos **solo sobre blanco** | 4.71 |
| `piedra-600` | `#5C584F` | Texto secundario (sobre blanco o `piedra-50`) | 7.09 |
| `piedra-700` | `#45423B` | Texto de cuerpo largo | 10.02 |
| `piedra-800` | `#2E2C27` | Superficies oscuras (tooltip) | — |
| `piedra-900` | `#1C1B18` | Footer | — |
| **`tinta`** | **`#141412`** | **Texto principal, titulares, texto sobre amarillo** | 18.44 |

### 3.6 Tokens semánticos

La implementación usa nombres por **función**, no por color, para que un cambio de tema futuro (modo oscuro) no toque
las vistas:

| Token | Valor | | Token | Valor |
| --- | --- | --- | --- | --- |
| `--color-bg` | `white` | | `--color-primary` | `sol-400` |
| `--color-bg-subtle` | `piedra-50` | | `--color-primary-hover` | `sol-500` |
| `--color-surface` | `white` | | `--color-on-primary` | `tinta` |
| `--color-border` | `piedra-200` | | `--color-accent` | `brasa-600` |
| `--color-border-strong` | `piedra-300` | | `--color-accent-hover` | `brasa-700` |
| `--color-fg` | `tinta` | | `--color-on-accent` | `white` |
| `--color-fg-secondary` | `piedra-600` | | `--color-focus` | `tinta` + halo `sol-300` |
| `--color-fg-muted` | `piedra-500` | | `--color-link` | `tinta`, subrayado `sol-500` 2 px |

**Enlaces:** texto Tinta con subrayado `sol-500` de 2 px y `text-underline-offset: 3px`; en hover el subrayado pasa a
Tinta. Es un gesto de marca discreto que mantiene el contraste máximo.

**Foco visible:** `outline: 2px solid tinta; outline-offset: 2px` + `box-shadow: 0 0 0 5px sol-300`. El amarillo solo
no alcanzaría 3:1 contra blanco; la combinación sí y sigue siendo "de marca".

## 4. Tipografía

| Rol | Familia | Por qué |
| --- | --- | --- |
| Display y títulos | **Plus Jakarta Sans** (700, 800) | Geométrica con terminaciones suaves: moderna y tecnológica sin ser fría; excelente en tildes y ñ; da carácter a los nombres de negocios |
| Interfaz y texto | **Inter** (400, 500, 600) | Diseñada para pantallas, cifras tabulares (precios, distancias, calificaciones), ya usada en el proyecto |

Ambas son variables y libres (OFL). Se autoalojan en woff2 con subconjunto latino (~35 KB c/u) y
`font-display: swap`. Respaldo: `ui-sans-serif, system-ui, "Segoe UI", Roboto, Arial, sans-serif`.

### Escala (mobile → desktop ≥1024 px)

| Token | Móvil | Escritorio | Peso | Interlínea | Uso |
| --- | --- | --- | --- | --- | --- |
| `display` | 34 px | 52 px | Jakarta 800 | 1.05 | Titular del hero |
| `h1` | 28 px | 36 px | Jakarta 800 | 1.15 | Título de página, nombre del negocio |
| `h2` | 22 px | 26 px | Jakarta 700 | 1.25 | Secciones |
| `h3` | 18 px | 19 px | Jakarta 700 | 1.3 | Títulos de tarjeta, subsecciones |
| `body-lg` | 17 px | 18 px | Inter 400 | 1.6 | Descripciones del negocio |
| `body` | 16 px | 16 px | Inter 400 | 1.55 | Texto general (nunca menos en inputs: evita zoom en iOS) |
| `body-sm` | 14 px | 14 px | Inter 400/500 | 1.45 | Metadatos, tablas, botones pequeños |
| `caption` | 12 px | 12 px | Inter 500 | 1.35 | Etiquetas, insignias, ayuda de campos |
| `overline` | 12 px | 12 px | Inter 600, +6 % tracking, mayúsculas | 1.3 | Rótulos de sección en admin (uso escaso) |

Tracking: −2 % en `display` y `h1`; −1 % en `h2`; 0 en el resto. Cifras con `font-variant-numeric: tabular-nums` en
precios, distancias, contadores y tablas.

### Jerarquía visual

1. **Nombre y foto** del negocio (lo que el usuario reconoce).
2. **Señales de decisión:** calificación, abierto/cerrado, distancia, categoría.
3. **Acciones:** Cómo llegar, Llamar, WhatsApp, Guardar.
4. **Detalle:** descripción, servicios, horarios, reseñas.

Se construye con tamaño y peso antes que con color. El color se reserva para estado (abierto) y acción (primario).

## 5. Iconografía

- Estilo **lineal**, trazo **1.75 px**, extremos y uniones redondeados, cuadrícula de 24 px (área viva 20 px).
- Tamaños: 16 px (inline en texto pequeño), 20 px (botones, inputs), 24 px (navegación), 32–40 px (categorías, estados
  vacíos dentro de un círculo `piedra-100`).
- Color: hereda `currentColor`. Iconos rellenos solo para estados activos: corazón de favorito, estrella de calificación,
  ícono activo de la barra inferior móvil.
- Implementación: sprite SVG propio en `wwwroot/icons.svg` + parcial `_Icon` (`<svg><use href="/icons.svg#search"/></svg>`).
  Se puede partir de Lucide (licencia ISC) copiando solo los SVG necesarios; nada de fuentes de iconos.
- Íconos de categoría (ya definidos en la semilla): `utensils`, `heart`, `sparkles`, `home`, `car`, `academic`,
  `computer`, `globe`, `briefcase`, `shopping`, `paw`, `bolt`, `music`, `wrench`.
- Todo icono decorativo lleva `aria-hidden="true"`; los botones solo-icono llevan `aria-label`.

## 6. Forma: radios, bordes y sombras

| Token | Valor | Uso |
| --- | --- | --- |
| `radius-sm` | 8 px | Insignias rectangulares, miniaturas, checkbox |
| `radius-md` | 12 px | Botones, inputs, selects, toasts |
| `radius-lg` | 16 px | Tarjetas, paneles, imágenes de tarjeta |
| `radius-xl` | 24 px | Modales, hojas inferiores (bottom sheets), buscador del hero |
| `radius-full` | 9999 px | Chips, pills de filtro, avatares, pines |

Bordes de 1 px `piedra-200` por defecto; `piedra-300` para inputs; 2 px solo en estados (selección, error, foco).

| Token | Valor | Uso |
| --- | --- | --- |
| `shadow-xs` | `0 1px 2px rgb(20 20 18 / .06)` | Inputs, botones secundarios |
| `shadow-sm` | `0 1px 3px rgb(20 20 18 / .08), 0 1px 2px rgb(20 20 18 / .04)` | Header fijo al hacer scroll |
| `shadow-md` | `0 6px 16px -4px rgb(20 20 18 / .12)` | Hover de tarjeta, dropdowns, tarjeta flotante del mapa |
| `shadow-lg` | `0 16px 40px -12px rgb(20 20 18 / .22)` | Modales, bottom sheets, autocompletado |

**Regla:** las tarjetas en reposo usan borde, no sombra; la sombra aparece solo cuando algo flota o responde al cursor.
Esto mantiene la interfaz limpia en listas largas.

## 7. Espaciado y dimensiones

Base de **4 px**. Escala usada: 4, 8, 12, 16, 20, 24, 32, 40, 48, 64, 80, 96.

| Concepto | Valor |
| --- | --- |
| Contenedor máximo | 1280 px (`max-w-7xl`), padding 16 / 24 / 32 px (móvil / tablet / desktop) |
| Lectura máxima | 68 caracteres (`max-w-prose`) para descripciones y reseñas |
| Header | 56 px móvil · 72 px escritorio |
| Barra inferior móvil | 64 px + `env(safe-area-inset-bottom)` |
| Objetivo táctil mínimo | 44 × 44 px |
| Alturas de control | 36 (sm) · 44 (md, por defecto) · 52 px (lg, buscador y CTA principales) |
| Separación entre secciones | 48 px móvil · 80 px escritorio |
| Separación en tarjetas | padding 16 px; gap interno 8–12 px |
| Breakpoints | `sm` 640 · `md` 768 · `lg` 1024 (vista dividida lista/mapa) · `xl` 1280 |

## 8. Fotografía e imágenes

- **Protagonista: el lugar real.** Fachadas, interiores con gente, producto en uso. Luz natural cálida (coherente con el
  Sol), color natural sin filtros saturados.
- **Proporciones fijas** para evitar saltos de layout: tarjeta 4:3, portada de negocio 16:9 (desktop) / 4:3 (móvil),
  galería 1:1 en miniaturas, logo 1:1 en círculo.
- `object-fit: cover`, `loading="lazy"`, `decoding="async"`, `srcset` con 400/800/1200 px y WebP/AVIF.
- Sin degradados de color sobre las fotos. Si hay texto sobre imagen (solo en el hero de categoría), se usa una placa
  blanca o un velo Tinta al 55 %.
- **Sin foto:** placeholder `piedra-100` con el icono de la categoría en `piedra-400` centrado y el logo del negocio si
  existe. Nunca fotos de stock genéricas.
- Ilustraciones de estados vacíos: líneas Tinta 1.75 px con un solo acento `sol-400`, mismo lenguaje que los iconos.

## 9. Movimiento

- Duraciones: 120 ms (hover, color), 180 ms (dropdown, toast), 240 ms (modal, bottom sheet).
- Curva: `cubic-bezier(.2, .8, .2, 1)` para entradas; `ease-in` 120 ms para salidas.
- Skeletons con pulso de opacidad (no shimmer) para reducir ruido visual.
- `@media (prefers-reduced-motion: reduce)` desactiva transiciones de desplazamiento y pulsos.
