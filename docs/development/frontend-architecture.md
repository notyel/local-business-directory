# Arquitectura del frontend

NAYUBA renderiza en servidor con **Razor Views** (ASP.NET Core MVC) y usa **Tailwind CSS v4** + **JavaScript moderno
sin dependencias** como mejora progresiva. No se usan SPA, jQuery, Bootstrap ni fuentes de iconos.

## Estructura

```
src/LocalBusinessDirectory.Web/
├── Styles/                     ← fuente del CSS (se compila a wwwroot/css/site.css)
│   ├── app.css                 ← solo importa módulos
│   ├── tokens/                 ← fonts.css, theme.css (paleta oficial y tokens)
│   ├── base.css                ← estilos de elementos (foco, selección, tipografía base)
│   ├── utilities.css           ← primitivas @utility: btn, badge, chip, tab, alert
│   └── components/             ← un archivo por familia: buttons, forms, cards, badges,
│                                 navigation, search, feedback, tables, places, layout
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
│   │   ├── Feedback/           ← _Flash, _ValidationSummary, _EmptyState
│   │   ├── Maps/ · Ads/
│   ├── Account/_AuthLayout.cshtml ← layout común de ingreso/registro/recuperación
│   ├── Places/                 ← perfil de lugar de interés
│   └── {Controlador}/          ← vistas específicas de cada módulo
├── wwwroot/js/
│   ├── app.js                  ← entrada única (módulo ES) cargada por _Layout
│   ├── core/                   ← http.js (appFetch, debounce), ui.js (diálogos, compartir, navegación
│   │                             de secciones), forms.js (carga, confirmación, contadores, selects dependientes)
│   └── features/               ← favorites, tracking, geolocation, location (ciudad), schedule,
│                                 search-map, business-map, location-picker (estos 3 se cargan por vista)
└── wwwroot/brand/, fonts/
```

## Convenciones

1. **Componentes = parciales.** Un patrón que aparece en dos vistas se convierte en parcial dentro de la carpeta de su
   familia en `Views/Shared`. Referencia con ruta: `<partial name="Cards/_ListingCard" model="card" />`.
   Un parcial usado por un solo módulo vive en la carpeta del módulo (`Views/MyBusinesses/_ManageNav`).
2. **Estilos por componente, no por vista.** Las vistas combinan clases de componente (`btn-primary`, `form-section`,
   `field`, `card`, `eyebrow`…) con utilidades de layout de Tailwind. Colores siempre por token (`carbon`,
   `gris-*`, `amarillo-*`, `rojo-*`); nunca HEX en las vistas.
3. **JS por atributos `data-*`.** Ningún script se escribe en las vistas; los módulos se enganchan a `data-*`
   (`data-city-combobox`, `data-dialog-open`, `data-share`, `data-confirm`, `data-char-count`…).
   Sin JS, los formularios funcionan con navegación completa.
4. **Modelos de vista** en `Models/ViewModels.cs` (`SearchBarModel`, `EmptyStateModel`, `BusinessPageViewModel`…).
5. **Formularios:** estructura `form-card > form-section (form-section-head + form-grid > field) > form-actions`;
   etiqueta siempre visible; ayuda con `.hint` y `aria-describedby`; obligatorios marcados automáticamente por
   `RequiredLabelTagHelper` (propiedades con `[Required]`) y leyenda "Los campos con * son obligatorios";
   el botón de envío muestra estado de carga (`core/forms.js`) y el primer campo con error recibe el foco.
6. **Nombres:** parciales `_PascalCase`, carpetas por familia en singular/plural según el dominio, clases CSS en
   kebab-case y en español solo para tokens de marca.

## Compilación

```powershell
npm --prefix src/LocalBusinessDirectory.Web run build:css
```

El build de .NET ejecuta `build:css` automáticamente. Para desarrollo: `npm --prefix src/LocalBusinessDirectory.Web run watch:css`.
