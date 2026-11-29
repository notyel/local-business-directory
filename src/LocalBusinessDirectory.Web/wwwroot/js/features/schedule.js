// Editor de horarios del negocio: mostrar/ocultar intervalos y copiar el lunes a los días hábiles.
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
