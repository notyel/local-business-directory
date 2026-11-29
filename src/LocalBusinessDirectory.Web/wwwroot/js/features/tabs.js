// Pestañas accesibles (role="tablist"): [data-tabs] > [data-tab][aria-controls] + [data-tab-panel].
// Flechas izquierda/derecha cambian de pestaña. Uso: Home/_LocalPicks.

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
