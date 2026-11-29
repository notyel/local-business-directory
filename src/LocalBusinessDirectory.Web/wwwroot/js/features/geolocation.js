// "Usar mi ubicación" en formularios de búsqueda (form[data-geo-form] con [data-geolocate]):
// completa lat/lng, activa el radio y ordena por distancia.
document.addEventListener('click', (event) => {
  const button = event.target.closest('[data-geolocate]');
  if (!button) {
    return;
  }
  const form = button.closest('form[data-geo-form]') ?? document.querySelector('form[data-geo-form]');
  const status = form?.parentElement?.querySelector('[data-geo-status]') ?? document.querySelector('[data-geo-status]');
  const show = (message) => {
    if (status) {
      status.textContent = message;
      status.hidden = false;
    }
  };
  if (!form) {
    return;
  }
  if (!navigator.geolocation) {
    show('Tu navegador no permite obtener la ubicación.');
    return;
  }
  button.disabled = true;
  show('Obteniendo tu ubicación…');
  navigator.geolocation.getCurrentPosition(
    (position) => {
      const lat = form.querySelector('[data-geo-lat]');
      const lng = form.querySelector('[data-geo-lng]');
      lat.value = position.coords.latitude.toFixed(6);
      lng.value = position.coords.longitude.toFixed(6);
      lat.disabled = false;
      lng.disabled = false;
      // La ubicación exacta reemplaza a la ciudad seleccionada.
      form.querySelectorAll('[data-city-code]').forEach((input) => { input.disabled = true; });
      form.querySelector('[data-geo-radius]')?.removeAttribute('disabled');
      // El selector de orden puede estar fuera del formulario (atributo form="…").
      const sortSelect = form.querySelector('select[name="orden"]') ?? (form.id ? document.querySelector(`select[name="orden"][form="${form.id}"]`) : null);
      if (sortSelect) {
        sortSelect.querySelector('option[value="Distance"]')?.removeAttribute('disabled');
        sortSelect.value = 'Distance';
      } else {
        form.querySelector('[data-geo-sort]')?.removeAttribute('disabled');
      }
      // Formularios que no se envían solos (búsqueda avanzada): solo confirman que la ubicación quedó lista.
      if (form.hasAttribute('data-geo-no-submit')) {
        button.disabled = false;
        show('Ubicación lista: buscaremos cerca de ti dentro del radio elegido.');
        form.querySelector('[data-geo-clear]')?.removeAttribute('hidden');
        return;
      }
      form.submit();
    },
    (error) => {
      button.disabled = false;
      show(error.code === error.PERMISSION_DENIED
        ? 'No diste permiso para usar tu ubicación. Elige una ciudad para buscar.'
        : 'No pudimos obtener tu ubicación. Inténtalo de nuevo.');
    },
    { enableHighAccuracy: false, timeout: 10000, maximumAge: 300000 });
});

// Quitar la ubicación exacta en formularios que no se envían solos.
document.addEventListener('click', (event) => {
  const button = event.target.closest('[data-geo-clear]');
  if (!button) {
    return;
  }
  const form = button.closest('form[data-geo-form]');
  if (!form) {
    return;
  }
  form.querySelectorAll('[data-geo-lat], [data-geo-lng]').forEach((input) => { input.value = ''; input.disabled = true; });
  form.querySelector('[data-geo-radius]')?.setAttribute('disabled', '');
  form.querySelectorAll('[data-city-code]').forEach((input) => { input.disabled = false; });
  const sortSelect = form.querySelector('select[name="orden"]');
  if (sortSelect?.value === 'Distance') {
    sortSelect.value = 'Relevance';
  }
  sortSelect?.querySelector('option[value="Distance"]')?.setAttribute('disabled', '');
  const status = form.querySelector('[data-geo-status]');
  if (status) {
    status.hidden = true;
  }
  button.hidden = true;
});
