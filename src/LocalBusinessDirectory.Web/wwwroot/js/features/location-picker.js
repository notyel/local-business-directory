// Selección de la ubicación del negocio: Places Autocomplete + marcador arrastrable + ubicación actual.
import { loadGoogleMaps } from '../core/google-maps.js';
const latInput = document.querySelector('[data-location-lat]');
const lngInput = document.querySelector('[data-location-lng]');
const status = document.querySelector('[data-location-status]');
const currentButton = document.querySelector('[data-location-current]');
const departmentSelect = document.querySelector('select[data-department-select]');
const mapElement = document.getElementById('location-map');

const showStatus = (message) => {
  if (status) {
    status.textContent = message;
    status.hidden = !message;
  }
};

let setPosition = (lat, lng) => {
  latInput.value = lat.toFixed(6);
  lngInput.value = lng.toFixed(6);
};

currentButton?.addEventListener('click', () => {
  if (!navigator.geolocation) {
    showStatus('Tu navegador no permite obtener la ubicación.');
    return;
  }
  showStatus('Obteniendo tu ubicación…');
  navigator.geolocation.getCurrentPosition(
    (pos) => { setPosition(pos.coords.latitude, pos.coords.longitude, true); showStatus(''); },
    () => showStatus('No pudimos obtener tu ubicación. Ubica el negocio en el mapa o escribe las coordenadas.'),
    { enableHighAccuracy: true, timeout: 15000 });
});

const maps = mapElement ? loadGoogleMaps() : null;

if (maps) {
  await maps;
  const { Map } = await google.maps.importLibrary('maps');
  const { AdvancedMarkerElement } = await google.maps.importLibrary('marker');
  const { PlaceAutocompleteElement } = await google.maps.importLibrary('places');

  const hasValue = latInput.value && lngInput.value;
  const initial = hasValue
    ? { lat: Number(latInput.value), lng: Number(lngInput.value) }
    : { lat: 4.5709, lng: -74.2973 };
  const map = new Map(mapElement, { center: initial, zoom: hasValue ? 17 : 6, mapId: mapElement.dataset.mapId, streetViewControl: false, mapTypeControl: false });
  const marker = new AdvancedMarkerElement({ map, position: hasValue ? initial : null, gmpDraggable: true, title: 'Ubicación del negocio' });

  const baseSetPosition = setPosition;
  setPosition = (lat, lng, pan) => {
    baseSetPosition(lat, lng);
    marker.position = { lat, lng };
    if (pan) {
      map.panTo({ lat, lng });
      map.setZoom(17);
    }
  };

  marker.addListener('dragend', () => {
    const p = marker.position;
    baseSetPosition(typeof p.lat === 'function' ? p.lat() : p.lat, typeof p.lng === 'function' ? p.lng() : p.lng);
  });
  map.addListener('click', (event) => setPosition(event.latLng.lat(), event.latLng.lng(), false));

  const syncFromInputs = () => {
    const lat = Number(latInput.value);
    const lng = Number(lngInput.value);
    if (Number.isFinite(lat) && Number.isFinite(lng) && latInput.value && lngInput.value) {
      marker.position = { lat, lng };
      map.panTo({ lat, lng });
    }
  };
  latInput.addEventListener('change', syncFromInputs);
  lngInput.addEventListener('change', syncFromInputs);

  departmentSelect?.addEventListener('change', () => {
    const option = departmentSelect.selectedOptions[0];
    if (option?.dataset.lat && !latInput.value) {
      map.panTo({ lat: Number(option.dataset.lat), lng: Number(option.dataset.lng) });
      map.setZoom(9);
    }
  });

  const autocomplete = new PlaceAutocompleteElement({ includedRegionCodes: ['co'] });
  autocomplete.className = 'block w-full';
  document.getElementById('place-autocomplete')?.appendChild(autocomplete);
  autocomplete.addEventListener('gmp-select', async ({ placePrediction }) => {
    const place = placePrediction.toPlace();
    await place.fetchFields({ fields: ['location', 'formattedAddress'] });
    if (place.location) {
      setPosition(place.location.lat(), place.location.lng(), true);
    }
    const address = document.getElementById('Input_Address');
    if (address && !address.value && place.formattedAddress) {
      address.value = place.formattedAddress.split(',')[0];
    }
  });
}
