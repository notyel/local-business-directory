# Arquitectura del frontend

NAYUBA renderiza en servidor con **Razor Views** (ASP.NET Core MVC) y usa **Tailwind CSS v4** + **JavaScript moderno
sin dependencias** como mejora progresiva. No se usan SPA, jQuery, Bootstrap ni fuentes de iconos.

## Estructura

```
src/LocalBusinessDirectory.Web/
├── Styles/                     ← fuente del CSS (scripts/build-css.mjs lo compila con Tailwind)
│   ├── app.css                 ← general → wwwroot/css/site.css (solo importa módulos)
│   ├── reference.css           ← tokens + @utility para @apply en features/ (no genera CSS)
│   ├── tokens/                 ← fonts.css, theme.css (paleta oficial y tokens)
│   ├── base.css                ← estilos de elementos (foco, selección, tipografía base)
│   ├── utilities.css           ← primitivas @utility: btn, badge, chip, tab, alert
│   ├── components/             ← generales (en site.css): layout, buttons, forms, combobox, cards, badges,
│   │                             navigation, search (ciudad), feedback, flash-popup, tables, fab, motion
│   └── features/               ← por vista → wwwroot/css/features/{nombre}.css: listing-cards, search,
│                                 filters, local-picks, places, reviews, account, business-stats,
│                                 business-plan, uploads, legal
├── Views/
│   ├── Shared/
│   │   ├── _Layout.cshtml
│   │   ├── Brand/              ← _Logo (variantes horizontal, dark, icon, large)
│   │   ├── UI/                 ← _Icon, _Stars, _OpenState, _BarChart
│   │   ├── Cards/              ← _ListingCard (negocios y lugares)
│   │   ├── Listings/           ← piezas del perfil: _FavoriteButton, _HoursCard, _LocationCard
│   │   ├── Reviews/            ← _ReviewsSection
│   │   ├── Search/             ← _SearchBar, _LocationDialog
│   │   ├── Navigation/         ← _Breadcrumbs, _Pager, _ProfileNav
│   │   ├── Feedback/           ← _ValidationSummary, _EmptyState
│   │   ├── Maps/               ← _GoogleMapsConfig (clave para js/core/google-maps.js, en @section Head)
│   │   ├── Ads/
│   ├── Account/_AuthLayout.cshtml ← layout común de ingreso/registro/recuperación
│   ├── Places/                 ← perfil de lugar de interés
│   └── {Controlador}/          ← vistas específicas de cada módulo
├── wwwroot/js/
│   ├── app.js                  ← general (módulo ES) cargado por _Layout: core/ui, forms, reveal +
│   │                             flash-popup, location (ciudad) y favorites-fab, que usa el layout
│   ├── core/                   ← http.js (appFetch, debounce), ui.js (diálogos, compartir, navegación
│   │                             de secciones), forms.js (carga, confirmación, contadores, selects dependientes),
│   │                             reveal.js (aparición al hacer scroll), google-maps.js (carga de la API)
│   └── features/               ← por vista: favorites, card-gallery, tracking, geolocation, filters, tabs,
│                                 local-picks, review-photos, combobox, uploads, schedule, search-map,
│                                 business-map, location-picker
└── wwwroot/brand/, fonts/
```

## Convenciones

1. **Componentes = parciales.** Un patrón que aparece en dos vistas se convierte en parcial dentro de la carpeta de su
   familia en `Views/Shared`. Referencia con ruta: `<partial name="Cards/_ListingCard" model="card" />`.
   Un parcial usado por un solo módulo vive en la carpeta del módulo (`Views/MyBusinesses/_ManageNav`).
   Un componente que obtiene sus propios datos es un **ViewComponent**: clase en `ViewComponents/`, vista en
   `Views/Shared/Components/{Nombre}/Default.cshtml`, CSS en `Styles/components/{nombre}.css` y JS en
   `wwwroot/js/features/{nombre}.js`. Ejemplo: `<vc:flash-popup />` (mensajes de resultado de TempData).
2. **Estilos por componente, no por vista.** Las vistas combinan clases de componente (`btn-primary`, `form-section`,
   `field`, `card`, `eyebrow`…) con utilidades de layout de Tailwind. Colores siempre por token (`carbon`,
   `gris-*`, `amarillo-*`, `rojo-*`); nunca HEX en las vistas.
3. **JS por atributos `data-*`.** Ningún script se escribe en las vistas ni en los parciales o componentes: nada de
   `<script>` en línea, ni siquiera para pasar datos o configuración (van en atributos `data-*` o en un `<meta>` de la
   `@section Head`, como `Maps/_GoogleMapsConfig`). Los módulos se enganchan a `data-*` (`data-city-combobox`,
   `data-dialog-open`, `data-share`, `data-confirm`, `data-char-count`…). Sin JS, los formularios funcionan con
   navegación completa. Única excepción: los datos estructurados (`@Html.JsonLdScript`) en `@section Head`.
