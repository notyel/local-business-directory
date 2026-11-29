// Mejoras progresivas de formularios. Sin JS, todos los formularios funcionan igual (validación en servidor).

// Confirmación de acciones destructivas: data-confirm en el formulario o en el botón.
document.addEventListener('submit', (event) => {
  const message = event.submitter?.dataset.confirm ?? event.target.closest('form[data-confirm]')?.dataset.confirm;
  if (message && !window.confirm(message)) {
    event.preventDefault();
    event.stopImmediatePropagation();
  }
});

// Estado de carga: al enviar, el botón muestra un indicador y se bloquea para evitar dobles envíos.
document.addEventListener('submit', (event) => {
  const form = event.target;
  // Se evalúa después de los demás manejadores: si alguno canceló el envío (fetch, confirmación), no se marca.
  setTimeout(() => {
    if (event.defaultPrevented || form.matches('[data-no-loading]')) {
      return;
    }
    const button = event.submitter ?? form.querySelector('button[type="submit"], button:not([type])');
    if (button) {
      button.dataset.loading = 'true';
      button.setAttribute('aria-busy', 'true');
      button.disabled = true;
    }
  }, 0);
});

// Al volver con el botón Atrás (bfcache) los botones deben quedar utilizables.
window.addEventListener('pageshow', () => {
  document.querySelectorAll('[data-loading="true"]').forEach((button) => {
    delete button.dataset.loading;
    button.removeAttribute('aria-busy');
    button.disabled = false;
  });
});

// Contador de caracteres: textarea[data-char-count] con maxlength.
document.querySelectorAll('textarea[data-char-count][maxlength]').forEach((textarea) => {
  const counter = document.createElement('p');
  counter.className = 'hint text-right tabular-nums';
  counter.setAttribute('aria-live', 'polite');
  const update = () => { counter.textContent = `${textarea.value.length} / ${textarea.maxLength}`; };
  textarea.insertAdjacentElement('afterend', counter);
  textarea.addEventListener('input', update);
  update();
});

// Primer campo con error: recibe el foco para que el usuario sepa qué corregir.
const firstInvalid = document.querySelector('.input-validation-error, [aria-invalid="true"]');
if (firstInvalid instanceof HTMLElement) {
  firstInvalid.focus({ preventScroll: false });
}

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

// Secciones que dependen del tipo de ficha (negocio / lugar de interés): [data-kind-switch] con [data-kind-only].
document.querySelectorAll('form[data-kind-switch]').forEach((form) => {
  const sync = () => {
    const kind = form.querySelector('input[name="Input.Kind"]:checked')?.value ?? form.querySelector('input[name="Input.Kind"]')?.value;
    form.querySelectorAll('[data-kind-only]').forEach((el) => { el.hidden = el.dataset.kindOnly !== kind; });
  };
  form.addEventListener('change', (event) => {
    if (event.target.name === 'Input.Kind') {
      sync();
    }
  });
  sync();
});
