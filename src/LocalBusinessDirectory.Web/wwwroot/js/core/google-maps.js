// Carga bajo demanda de la API de Google Maps JavaScript. Solo la importan los módulos de mapa de cada vista
// (features/business-map.js, search-map.js, location-picker.js); la clave llega en
// <meta name="google-maps-key"> (Shared/Maps/_GoogleMapsConfig, en la @section Head de la vista).
// El <script> de Google se inserta desde aquí: con la CSP 'strict-dynamic' lo autoriza el nonce de este módulo.

let loading;

/** Promesa con google.maps lista para importLibrary(), o null si los mapas están desactivados. */
export function loadGoogleMaps() {
  const key = document.querySelector('meta[name="google-maps-key"]')?.content;
  if (!key) {
    return null;
  }
  loading ??= new Promise((resolve, reject) => {
    const callback = '__nayubaMapsReady';
    window[callback] = () => {
      delete window[callback];
      resolve(window.google.maps);
    };
    const params = new URLSearchParams({ key, loading: 'async', libraries: 'places,marker', language: 'es', region: 'CO', callback });
    const script = document.createElement('script');
    script.src = `https://maps.googleapis.com/maps/api/js?${params}`;
    script.async = true;
    script.onerror = () => reject(new Error('No se pudo cargar Google Maps.'));
    document.head.append(script);
  });
  return loading;
}
