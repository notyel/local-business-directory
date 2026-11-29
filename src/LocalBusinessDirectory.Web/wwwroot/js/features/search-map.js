// Vista de mapa sincronizada con el listado de resultados (Google Maps JavaScript API).
import { loadGoogleMaps } from '../core/google-maps.js';
const mapElement = document.getElementById('search-map');
const resultsElement = document.getElementById('results');
const searchAreaButton = document.querySelector('[data-search-area]');

const maps = mapElement && resultsElement ? loadGoogleMaps() : null;

if (maps) {
  await maps;
  const { Map: GoogleMap, InfoWindow } = await google.maps.importLibrary('maps');
  const { AdvancedMarkerElement, PinElement } = await google.maps.importLibrary('marker');

  const map = new GoogleMap(mapElement, {
    center: { lat: Number(mapElement.dataset.centerLat), lng: Number(mapElement.dataset.centerLng) },
    zoom: Number(mapElement.dataset.zoom),
    mapId: mapElement.dataset.mapId,
    streetViewControl: false,
    mapTypeControl: false,
    fullscreenControl: true
  });
  const info = new InfoWindow();
  let markers = new Map();
  let userMoved = false;

  const escapeHtml = (value) => String(value).replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));

  function readMarkers() {
    // Los marcadores llegan como atributo del listado (Search/_Results), que se reemplaza en cada búsqueda.
    const json = resultsElement.querySelector('[data-markers]')?.dataset.markers ?? '[]';
    return JSON.parse(json);
  }

  function pinStyle(featured, active) {
    if (active) {
      return { background: '#D7263D', glyphColor: '#ffffff' };
    }
    return featured ? { background: '#FFC61A', glyphColor: '#141412' } : { background: '#141412', glyphColor: '#ffffff' };
  }

  function highlight(id, active) {
    const entry = markers.get(id);
    if (entry) {
      // Pines Nayuba: Tinta por defecto, Amarillo Sol si es destacado, Rojo Brasa si está seleccionado.
      const style = pinStyle(entry.featured, active);
      entry.pin.background = style.background;
      entry.pin.glyphColor = style.glyphColor;
      entry.pin.scale = active ? 1.2 : 1;
      entry.marker.zIndex = active ? 1000 : null;
    }
    resultsElement.querySelector(`[data-business-card][data-id="${id}"]`)?.classList.toggle('ring-2', active);
  }

  function renderMarkers(fit) {
    markers.forEach(({ marker }) => { marker.map = null; });
    markers = new Map();
    const bounds = new google.maps.LatLngBounds();
    for (const item of readMarkers()) {
      const pin = new PinElement({ ...pinStyle(item.featured, false), borderColor: '#ffffff' });
      const marker = new AdvancedMarkerElement({ map, position: { lat: item.lat, lng: item.lng }, title: item.name, content: pin.element });
      marker.addListener('click', () => {
        info.setContent(`<a href="${escapeHtml(item.url)}" style="font-weight:600">${escapeHtml(item.name)}</a>`);
        info.open({ map, anchor: marker });
      });
      markers.set(item.id, { marker, pin, featured: item.featured });
      bounds.extend(marker.position);
    }
    if (fit && markers.size > 0) {
      map.fitBounds(bounds, 48);
      if (markers.size === 1) {
        map.setZoom(15);
      }
    }
  }

  resultsElement.addEventListener('mouseover', (event) => {
    const card = event.target.closest('[data-business-card]');
    if (card) highlight(card.dataset.id, true);
  });
  resultsElement.addEventListener('mouseout', (event) => {
    const card = event.target.closest('[data-business-card]');
    if (card) highlight(card.dataset.id, false);
  });

  map.addListener('dragend', () => { userMoved = true; searchAreaButton.hidden = false; });
  map.addListener('zoom_changed', () => { if (userMoved) searchAreaButton.hidden = false; });

  async function load(params, fit) {
    params.set('vista', 'mapa');
    const url = `${resultsElement.dataset.resultsEndpoint}?${params}`;
    const response = await fetch(url, { headers: { 'X-Requested-With': 'fetch' } });
    if (!response.ok) return;
    resultsElement.innerHTML = await response.text();
    const pageParams = new URLSearchParams(params);
    window.history.replaceState(null, '', `${window.location.pathname}?${pageParams}`);
    renderMarkers(fit);
  }

  searchAreaButton?.addEventListener('click', () => {
    const center = map.getCenter();
    const bounds = map.getBounds();
    const ne = bounds.getNorthEast();
    // Radio aproximado: distancia del centro a la esquina, ajustado a los radios permitidos.
    const radiusKm = google.maps.geometry
      ? google.maps.geometry.spherical.computeDistanceBetween(center, ne) / 1000
      : Math.abs(ne.lat() - center.lat()) * 111;
    const params = new URLSearchParams(new FormData(document.getElementById('search-form')));
    params.delete('pagina');
    params.set('lat', center.lat().toFixed(6));
    params.set('lng', center.lng().toFixed(6));
    params.set('radio', String(Math.max(1, Math.round(radiusKm))));
    params.set('orden', 'Distance');
    searchAreaButton.hidden = true;
    userMoved = false;
    load(params, false);
  });

  // Paginación dentro de la vista de mapa sin recargar.
  resultsElement.addEventListener('click', (event) => {
    const link = event.target.closest('nav[aria-label="Paginación"] a');
    if (!link) return;
    event.preventDefault();
    const url = new URL(link.href, window.location.origin);
    load(url.searchParams, true);
    resultsElement.scrollIntoView({ behavior: 'smooth', block: 'start' });
  });

  renderMarkers(true);
}
