# 02 · Arquitectura de navegación

Las rutas coinciden con las ya implementadas en los controladores (español, sin acentos). Las marcadas **(nueva)** se
proponen para completar la experiencia.

## 1. Mapa del sitio

```
VISITANTE (público)
├── Inicio ........................... /
├── Explorar / Buscador .............. /buscar
│   └── Resultados (lista | mapa) .... /buscar/resultados?q=&cat=&lat=&lng=&radio=&orden=&abierto=&vista=mapa
├── Categorías ....................... /categorias
│   └── Categoría ................... /categorias/{slug}
├── Directorio geográfico (SEO) ...... /directorio/{departamento}/{municipio?}/{categoria?}
├── Lugares de interés ............... /lugares
│   └── Perfil del lugar ............. /lugares/{slug}   (/negocios/{slug} de un lugar redirige 301)
├── Detalle del negocio .............. /negocios/{slug}
│   ├── #resenas · #horarios · #ubicacion (anclas)
│   └── Reportar / Reclamar .......... (requieren sesión)
├── Mapa ............................. /buscar/resultados?vista=mapa  (mismo listado, vista mapa)
├── Ubicación preferida .............. POST /ubicacion (cookie nayuba_ubicacion)
├── Autocompletado de ciudades ....... /geo/ciudades?q=
├── Planes para negocios ............. /planes
├── Ingresar ......................... /cuenta/ingresar
├── Crear cuenta ..................... /cuenta/registro
├── Recuperar contraseña ............. /cuenta/olvide-contrasena
└── Legales .......................... /privacidad · /terminos

USUARIO AUTENTICADO (todo lo anterior +)
├── Perfil ........................... /perfil
├── Favoritos ........................ /favoritos
├── Mis reseñas ...................... /perfil/resenas
├── Configuración de cuenta .......... /perfil/seguridad · /perfil/eliminar
└── Propietario (si tiene negocios)
    ├── Mis negocios ................. /mis-negocios
    ├── Registrar negocio ............ /mis-negocios/registrar
    └── Mis pagos .................... /mis-pagos

ADMINISTRADOR (área /admin, layout propio)
├── Dashboard ........................ /admin
├── Usuarios ......................... /admin/usuarios
├── Negocios ......................... /admin/negocios
├── Categorías ....................... /admin/categorias
├── Reseñas .......................... /admin/resenas
├── Moderación
│   ├── Reportes ..................... /admin/reportes
│   └── Reclamaciones ................ /admin/reclamaciones
├── Publicidad y destacados .......... /admin/anuncios · /admin/facturacion/planes
├── Suscripciones y cobros ........... /admin/facturacion · /admin/facturacion/planes
├── Auditoría ........................ /admin/auditoriaoria
└── Configuración general (nueva) .... /admin/configuracion
```

Regla de URL: el estado de búsqueda vive **completo en la query string** (sin estado en sesión). Así los resultados se
pueden compartir, el botón Atrás funciona y Razor renderiza en servidor cualquier combinación de filtros.

## 2. Navegación pública

### Escritorio (≥1024 px) — header de 72 px, fijo

```
[◆ nayuba]  [ ¿Qué buscas?        | 📍 Cartagena ▾ | (Buscar) ]   Explorar  Categorías   [Registra tu negocio]  ♡  (Ingresar)
```

- **Logo** → Inicio.
- **Buscador compacto** (oculto en Inicio, donde el hero ya tiene el buscador grande).
- **Selector de ubicación** siempre visible: "Cerca de mí" o un municipio. Es el contexto de todas las búsquedas.
- **Explorar** (resultados sin término) y **Categorías** (enlaces de texto con indicador activo amarillo de 3 px).
- **Registra tu negocio**: botón de contorno; dentro de `/planes` se vuelve rojo (CTA de conversión).
- **Favoritos** (icono corazón con contador) y **avatar** con menú desplegable (`<details>`):
  Perfil · Favoritos · Mis reseñas · Mis negocios · Mis pagos · Configuración · (Administración) · Salir.

### Móvil (<1024 px) — header de 56 px + barra inferior

Header: logo a la izquierda, botón de búsqueda (abre la vista de búsqueda a pantalla completa) y avatar/Ingresar.

Barra inferior fija, 5 destinos (patrón de app nativa, alcanzable con el pulgar):

| Icono | Destino | Nota |
| --- | --- | --- |
| Casa | Inicio | |
| Lupa | Buscar | Abre buscador a pantalla completa con recientes y categorías |
| Mapa | Mapa | Resultados en vista mapa centrados en la ubicación actual |
| Corazón | Favoritos | Sin sesión → pantalla que invita a ingresar |
| Persona | Cuenta | Perfil, reseñas, negocios, configuración |

Estado activo: icono relleno Tinta + pastilla `sol-400` de 32×4 px sobre el icono + etiqueta en 600. La barra se oculta
en flujos de formulario (registro, reseña) para evitar envíos accidentales.

