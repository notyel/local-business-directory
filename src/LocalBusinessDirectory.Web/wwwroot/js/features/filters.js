// Panel de filtros de resultados ([data-filters-panel] + form[data-filters-form]).
// Escritorio: cada cambio aplica los filtros al instante. Móvil: hoja a pantalla completa con "Ver resultados".
const desktop = window.matchMedia('(min-width: 1024px)');

const panel = document.querySelector('[data-filters-panel]');
const form = document.querySelector('form[data-filters-form]');
const openers = document.querySelectorAll('[data-filters-open]');
let lastFocus = null;

function setOpen(open) {
  if (!panel) {
    return;
  }
  panel.dataset.open = String(open);
  document.documentElement.classList.toggle('filters-locked', open);
  openers.forEach((button) => button.setAttribute('aria-expanded', String(open)));
  if (open) {
    lastFocus = document.activeElement;
    panel.setAttribute('role', 'dialog');
    panel.setAttribute('aria-modal', 'true');
    // La visibilidad cambia al iniciar la transición; después el botón de cierre puede recibir el foco.
    setTimeout(() => panel.querySelector('[data-filters-close]')?.focus(), 60);
  } else {
    panel.removeAttribute('role');
    panel.removeAttribute('aria-modal');
    lastFocus?.focus?.();
  }
}

openers.forEach((button) => button.addEventListener('click', () => setOpen(true)));
panel?.querySelector('[data-filters-close]')?.addEventListener('click', () => setOpen(false));

document.addEventListener('keydown', (event) => {
  if (event.key === 'Escape' && panel?.dataset.open === 'true') {
    setOpen(false);
  }
});

// Al pasar a escritorio con la hoja abierta, se libera el bloqueo de desplazamiento.
desktop.addEventListener('change', (event) => {
  if (event.matches && panel?.dataset.open === 'true') {
    setOpen(false);
  }
});

// Escritorio: aplicar al cambiar. Se omiten los campos de texto (se envían con Enter) y el
// departamento (primero carga sus municipios).
form?.addEventListener('change', (event) => {
  const target = event.target;
  if (!desktop.matches || target.matches('[data-no-auto-submit], [data-department-select], input[type="search"], input[type="text"]')) {
    return;
  }
  form.requestSubmit();
});

// Selects asociados al formulario desde fuera (p. ej. "Ordenar por" con form="search-form").
document.querySelectorAll('select[data-auto-submit]').forEach((select) => {
  select.addEventListener('change', () => select.form?.requestSubmit());
});

// URLs limpias: no enviar parámetros vacíos ni el orden por defecto.
form?.addEventListener('submit', () => {
  [...form.elements].forEach((el) => {
    if (el.name && !el.disabled && (el.value === '' || (el.name === 'orden' && el.value === 'Relevance'))) {
      el.disabled = true;
      el.dataset.cleaned = 'true';
    }
  });
});

// Al volver con Atrás (bfcache), reactivar los campos deshabilitados al enviar.
window.addEventListener('pageshow', () => {
  form?.querySelectorAll('[data-cleaned]').forEach((el) => { el.disabled = false; delete el.dataset.cleaned; });
  document.querySelectorAll('[form="search-form"][data-cleaned]').forEach((el) => { el.disabled = false; delete el.dataset.cleaned; });
});

// "Cerca de mí" de los filtros rápidos: usa el botón de ubicación del formulario de filtros.
document.querySelectorAll('[data-geolocate-proxy]').forEach((button) => {
  button.addEventListener('click', () => form?.querySelector('[data-geolocate]')?.click());
});
