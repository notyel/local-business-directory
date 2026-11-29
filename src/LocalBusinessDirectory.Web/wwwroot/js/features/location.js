// Selector de ciudad con autocompletado (patrón ARIA combobox) y ubicación persistente.
// Marcado: [data-city-combobox] > input[data-city-input] + input[type=hidden][data-city-code] + ul[role=listbox]
// Sin JS, el formulario del diálogo de ubicación usa el <select> de respaldo y se envía a /ubicacion.
import { debounce } from '../core/http.js';

const COOKIE = 'nayuba_ubicacion';

/** Guarda la ciudad elegida para próximas visitas (1 año). */
function rememberCity(code) {
  const value = code ? encodeURIComponent(code) : '';
  const maxAge = code ? 60 * 60 * 24 * 365 : 0;
  document.cookie = `${COOKIE}=${value}; path=/; max-age=${maxAge}; samesite=lax${location.protocol === 'https:' ? '; secure' : ''}`;
}

function setup(root) {
  const input = root.querySelector('[data-city-input]');
  const hidden = root.querySelector('[data-city-code]');
  const list = root.querySelector('[role="listbox"]');
  if (!input || !hidden || !list) {
    return;
  }

  let options = [];
  let active = -1;

  const close = () => {
    list.hidden = true;
    input.setAttribute('aria-expanded', 'false');
    input.removeAttribute('aria-activedescendant');
    active = -1;
  };

  const highlight = (index) => {
    active = index;
    [...list.children].forEach((li, i) => li.setAttribute('aria-selected', String(i === index)));
    const current = list.children[index];
    if (current?.id) {
      input.setAttribute('aria-activedescendant', current.id);
      current.scrollIntoView({ block: 'nearest' });
    }
  };

  const choose = (index) => {
    const option = options[index];
    if (!option) {
      return;
    }
    input.value = option.fullName;
    hidden.value = option.code;
    hidden.disabled = false;
    if (root.hasAttribute('data-remember')) {
      rememberCity(option.code);
    }
    root.dispatchEvent(new CustomEvent('city-selected', { bubbles: true, detail: option }));
    close();
  };

  const render = () => {
    list.innerHTML = '';
    if (options.length === 0) {
      const empty = document.createElement('li');
      empty.className = 'combo-empty';
      empty.textContent = 'No encontramos esa ciudad o municipio.';
      list.append(empty);
    }
    options.forEach((option, i) => {
      const li = document.createElement('li');
      li.id = `${list.id}-${i}`;
      li.className = 'combo-option';
      li.setAttribute('role', 'option');
      li.setAttribute('aria-selected', 'false');
      li.textContent = option.name;
      const small = document.createElement('small');
      small.textContent = option.department;
      li.append(small);
      li.addEventListener('mousedown', (e) => { e.preventDefault(); choose(i); });
      list.append(li);
    });
    list.hidden = false;
    input.setAttribute('aria-expanded', 'true');
  };

  const search = debounce(async () => {
    const q = input.value.trim();
    if (q.length < 2) {
      close();
      return;
    }
    try {
      const response = await fetch(`/geo/ciudades?q=${encodeURIComponent(q)}`, { headers: { Accept: 'application/json' } });
      options = response.ok ? await response.json() : [];
    } catch {
      options = [];
    }
    render();
    if (options.length > 0) {
      highlight(0);
    }
  }, 180);

  input.addEventListener('input', () => {
    // Escribir invalida la ciudad anterior hasta que se elija una nueva.
    hidden.value = '';
    search();
  });
  input.addEventListener('focus', () => input.select());
  input.addEventListener('blur', () => setTimeout(close, 120));
  input.addEventListener('keydown', (event) => {
    if (list.hidden && event.key === 'ArrowDown') {
      search();
      return;
    }
    if (list.hidden) {
      return;
    }
    if (event.key === 'ArrowDown') {
      event.preventDefault();
      highlight(Math.min(active + 1, options.length - 1));
    } else if (event.key === 'ArrowUp') {
      event.preventDefault();
      highlight(Math.max(active - 1, 0));
    } else if (event.key === 'Enter' && active >= 0) {
      event.preventDefault();
      choose(active);
    } else if (event.key === 'Escape') {
      close();
    }
  });
}

document.querySelectorAll('[data-city-combobox]').forEach(setup);

// "Cualquier ciudad": limpia la selección guardada.
document.addEventListener('click', (event) => {
  const clear = event.target.closest('[data-city-clear]');
  if (!clear) {
    return;
  }
  const root = clear.closest('form')?.querySelector('[data-city-combobox]');
  root?.querySelectorAll('[data-city-input], [data-city-code]').forEach((el) => { el.value = ''; });
  rememberCity('');
});

// Formularios GET: no enviar "municipio=" vacío (URLs de búsqueda más limpias).
document.addEventListener('submit', (event) => {
  const form = event.target;
  if (form.method?.toLowerCase() !== 'get') {
    return;
  }
  form.querySelectorAll('[data-city-code]').forEach((input) => {
    if (!input.value) {
      input.disabled = true;
    }
  });
});

// Detección automática de la ciudad: en el inicio ([data-auto-locate]), si el visitante aún no eligió ciudad,
// el navegador pide permiso de ubicación una sola vez. Con permiso, se elige el municipio más cercano.
const AUTO_KEY = 'nayuba_ubicacion_preguntada';

function applyCity(city) {
  rememberCity(city.code);
  document.querySelectorAll('[data-city-combobox]').forEach((root) => {
    const input = root.querySelector('[data-city-input]');
    const hidden = root.querySelector('[data-city-code]');
    if (input && hidden && !hidden.value) {
      input.value = city.fullName;
      hidden.value = city.code;
      hidden.disabled = false;
    }
  });
  document.querySelectorAll('[data-city-label]').forEach((el) => { el.textContent = city.name; });
  document.querySelectorAll('[data-city-eyebrow]').forEach((el) => { el.textContent = `Explorando ${city.fullName}`; });
  document.dispatchEvent(new CustomEvent('nayuba:city', { detail: city }));
}

function autoLocate() {
  const hasCity = document.cookie.split('; ').some((c) => c.startsWith(`${COOKIE}=`) && c.length > COOKIE.length + 1);
  let asked = false;
  try {
    asked = localStorage.getItem(AUTO_KEY) === '1';
  } catch {
    // Almacenamiento no disponible (modo privado estricto): se pregunta igual.
  }
  if (hasCity || asked || !navigator.geolocation || !window.isSecureContext) {
    return;
  }
  try {
    localStorage.setItem(AUTO_KEY, '1');
  } catch {
    // Sin almacenamiento, el navegador recuerda por sí mismo si el permiso fue negado.
  }
  navigator.geolocation.getCurrentPosition(async (position) => {
    const { latitude, longitude } = position.coords;
    try {
      const response = await fetch(`/geo/cercano?lat=${latitude.toFixed(5)}&lng=${longitude.toFixed(5)}`, { headers: { Accept: 'application/json' } });
      if (response.ok) {
        applyCity(await response.json());
      }
    } catch {
      // Sin conexión: el visitante puede elegir la ciudad manualmente.
    }
  }, () => {
    // Permiso negado o no disponible: se mantiene "Elige tu ciudad".
  }, { enableHighAccuracy: false, timeout: 10000, maximumAge: 600000 });
}

if (document.querySelector('[data-auto-locate]')) {
  autoLocate();
}
