// Movimiento y fluidez: aparición de secciones al hacer scroll, pestañas accesibles y recomendaciones locales
// en la portada cuando se detecta la ciudad. Respeta "reducir movimiento" del sistema operativo (ver motion.css).

const reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

// ───── Aparición al hacer scroll ─────
// Secciones del contenido principal y elementos marcados con [data-reveal] entran con un desvanecido suave.
const revealObserver = 'IntersectionObserver' in window && !reduceMotion
  ? new IntersectionObserver((entries) => {
    entries.forEach((entry) => {
      if (entry.isIntersecting) {
        entry.target.classList.add('is-visible');
        revealObserver.unobserve(entry.target);
      }
    });
  }, { rootMargin: '0px 0px -8% 0px', threshold: 0.08 })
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

// ───── Pestañas (role="tablist") ─────
function selectTab(tab) {
  const root = tab.closest('[data-tabs]');
  if (!root) {
    return;
  }
  root.querySelectorAll('[data-tab]').forEach((t) => {
    const selected = t === tab;
    t.setAttribute('aria-selected', selected ? 'true' : 'false');
    t.tabIndex = selected ? 0 : -1;
  });
  root.querySelectorAll('[data-tab-panel]').forEach((panel) => {
    const show = panel.id === tab.getAttribute('aria-controls');
    panel.hidden = !show;
    if (show) {
      panel.classList.remove('is-entering');
      void panel.offsetWidth; // reinicia la animación
      panel.classList.add('is-entering');
    }
  });
}

document.addEventListener('click', (event) => {
  const tab = event.target.closest('[data-tab]');
  if (tab) {
    selectTab(tab);
  }
});

document.addEventListener('keydown', (event) => {
  const tab = event.target.closest?.('[data-tab]');
  if (!tab || !['ArrowRight', 'ArrowLeft'].includes(event.key)) {
    return;
  }
  const tabs = [...tab.closest('[role="tablist"]').querySelectorAll('[data-tab]')];
  const next = tabs[(tabs.indexOf(tab) + (event.key === 'ArrowRight' ? 1 : tabs.length - 1)) % tabs.length];
  next.focus();
  selectTab(next);
});

// ───── Recomendaciones locales en la portada ─────
// Si el visitante entra sin ciudad y el navegador la detecta, se cargan sin recargar la página.
const picks = document.querySelector('[data-local-picks]');
document.addEventListener('nayuba:city', async (event) => {
  if (!picks || picks.querySelector('section')) {
    return;
  }
  picks.innerHTML = '<div class="pick-skeleton" aria-hidden="true"><span></span><span></span><span></span><span></span></div>';
  picks.classList.remove('empty:hidden');
  try {
    const response = await fetch(`${picks.dataset.endpoint}?municipio=${encodeURIComponent(event.detail.code)}`, { headers: { 'X-Requested-With': 'fetch' } });
    if (response.status !== 200) {
      picks.innerHTML = '';
      return;
    }
    picks.innerHTML = await response.text();
    picks.firstElementChild?.classList.add('fade-in');
  } catch {
    picks.innerHTML = '';
  }
});