### Footer

Fondo `piedra-900`, texto blanco/`piedra-300`. Cuatro columnas en escritorio, acordeón (`<details>`) en móvil:
**Explorar** (categorías principales, ciudades principales) · **Para negocios** (Registrar, Planes, Publicidad) ·
**Nayuba** (Acerca de, Contacto, Ayuda) · **Legal** (Términos, Privacidad, Tratamiento de datos).
Barra inferior con logo sobre oscuro, © y "Hecho en Colombia".

## 3. Navegación del usuario autenticado

Área **Mi cuenta** con layout de dos columnas en escritorio:

```
┌─────────────────┬──────────────────────────────────────────┐
│ (Avatar) Nombre │  Contenido de la sección                 │
│ ─────────────── │                                          │
│ ▸ Perfil        │                                          │
│   Favoritos (8) │                                          │
│   Mis reseñas   │                                          │
│   Mis negocios  │                                          │
│   Mis pagos     │                                          │
│   Configuración │                                          │
└─────────────────┴──────────────────────────────────────────┘
```

En móvil la navegación lateral se convierte en **pestañas desplazables horizontalmente** bajo el encabezado del perfil.
"Mis negocios" y "Mis pagos" solo aparecen si el usuario es propietario (si no, un banner "¿Tienes un negocio?
Regístralo gratis").

## 4. Navegación del administrador

Layout independiente (`Areas/Admin`) para que el panel nunca se confunda con el sitio público:

- **Barra lateral** de 248 px fondo blanco, borde derecho `piedra-200`, fondo de contenido `piedra-50`.
- Grupos con rótulo `overline`:
  - **General:** Dashboard
  - **Catálogo:** Negocios · Categorías
  - **Comunidad:** Usuarios · Reseñas · Moderación (contador rojo de pendientes)
  - **Ingresos:** Publicidad y destacados · Suscripciones
  - **Sistema:** Auditoría · Configuración
- Ítem activo: fondo `sol-100`, barra izquierda interior de 3 px `sol-400` dentro del ítem, texto Tinta 600.
- Barra superior: buscador global (usuarios, negocios), enlace "Ver sitio" y avatar.
- En <1024 px la barra lateral se convierte en un menú `<dialog>` lateral activado desde un botón hamburguesa.

## 5. Navegación contextual

- **Migas de pan** (`_Breadcrumbs`) en detalle de negocio, categoría y directorio:
  Inicio › Bolívar › Cartagena › Restaurantes › Nombre. Generan JSON-LD `BreadcrumbList`.
- **Volver** en móvil: flecha en el header en pantallas de segundo nivel (detalle, filtros).
- **Anclas en el perfil del negocio:** barra de pestañas fija (Resumen · Servicios · Horarios · Reseñas · Ubicación) que
  resalta la sección visible con `IntersectionObserver`.

## 6. Reglas de acceso y redirecciones

| Acción sin sesión | Comportamiento |
| --- | --- |
| Guardar favorito | Modal "Guarda tus lugares favoritos" con Ingresar / Crear cuenta; tras ingresar vuelve a la misma URL (`returnUrl`) y completa la acción |
| Escribir reseña | Igual que arriba, con retorno a `#resenas` |
| Reportar / Reclamar | Redirige a `/cuenta/ingresar?returnUrl=…` |
| Entrar a `/admin` sin rol | `/cuenta/acceso-denegado` con enlace a Inicio |

## 7. Selección de ubicación (país y ciudad)

- El header muestra la ciudad elegida (pin rojo) y abre el diálogo **¿Dónde quieres explorar?**: país (hoy solo
  Colombia, la geografía disponible) y ciudad con autocompletado (`/geo/ciudades`).
- La elección se guarda en la cookie `nayuba_ubicacion` (código DIVIPOLA, 1 año) y se usa como **punto de partida**
  de la búsqueda principal y del buscador del header. Nunca filtra resultados de forma implícita: la ciudad viaja
  visible en el formulario (`municipio=`).
- Agregar un país requiere su geografía en la base de datos y registrarlo en `Countries.Supported`.

## 8. Negocios y lugares de interés

| | Negocio | Lugar de interés |
| --- | --- | --- |
| URL pública | `/negocios/{slug}` | `/lugares/{slug}` |
| Quién lo registra | Usuario verificado (propietario) | Solo administradores (`/mis-negocios/registrar?tipo=lugar`) |
| Propietario, planes, destacados, reclamación | Sí | No |
| Perfil | Contacto, servicios, horario | Historia, planea tu visita, características, datos clave, cercanos |
| Datos estructurados | `LocalBusiness` | `TouristAttraction` + tipo específico (`LandmarksOrHistoricalBuildings`, `Museum`, `Park`…) |

En el panel, **Negocios y lugares** (`/admin/negocios?tipo=lugar`) lista y filtra ambos tipos.
