// Punto de entrada de NAYUBA (módulo ES, sin dependencias). Se carga en todas las páginas desde _Layout.
// core/: utilidades y comportamientos genéricos. features/: funcionalidades de dominio.
// Los mapas (features/*-map.js, location-picker.js) se cargan solo en las vistas que los usan.
import './core/ui.js';
import './core/forms.js';
import './features/favorites.js';
import './features/card-gallery.js';
import './features/favorites-fab.js';
import './features/tracking.js';
import './features/geolocation.js';
import './features/location.js';
import './features/schedule.js';
import './features/filters.js';
import './features/review-photos.js';
import './features/motion.js';
import './features/combobox.js';
import './features/uploads.js';
