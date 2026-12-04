// Aparición suave de las secciones al hacer scroll (general: lo carga app.js en todas las páginas).
// Respeta "reducir movimiento" del sistema operativo (ver Styles/components/motion.css).

const reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

// Secciones del contenido principal y elementos marcados con [data-reveal] entran con un desvanecido suave.
const revealObserver = 'IntersectionObserver' in window && !reduceMotion
  ? new IntersectionObserver((entries) => {
    entries.forEach((entry) => {
      if (entry.isIntersecting) {
        entry.target.classList.add('is-visible');
        revealObserver.unobserve(entry.target);
      }
    });
  // threshold 0: basta con que la sección asome. Con un porcentaje, una sección más alta que la pantalla
  // (p. ej. un catálogo largo) nunca alcanzaba el umbral y se quedaba invisible.
  }, { rootMargin: '0px 0px -8% 0px', threshold: 0 })
  : null;

function observeReveal(root = document) {
  const targets = root.querySelectorAll('main section:not([data-no-reveal]), [data-reveal]');
  targets.forEach((el) => {
    // Lo que ya está en pantalla al cargar no se oculta (evita parpadeos en la primera vista).
    const rect = el.getBoundingClientRect();
    if (!revealObserver || rect.top < window.innerHeight * 0.9) {
      el.classList.add('is-visible');
      return;
    }
    el.classList.add('reveal');
    revealObserver.observe(el);
  });
}

observeReveal();
