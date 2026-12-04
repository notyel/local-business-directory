// Galería deslizable de las tarjetas ([data-card-gallery]): flechas, puntos y contador sincronizados con el scroll.
// Delegado en el documento para cubrir también las tarjetas que llegan por fetch (resultados, mapa).

const slideIndex = (track) => Math.round(track.scrollLeft / Math.max(track.clientWidth, 1));

function sync(gallery) {
  const track = gallery.querySelector('[data-gallery-track]');
  if (!track) {
    return;
  }
  const total = track.children.length;
  const index = Math.min(slideIndex(track), total - 1);
  gallery.querySelectorAll('[data-gallery-dot]').forEach((dot, i) => dot.classList.toggle('is-active', i === index));
  const count = gallery.querySelector('[data-gallery-count]');
  if (count) {
    count.textContent = `${index + 1} / ${total}`;
  }
  const prev = gallery.querySelector('[data-gallery-prev]');
  const next = gallery.querySelector('[data-gallery-next]');
  if (prev) prev.disabled = index === 0;
  if (next) next.disabled = index === total - 1;
}

document.addEventListener('click', (event) => {
  const button = event.target.closest('[data-gallery-prev], [data-gallery-next]');
  // Los botones de la galería de la ficha (gallery-layouts.js) usan los mismos atributos: solo se atienden los de tarjetas.
  const gallery = button?.closest('[data-card-gallery]');
  if (!gallery) {
    return;
  }
  event.preventDefault();
  const track = gallery.querySelector('[data-gallery-track]');
  const step = button.hasAttribute('data-gallery-next') ? 1 : -1;
  const reduce = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  track.scrollTo({ left: (slideIndex(track) + step) * track.clientWidth, behavior: reduce ? 'auto' : 'smooth' });
});

// scroll no burbujea: se escucha en fase de captura.
document.addEventListener('scroll', (event) => {
  const track = event.target instanceof Element ? event.target.closest('[data-gallery-track]') : null;
  if (track) {
    sync(track.closest('[data-card-gallery]'));
  }
}, { capture: true, passive: true });

const init = (root = document) => root.querySelectorAll('[data-card-gallery]').forEach(sync);
init();
new MutationObserver((records) => {
  for (const record of records) {
    record.addedNodes.forEach((node) => node instanceof Element && init(node));
  }
}).observe(document.body, { childList: true, subtree: true });
