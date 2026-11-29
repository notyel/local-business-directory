// Guardar / quitar favoritos sin recargar la página (form[data-favorite-form]).
import { appFetch } from '../core/http.js';

document.addEventListener('submit', async (event) => {
  const form = event.target.closest('form[data-favorite-form]');
  if (!form) {
    return;
  }
  event.preventDefault();
  const hidden = form.querySelector('input[name="favorite"]');
  const response = await appFetch(form.action, { method: 'POST', body: new FormData(form) });
  if (response.status === 401) {
    window.location.href = `/cuenta/ingresar?returnUrl=${encodeURIComponent(window.location.pathname + window.location.search)}`;
    return;
  }
  if (!response.ok) {
    return;
  }
  const data = await response.json();
  hidden.value = data.isFavorite ? 'false' : 'true';
  const button = form.querySelector('[data-favorite-button]');
  button.setAttribute('aria-pressed', String(data.isFavorite));
  button.classList.toggle('is-saved', data.isFavorite);
  button.classList.toggle('just-saved', data.isFavorite);
  const label = form.querySelector('[data-favorite-label]');
  if (label) {
    label.textContent = data.isFavorite ? (label.dataset.on ?? 'Guardado') : (label.dataset.off ?? 'Guardar');
  }
  const icon = form.querySelector('[data-favorite-icon]');
  icon.classList.toggle('fill-rojo-500', data.isFavorite);
  icon.classList.toggle('text-rojo-500', data.isFavorite);
  icon.classList.toggle('fill-none', !data.isFavorite);
});
