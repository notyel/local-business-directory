// Punto de entrada general de NAYUBA (módulo ES, sin dependencias). Lo carga _Layout en todas las páginas, así que
// aquí van SOLO los módulos que necesitan el layout o casi todas las vistas. Lo que usa una vista o una familia de
// vistas (tarjetas, filtros, mapas, reseñas, galería…) lo pide esa vista con <js-modules> en su @section Scripts.
// Guía: docs/development/frontend-architecture.md («CSS y JS por vista»).
import './core/ui.js';            // diálogos, compartir, navegación de secciones
import './core/forms.js';         // estados de carga, confirmación, contadores, selects dependientes
import './core/reveal.js';        // aparición de secciones al hacer scroll
import './features/flash-popup.js';   // <vc:flash-popup /> del layout
import './features/location.js';      // diálogo «Elige tu ciudad» del encabezado
import './features/favorites-fab.js'; // botón flotante de favoritos del layout
