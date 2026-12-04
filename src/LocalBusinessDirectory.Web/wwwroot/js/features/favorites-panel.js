// Panel de favoritos (/favoritos): quitar sin recargar con opción de deshacer, y búsqueda por nombre en la página actual.
import { appFetch } from '../core/http.js';

const panel = document.querySelector('[data-fav-panel]');
if (panel) {
  const undoBar = panel.querySelector('[data-fav-undo]');
  const undoText = panel.querySelector('[data-fav-undo-text]');
  const undoButton = panel.querySelector('[data-fav-undo-btn]');
  const search = panel.querySelector('[data-fav-search]');
  const empty = panel.querySelector('[data-fav-empty]');
  const rows = () => [...panel.querySelectorAll('[data-fav-row]')];
  let last = null;

  const bump = (row, delta) => {
    const keys = ['all', row.dataset.kind];
    if (row.dataset.open === 'true') {
      keys.push('open');
    }
    for (const key of keys) {
      const el = panel.querySelector(`[data-fav-count="${key}"]`);
      if (el) {
        el.textContent = String(Math.max(0, Number(el.textContent) + delta));
      }
    }
  };

  const applySearch = () => {
    const term = (search?.value ?? '').trim().toLowerCase();
    let visible = 0;
    for (const row of rows()) {
      const show = !row.dataset.removed && row.dataset.name.includes(term);
      row.hidden = !show;
      visible += show ? 1 : 0;
    }
    empty?.classList.toggle('hidden', visible > 0 || term === '');
  };

  const post = async (form, favorite) => {
    const body = new FormData(form);
    body.set('favorite', favorite ? 'true' : 'false');
    const response = await appFetch(form.action, { method: 'POST', body });
    return response.ok;
  };

  panel.addEventListener('submit', async (event) => {
    const form = event.target.closest('form[data-fav-remove]');
    if (!form) {
      return;
    }
    event.preventDefault();
    const row = form.closest('[data-fav-row]');
    if (!(await post(form, false))) {
      form.submit();
      return;
    }
    row.dataset.removed = 'true';
    row.hidden = true;
    bump(row, -1);
    last = { row, form };
    const name = row.querySelector('a')?.textContent?.trim() ?? 'la ficha';
    undoText.textContent = `Quitaste «${name}» de favoritos.`;
    undoBar.hidden = false;
    undoButton.focus();
  });

  undoButton?.addEventListener('click', async () => {
    if (!last || !(await post(last.form, true))) {
      return;
    }
    delete last.row.dataset.removed;
    bump(last.row, 1);
    last.row.querySelector('.fav-remove')?.focus();
    last = null;
    undoBar.hidden = true;
    applySearch();
  });

  search?.addEventListener('input', applySearch);
}
