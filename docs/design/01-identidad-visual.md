# 01 · Identidad visual de NAYUBA

> Versión 2 (vigente). Reemplaza la propuesta v1 (escalas "Sol/Brasa/Piedra" y logotipo provisional), que se retiró
> porque usaba el amarillo como color dominante y un logotipo no oficial.

## 1. Principio rector

La identidad se construye con **cuatro colores con funciones distintas**, no con un color dominante:

| Color | HEX | Función | Presencia aproximada |
| --- | --- | --- | --- |
| **Blanco** | `#FFFFFF` | Fondos, superficies y espacios de contenido | ~65 % |
| **Carbón** | `#17191D` | Texto, encabezados, navegación, bloques estructurales (hero, footer, panel de acceso) | ~25 % |
| **Amarillo** | `#FFC400` | Identidad, acción principal, acentos y destacados | ~6 % |
| **Rojo** | `#E92D35` | Contraste, indicadores y elementos secundarios de interacción | ~4 % |

Reglas:

1. El amarillo **nunca** es fondo de secciones, tarjetas, formularios ni contenedores. Solo: botón primario, palabra
   acento sobre carbón, insignia "Destacado", estrellas de calificación, halo de foco y el chip "Lugares de interés".
2. El rojo tiene presencia real y constante: indicador de página activa (navegación, pestañas, barra inferior),
   pin de ubicación, subrayado de enlaces, rótulos `eyebrow`, favoritos, contadores y la acción comercial
   "Registra tu negocio".
3. El carbón da solidez: hero de inicio, footer, panel de acceso, iconos de datos clave, pestañas activas, botón
   oscuro y avatar.
4. El blanco es el lienzo: todo el contenido de lectura vive sobre blanco o gris muy claro.

## 2. Logotipo

Archivos oficiales: [`assets/nayuba-icono.svg`](assets/nayuba-icono.svg) (isotipo: flecha de ubicación con degradado
rojo → naranja/amarillo) y el original recibido [`assets/original-flecha-de-ubicacion.svg`](assets/original-flecha-de-ubicacion.svg).
La versión en `wwwroot/brand/nayuba-icono.svg` es el mismo trazo y degradado, solo sin metadatos de Inkscape.

| Variante | Composición | Uso | Parcial |
| --- | --- | --- | --- |
| Horizontal (fondo claro) | Isotipo + "Nayuba" en Carbón | Header | `<partial name="Brand/_Logo" model='"horizontal"' />` |
| Fondo oscuro | Isotipo + "Nayuba" en blanco | Footer, panel de acceso | `model='"dark"'` |
| Icono independiente | Solo isotipo | Favicon, avatar de marca, espacios reducidos | `model='"icon"'` |
| Grande | Isotipo 48 px + texto 36 px | Portadas, piezas promocionales | `model='"large"'` |

Reglas: la primera letra **N siempre en mayúscula** ("Nayuba"); no alterar trazo, proporciones ni degradado del
isotipo; no recolorear; área de respeto igual a la mitad del ancho del isotipo; tamaño mínimo 20 px de alto.

> **Pendiente:** no se recibió un archivo del logotipo con la palabra "Nayuba". Mientras llega, el texto se compone
> con Plus Jakarta Sans 800 junto al isotipo oficial. Cuando exista el archivo oficial horizontal, reemplazar el
> contenido de `Views/Shared/Brand/_Logo.cshtml` sin tocar las vistas que lo usan.

## 3. Paleta y tokens

Fuente de verdad: [`src/LocalBusinessDirectory.Web/Styles/tokens/theme.css`](../../src/LocalBusinessDirectory.Web/Styles/tokens/theme.css).
Las escalas derivadas existen solo para estados (hover, fondos suaves) y para cumplir contraste.

### Amarillo (oficial = 400)

| Token | HEX | Uso |
| --- | --- | --- |
| `amarillo-50` | `#FFF9E5` | Aviso de advertencia (fondo) |
| `amarillo-100` | `#FFF0BF` | Insignia de advertencia |
| `amarillo-200` | `#FFE380` | Selección de texto, `<mark>` |
| `amarillo-300` | `#FFD440` | Halo de foco |
| **`amarillo-400`** | **`#FFC400`** | **Botón primario, acento, Destacado** (texto Carbón: 11,0:1) |
| `amarillo-500` | `#E6B000` | Hover del primario, estrellas |
| `amarillo-600` | `#C79800` | Pressed |
| `amarillo-700`–`900` | `#8A6A00` · `#7A5C00` · `#5C4500` | Texto amarillo sobre blanco (≥5:1) |

