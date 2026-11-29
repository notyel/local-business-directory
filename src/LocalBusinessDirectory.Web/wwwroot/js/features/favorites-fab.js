// Botón flotante de favoritos ([data-fav-fab]): abre y cierra la lengüeta de accesos rápidos.
// Se cierra con el botón ×, con Escape o al hacer clic fuera.
const root = document.querySelector('[data-fav-fab]');

if (root) {
  const toggle = root.querySelector('[data-fav-fab-toggle]');
  const panel = root.querySelector('[data-fav-fab-panel]');
  const reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
  let hideTimer;

  const isOpen = () => toggle.getAttribute('aria-expanded') === 'true';

  const open = () => {
    clearTimeout(hideTimer);
    panel.hidden = false;
    toggle.setAttribute('aria-expanded', 'true');
    toggle.setAttribute('aria-label', 'Cerrar favoritos y recomendaciones');
    requestAnimationFrame(() => panel.classList.add('is-open'));
    panel.querySelector('a')?.focus({ preventScroll: true });
  };

  const close = ({ returnFocus = false } = {}) => {
    if (!isOpen()) {
      return;
    }
    toggle.setAttribute('aria-expanded', 'false');
    toggle.setAttribute('aria-label', 'Abrir favoritos y recomendaciones');
    panel.classList.remove('is-open');
    hideTimer = setTimeout(() => { panel.hidden = true; }, reduceMotion.matches ? 0 : 200);
    if (returnFocus) {
      toggle.focus();
    }
  };

  toggle.addEventListener('click', () => (isOpen() ? close() : open()));
  root.querySelector('[data-fav-fab-close]')?.addEventListener('click', () => close({ returnFocus: true }));

  document.addEventListener('keydown', (event) => {
    if (event.key === 'Escape' && isOpen()) {
      close({ returnFocus: true });
    }
  });

  document.addEventListener('click', (event) => {
    if (isOpen() && !root.contains(event.target)) {
      close();
    }
  });
}
