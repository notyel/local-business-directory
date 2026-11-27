// Interacciones comunes del sitio. Módulo ES sin dependencias.

/** Token antifalsificación incluido en cualquier formulario de la página. */
export function csrfToken() {
  return document.querySelector('input[name="__RequestVerificationToken"]')?.value ?? '';
}

/** fetch() con el token CSRF y la marca de petición parcial. */
export async function appFetch(url, options = {}) {
  const headers = new Headers(options.headers ?? {});
  headers.set('X-Requested-With', 'fetch');
  if ((options.method ?? 'GET').toUpperCase() !== 'GET') {
    headers.set('RequestVerificationToken', csrfToken());
  }
  return fetch(url, { credentials: 'same-origin', ...options, headers });
}

// Mensajes descartables.
document.addEventListener('click', (event) => {
  const button = event.target.closest('[data-dismiss]');
  if (button) {
    button.closest('[data-dismissible]')?.remove();
  }
});

// Confirmación de acciones destructivas.
document.addEventListener('submit', (event) => {
  const message = event.submitter?.dataset.confirm ?? event.target.closest('form[data-confirm]')?.dataset.confirm;
  if (message && !window.confirm(message)) {
    event.preventDefault();
    event.stopImmediatePropagation();
  }
});

// Favoritos sin recargar la página.
document.addEventListener('submit', async (event) => {
  const form = event.target.closest('form[data-favorite-form]');
  if (!form) {
    return;
  }
  event.preventDefault();
  const hidden = form.querySelector('input[name="favorite"]');
  const response = await appFetch(form.action, { method: 'POST', body: new FormData(form) });
  if (response.status === 401) {
    window.location.href = `/cuenta/ingresar?returnUrl=${encodeURIComponent(window.location.pathname)}`;
    return;
  }
  if (!response.ok) {
    return;
  }
  const data = await response.json();
  hidden.value = data.isFavorite ? 'false' : 'true';
  const button = form.querySelector('[data-favorite-button]');
  button.setAttribute('aria-pressed', String(data.isFavorite));
  form.querySelector('[data-favorite-label]').textContent = data.isFavorite ? 'Guardado' : 'Guardar';
  const icon = form.querySelector('[data-favorite-icon]');
  icon.classList.toggle('fill-red-500', data.isFavorite);
  icon.classList.toggle('text-red-500', data.isFavorite);
  icon.classList.toggle('fill-none', !data.isFavorite);
});

// Registro de interacciones (llamar, WhatsApp, web, correo, cómo llegar) sin bloquear la navegación.
document.addEventListener('click', (event) => {
  const link = event.target.closest('[data-track][data-business]');
  if (!link || !navigator.sendBeacon) {
    return;
  }
  const body = new FormData();
  body.append('businessId', link.dataset.business);
  body.append('type', link.dataset.track);
  navigator.sendBeacon('/a/evento', body);
});

// Selector dependiente departamento → municipio.
document.addEventListener('change', async (event) => {
  const select = event.target.closest('select[data-department-select]');
  if (!select) {
    return;
  }
  const target = document.querySelector(select.dataset.target);
  if (!target) {
    return;
  }
  if (!select.value) {
    target.innerHTML = `<option value="">${select.dataset.emptyLabel ?? 'Todos los municipios'}</option>`;
    target.disabled = true;
    return;
  }
  const response = await fetch(`/geo/municipios?departamento=${encodeURIComponent(select.value)}`);
  if (response.ok) {
    target.innerHTML = await response.text();
    if (select.dataset.emptyLabel && target.options.length > 0) {
      target.options[0].textContent = select.dataset.emptyLabel;
    }
    target.disabled = false;
  }
  target.dispatchEvent(new Event('municipalities-loaded', { bubbles: true }));
});

// Limitar la cantidad de opciones en selects múltiples.
document.addEventListener('change', (event) => {
  const select = event.target.closest('select[data-max-selected]');
  if (!select) {
    return;
  }
  const max = Number(select.dataset.maxSelected);
  const selected = [...select.selectedOptions];
  if (selected.length > max) {
    selected.at(-1).selected = false;
    window.alert(`Puedes elegir hasta ${max} opciones.`);
  }
});

// "Usar mi ubicación": completa lat/lng y envía el formulario de búsqueda.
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
      form.querySelector('[data-geo-radius]')?.removeAttribute('disabled');
      const sortSelect = form.querySelector('select[name="orden"]');
      if (sortSelect) {
        sortSelect.querySelector('option[value="Distance"]')?.removeAttribute('disabled');
        sortSelect.value = 'Distance';
      } else {
        form.querySelector('[data-geo-sort]')?.removeAttribute('disabled');
      }
      form.submit();
    },
    (error) => {
      button.disabled = false;
      show(error.code === error.PERMISSION_DENIED
        ? 'No diste permiso para usar tu ubicación. Puedes buscar por departamento y municipio.'
        : 'No pudimos obtener tu ubicación. Inténtalo de nuevo.');
    },
    { enableHighAccuracy: false, timeout: 10000, maximumAge: 300000 });
});

// Horarios: mostrar/ocultar intervalos y copiar lunes a días hábiles.
document.querySelectorAll('[data-schedule-form]').forEach((form) => {
  form.addEventListener('click', (event) => {
    const add = event.target.closest('[data-add-interval]');
    if (add) {
      const hidden = add.parentElement.querySelector('[data-interval].hidden');
      hidden?.classList.remove('hidden');
      return;
    }
    const clear = event.target.closest('[data-clear-interval]');
    if (clear) {
      clear.closest('[data-interval]').querySelectorAll('input[type="time"]').forEach((input) => { input.value = ''; });
      return;
    }
    if (event.target.closest('[data-copy-monday]')) {
      const monday = form.querySelector('[data-day="1"]');
      const source = [...monday.querySelectorAll('[data-interval]')].map((row) => [...row.querySelectorAll('input[type="time"]')].map((i) => i.value));
      [2, 3, 4, 5].forEach((day) => {
        form.querySelectorAll(`[data-day="${day}"] [data-interval]`).forEach((row, index) => {
          const inputs = row.querySelectorAll('input[type="time"]');
          inputs[0].value = source[index]?.[0] ?? '';
          inputs[1].value = source[index]?.[1] ?? '';
          row.classList.toggle('hidden', index > 0 && !inputs[0].value);
        });
      });
    }
  });
});

// Excepciones: deshabilitar horas si el día está cerrado.
document.querySelectorAll('[data-exception-closed]').forEach((checkbox) => {
  const sync = () => document.querySelectorAll('[data-exception-time]').forEach((input) => { input.disabled = checkbox.checked; });
  checkbox.addEventListener('change', sync);
  sync();
});
