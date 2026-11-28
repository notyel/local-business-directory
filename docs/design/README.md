# Nayuba — Diseño de producto

Fuente de verdad visual y de experiencia de **Nayuba**, plataforma colombiana de descubrimiento de negocios locales.
Toda vista Razor, parcial o componente nuevo debe partir de estos documentos. Si una decisión no está aquí, se documenta
aquí primero y luego se implementa.

> Estado: `v1 APROBADA E IMPLEMENTADA (base)` — tokens, fuentes, logo, layout (header, footer, barra inferior móvil),
> inicio, tarjetas, perfil del negocio y navegaciones ya usan la identidad Nayuba. Pendiente: vistas dedicadas de
> resultados con mapa dividido, hoja de filtros móvil, acceso en dos columnas y layout propio de administración.

## Documentos

| # | Documento | Contenido |
| --- | --- | --- |
| 1 | [01-identidad-visual.md](01-identidad-visual.md) | Concepto de marca, logo, paleta (HEX, escalas, contraste), tipografía, iconografía, radios, sombras, espaciado, fotografía |
| 2 | [02-arquitectura-navegacion.md](02-arquitectura-navegacion.md) | Mapa del sitio por rol (visitante, usuario, administrador), rutas, navegación móvil y de escritorio |
| 3 | [03-pantallas.md](03-pantallas.md) | Composición de las 9 pantallas principales: distribución, jerarquía, acciones, estados vacío/carga/error y responsive |
| 4 | [04-sistema-diseno.md](04-sistema-diseno.md) | Componentes reutilizables, variantes, parciales Razor sugeridos y reglas de consistencia |
| 5 | [tokens/tailwind-theme.css](tokens/tailwind-theme.css) | Tokens listos para el bloque `@theme` de Tailwind CSS v4 |
| 6 | [tokens/tokens.json](tokens/tokens.json) | Los mismos tokens en JSON (referencia para herramientas y documentación) |
| 7 | [assets/](assets/) | Isotipo, logotipo e ícono de app en SVG |

## Referencias visuales (wireframes de alta fidelidad)

Lienzo de diseño con identidad, componentes y pantallas en móvil y escritorio:
**https://claude.ai/artifact/MyW4yEVu9aegMzZHtkJK4R** (privado hasta que se comparta desde el menú *Share*).

Artboards del lienzo:

| Artboard | Qué muestra |
| --- | --- |
| `Main` | Identidad: logo, paleta, tipografía, principios |
| `Componentes` | Botones, campos, buscador, filtros, tarjetas, calificaciones, insignias, pines, toasts, paginación |
| `Navegacion` | Mapa del sitio por rol |
| `Inicio-Desktop` / `Inicio-Mobile` | Página de inicio y buscador principal |
| `Resultados-Desktop` | Resultados con lista + mapa, filtros |

**Pendientes en el lienzo** (ya especificados por escrito en [03-pantallas.md](03-pantallas.md)):
`Resultados-Mobile`, `Mapa-Mobile`, `Categorias`, `Negocio-Desktop`, `Negocio-Mobile`, `Acceso`, `Cuenta`, `Admin`, `Estados`.

## Principios de diseño

1. **El negocio es el protagonista.** La interfaz se retira: fondos blancos, fotos grandes, datos útiles (abierto ahora,
   distancia, calificación) visibles sin entrar al detalle.
2. **El amarillo señala, no inunda.** El amarillo Nayuba marca la acción principal, la marca y lo destacado. Nunca es
   fondo de bloques de texto largos.
3. **Una acción principal por vista.** Un solo botón primario amarillo por pantalla o sección; el resto son secundarios.
4. **La ubicación siempre está a la vista.** Ciudad activa en el header, distancia en cada tarjeta y mapa a un toque.
5. **Servidor primero, rápido siempre.** HTML renderizado por Razor, JavaScript solo como mejora progresiva; todo
   funciona sin JS salvo el mapa interactivo.
6. **Accesible por defecto.** Contraste AA como mínimo, objetivos táctiles de 44 px, foco visible, estados que no
   dependen solo del color.

## Restricciones técnicas (vinculantes)

- ASP.NET Core MVC (.NET 10) con Razor Views y parciales; Tailwind CSS v4 compilado con `@tailwindcss/cli`.
- JavaScript moderno sin dependencias (`<dialog>`, `<details>`, `fetch`, `IntersectionObserver`).
- Prohibido: Angular, React, Vue u otros SPA; jQuery; Bootstrap; Font Awesome.
- Iconos SVG en línea mediante el parcial `_Icon` (sprite propio, trazo de 1.75 px).
- Fuentes autoalojadas en `wwwroot/fonts` (woff2, subconjunto latino), sin CDN en producción.