4. **Modelos de vista** en `Models/ViewModels.cs` (`SearchBarModel`, `EmptyStateModel`, `BusinessPageViewModel`…).
5. **Formularios:** estructura `form-card > form-section (form-section-head + form-grid > field) > form-actions`;
   etiqueta siempre visible; ayuda con `.hint` y `aria-describedby`; obligatorios marcados automáticamente por
   `RequiredLabelTagHelper` (propiedades con `[Required]`) y leyenda "Los campos con * son obligatorios";
   el botón de envío muestra estado de carga (`core/forms.js`) y el primer campo con error recibe el foco.
6. **Nombres:** parciales `_PascalCase`, carpetas por familia en singular/plural según el dominio, clases CSS en
   kebab-case y en español solo para tokens de marca.

## CSS y JS por vista

`_Layout` carga solo lo general: `css/site.css` y `js/app.js`. Cada vista pide lo que necesita para funcionar, así el
peso de una página no crece cuando se agregan funcionalidades a otras:

```cshtml
@section Styles {
    <css-bundle files="~/css/features/listing-cards.css, ~/css/features/reviews.css" />
}
@section Scripts {
    <js-modules files="~/js/features/favorites.js, ~/js/features/card-gallery.js, ~/js/features/review-photos.js" />
}
```

- **`<css-bundle>`** (`Infrastructure/AssetBundles.cs`): en producción une las hojas en un solo archivo
  `/bundles/{hash}.css` (caché de un año; el hash cambia con el contenido); en desarrollo emite un `<link>` por hoja.
- **`<js-modules>`**: un `<script type="module">` por archivo, versionado y con el nonce de la CSP. Un módulo pedido
  dos veces se ejecuta una sola vez; sus `import` usan el mapa de importación versionado (`ScriptImportMap`).
- **Qué va en lo general:** solo lo que usan el layout (encabezado, diálogo de ciudad, mensajes, botón de favoritos,
  navegación) o casi todas las vistas (botones, formularios, tarjeta `.card`, insignias, tablas, animaciones). Ante la
  duda, va por vista.
- **Parciales con CSS/JS propios** (p. ej. `Cards/*` → `listing-cards.css` + `favorites.js`, `card-gallery.js`,
  `tracking.js`; `Reviews/_ReviewsSection` → `reviews.css` + `review-photos.js`): cada vista que los usa los pide.
  Los layouts intermedios piden lo de su propio diseño (`_AccountLayout` y `_BusinessLayout` → `account.css`,
  `_LegalLayout` → `legal.css`) y reenvían `@section Styles` / `Scripts` / `Head` a `_Layout`.
- **Hoja nueva por funcionalidad:** `Styles/features/{nombre}.css`, empezando por `@reference "../reference.css";`
  para usar `@apply` sin duplicar utilidades (las utilidades de las vistas salen solo en `site.css`). Se compila sola
  a `wwwroot/css/features/{nombre}.css`, también en modo watch.

| Vista | CSS (`css/features/`) | JS (`js/features/`) |
|---|---|---|
| Home/Index | listing-cards, search, local-picks | favorites, card-gallery, tracking, geolocation, tabs, local-picks |
| Search/Index | listing-cards, search, filters | favorites, card-gallery, tracking, geolocation, filters, search-map (vista mapa) |
| Search/Advanced | — | geolocation |
| Businesses/Detail · Places/Detail | listing-cards, reviews (+ places) | favorites, card-gallery, tracking, review-photos, business-map |
| Engagement/Favorites | listing-cards (+ account del layout) | favorites, card-gallery, tracking |
| Engagement/MyReviews · Admin/Reviews | reviews | — |
| MyBusinesses/Form | (account del layout) | combobox, location-picker |
| MyBusinesses/Gallery | uploads | uploads |
| MyBusinesses/Schedule | — | schedule |
| MyBusinesses/Stats · Plan | business-stats · business-plan | — |
| Account/VerifyEmail | account | — |

## Compilación

```powershell
npm --prefix src/LocalBusinessDirectory.Web run build:css
```

`build:css` (`scripts/build-css.mjs`) compila `Styles/app.css` y cada `Styles/features/*.css`, y borra las salidas
que ya no tienen fuente. El build de .NET lo ejecuta automáticamente y, en desarrollo, `TailwindWatchService` lo
mantiene en modo watch (`watch:css`) mientras corre la app.