### Rojo (oficial = 500)

| Token | HEX | Uso |
| --- | --- | --- |
| `rojo-50`–`200` | `#FDECEC` · `#FBD5D6` · `#F6ABAE` | Fondos y bordes de error |
| **`rojo-500`** | **`#E92D35`** | **Indicadores, iconos, subrayados, pin, favorito** (elementos no textuales ≥3:1) |
| `rojo-600` | `#D11F28` | Botón rojo con texto blanco (5,33:1), rótulos `eyebrow` |
| `rojo-700` | `#B0171F` | Texto de error (7,03:1) |
| `rojo-800`–`900` | `#8C1219` · `#6A0E13` | Texto sobre fondos rojos claros |

> El rojo oficial con texto blanco da 4,29:1 (solo válido para texto grande). Por eso los botones rojos usan
> `rojo-600`; el rojo oficial se reserva para indicadores y elementos no textuales.

### Carbón y grises

| Token | HEX | Uso |
| --- | --- | --- |
| **`carbon`** = `gris-900` | **`#17191D`** | **Texto principal (17,6:1), estructura** |
| `gris-800` | `#2A2D33` | Hover de botón oscuro |
| `gris-700` | `#3D4148` | Texto de cuerpo largo |
| `gris-600` | `#555A61` | Texto secundario (6,42:1) |
| `gris-500` | `#6B7078` | Metadatos y ayudas (4,98:1) |
| `gris-400` | `#9DA1A8` | Placeholders, iconos inactivos |
| `gris-300` | `#C9CCD1` | Bordes de campos |
| `gris-200` | `#E1E3E6` | Bordes y divisores |
| `gris-100` | `#EEEFF1` | Placeholders de imagen, círculos de icono |
| `gris-50` | `#F6F7F8` | Fondos alternos, pie de formularios |

### Semánticos funcionales

| Rol | Texto / fondo | Nota |
| --- | --- | --- |
| Éxito · Abierto ahora | `#12804F` / `#ECF8F1` | Único verde: solo estado funcional |
| Información | `#2257D6` / `#EEF4FF` | Avisos del sistema, verificado |
| Advertencia | `amarillo-900` / `amarillo-50` | Reutiliza la marca |
| Error | `rojo-700` / `rojo-50` | Siempre con icono y texto |

Compatibilidad: las clases de Tailwind `slate-*`, `red-*`, `amber-*` y `emerald-*` que aún existan en vistas heredadas
están reasignadas a esta paleta. El código nuevo usa `carbon`, `gris-*`, `amarillo-*`, `rojo-*`.

## 4. Tipografía

| Rol | Familia | Por qué |
| --- | --- | --- |
| Títulos, logotipo | **Plus Jakarta Sans** 700–800 | Geométrica de terminaciones suaves: moderna y tecnológica sin ser fría |
| Interfaz y texto | **Inter** 400–600 | Diseñada para pantalla; cifras tabulares para precios, distancias y calificaciones |

Autoalojadas en `wwwroot/fonts` (woff2 variables, subconjunto latino; paquetes `@fontsource-variable`).
Escala: display 34→56 px · h1 28→36 · h2 22→26 · cuerpo 16 · secundario 14 · ayuda 12–13.

## 5. Iconografía, forma y movimiento

- Iconos lineales SVG, trazo 1,75 px, cuadrícula 24 px, parcial `UI/_Icon`. Sin fuentes de iconos.
- Radios: controles `rounded-xl` (12 px) · tarjetas `rounded-2xl` (16 px) · hero, modales, galería `rounded-3xl`
  (24 px) · chips y barra de búsqueda principal en píldora.
- Tarjetas con borde en reposo; sombra solo al flotar.
- Movimiento corto (120–240 ms) y desactivado con `prefers-reduced-motion`.

## 6. Fotografía

Lugares y personas reales, luz natural, proporciones fijas (4:3 tarjetas, mosaico en el perfil de lugares). Sin foto:
placeholder gris con icono (negocios) o bloque Carbón con icono amarillo (lugares de interés).
