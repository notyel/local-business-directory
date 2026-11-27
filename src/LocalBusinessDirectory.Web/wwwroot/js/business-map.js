// Mapa de ubicación en la ficha del negocio.
const element = document.getElementById('business-map');

if (element && window.lbdMaps) {
  await window.lbdMaps;
  const { Map } = await google.maps.importLibrary('maps');
  const { AdvancedMarkerElement } = await google.maps.importLibrary('marker');
  const position = { lat: Number(element.dataset.lat), lng: Number(element.dataset.lng) };
  const map = new Map(element, {
    center: position,
    zoom: 16,
    mapId: element.dataset.mapId,
    streetViewControl: false,
    mapTypeControl: false,
    fullscreenControl: false
  });
  new AdvancedMarkerElement({ map, position, title: element.dataset.name });
}
