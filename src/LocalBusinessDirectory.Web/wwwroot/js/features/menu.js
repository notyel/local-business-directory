// Página de menú: vista fotos/lista (recordada), buscador y filtro por categoría.
// Sin JavaScript se ve todo en fotos y los chips son anclas a cada sección.
const root = document.querySelector('[data-menu]');
if (root) {
  const normalize = (text) => text.normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase().trim();
  const sections = [...root.querySelectorAll('[data-menu-section]')];
  const empty = root.querySelector('[data-menu-empty]');
  const search = root.querySelector('[data-menu-search]');
  let category = '';

  const setView = (view) => {
    root.dataset.menuView = view;
    root.querySelectorAll('[data-menu-view-btn]').forEach((b) => b.setAttribute('aria-pressed', String(b.dataset.menuViewBtn === view)));
    try { localStorage.setItem('menu-view', view); } catch { /* sin almacenamiento */ }
  };

  const apply = () => {
    const q = normalize(search?.value ?? '');
    let shown = 0;
    sections.forEach((section) => {
      let count = 0;
      section.querySelectorAll('.menu-grid [data-menu-item]').forEach((item, i) => {
        const match = !q || normalize(item.dataset.menuItem).includes(q);
        item.hidden = !match;
        const row = section.querySelectorAll('.menu-list [data-menu-item]')[i];
        if (row) row.hidden = !match;
        if (match) count++;
      });
      section.hidden = count === 0 || (category !== '' && section.dataset.menuSection !== category);
      if (!section.hidden) shown++;
    });
    empty?.classList.toggle('hidden', shown > 0);
  };

  root.querySelectorAll('[data-menu-view-btn]').forEach((b) => b.addEventListener('click', () => setView(b.dataset.menuViewBtn)));
  try { const saved = localStorage.getItem('menu-view'); if (saved === 'list' || saved === 'grid') setView(saved); } catch { /* sin almacenamiento */ }

  search?.addEventListener('input', apply);
  root.querySelectorAll('[data-menu-filter]').forEach((link) => link.addEventListener('click', (event) => {
    event.preventDefault();
    category = link.dataset.menuFilter;
    root.querySelectorAll('[data-menu-filter]').forEach((l) => l.setAttribute('aria-current', String(l.dataset.menuFilter === category)));
    apply();
    document.getElementById('menu')?.scrollIntoView({ behavior: 'smooth', block: 'start' });
  }));
}
