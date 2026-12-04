// Componente FlashPopup (ViewComponents/FlashPopupViewComponent.cs, Styles/components/flash-popup.css).
// Llega con [open] para verse sin JavaScript; aquí se reabre como modal y se cierra con animación
// (botones, Esc o clic en el fondo).

const popup = document.querySelector('dialog[data-flash-popup]');
if (popup) {
  const reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
  const card = popup.querySelector('.flash-card');
  let closing = false;

  const dismiss = () => {
    if (closing || !popup.open) {
      return;
    }
    closing = true;
    if (reduceMotion.matches || !card) {
      popup.close();
      return;
    }
    popup.classList.add('is-closing');
    const done = () => popup.close();
    card.addEventListener('animationend', done, { once: true });
    setTimeout(done, 300); // Por si el navegador no emite animationend.
  };

  // Se quita el atributo (no close(): su evento «close» llegaría después y borraría la ventana recién abierta).
  popup.removeAttribute('open');
  popup.showModal();

  popup.querySelector('[data-flash-popup-close]')?.addEventListener('click', dismiss);
  popup.querySelector('form[method="dialog"]')?.addEventListener('submit', (event) => { event.preventDefault(); dismiss(); });
  popup.addEventListener('cancel', (event) => { event.preventDefault(); dismiss(); });
  // stopPropagation: el cierre genérico de core/ui.js (clic en el fondo) cerraría sin animación.
  popup.addEventListener('click', (event) => { if (event.target === popup) { event.stopPropagation(); dismiss(); } });
  popup.addEventListener('close', () => popup.remove());
}
