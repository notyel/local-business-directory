// Comportamientos de interfaz genéricos, activados por atributos data-*.

// Mensajes descartables: [data-dismissible] con un botón [data-dismiss].
document.addEventListener('click', (event) => {
  const button = event.target.closest('[data-dismiss]');
  if (button) {
    button.closest('[data-dismissible]')?.remove();
  }
});

// Diálogos: [data-dialog-open="#id"] abre un <dialog>; [data-dialog-close] lo cierra.
document.addEventListener('click', (event) => {
  const opener = event.target.closest('[data-dialog-open]');
  if (opener) {
    const dialog = document.querySelector(opener.dataset.dialogOpen);
    if (dialog instanceof HTMLDialogElement) {
      event.preventDefault();
      dialog.showModal();
      dialog.querySelector('[autofocus]')?.focus();
    }
    return;
  }
  const closer = event.target.closest('[data-dialog-close]');
  if (closer) {
    closer.closest('dialog')?.close();
    return;
  }
  // Clic en el fondo del diálogo modal.
  if (event.target instanceof HTMLDialogElement && event.target.open) {
    const rect = event.target.getBoundingClientRect();
    const inside = event.clientX >= rect.left && event.clientX <= rect.right && event.clientY >= rect.top && event.clientY <= rect.bottom;
    if (!inside) {
      event.target.close();
    }
  }
});

// Compartir: Web Share API en móviles; en escritorio copia el enlace.
document.addEventListener('click', async (event) => {
  const button = event.target.closest('[data-share]');
  if (!button) {
    return;
  }
  const url = button.dataset.shareUrl ?? window.location.href;
  const title = button.dataset.shareTitle ?? document.title;
  if (navigator.share) {
    try {
      await navigator.share({ title, url });
    } catch {
      // El usuario canceló el diálogo de compartir.
    }
    return;
  }
  const label = button.querySelector('[data-share-label]');
  try {
    await navigator.clipboard.writeText(url);
    if (label) {
      const original = label.dataset.shareOriginal ??= label.textContent;
      label.textContent = button.dataset.shareDone ?? 'Enlace copiado';
      setTimeout(() => { label.textContent = original; }, 2500);
    }
  } catch {
    window.prompt('Copia este enlace:', url);
  }
});

// Campos de solo lectura con un enlace: al enfocarlos (teclado) o pulsarlos (ratón) se selecciona todo para copiarlo
// a mano. Con el ratón hace falta 'click': al soltar el botón el navegador deshace la selección hecha en 'focusin'.
const selectWholeField = (event) => {
  event.target.closest?.('[data-select-on-focus]')?.select();
};
document.addEventListener('focusin', selectWholeField);
document.addEventListener('click', selectWholeField);

// Listas largas: [data-show-more] oculta los [data-more-item="true"] mientras tenga data-collapsed="true";
// el botón [data-show-more-toggle] alterna entre "Mostrar más" y "Mostrar menos".
document.addEventListener('click', (event) => {
  const toggle = event.target.closest('[data-show-more-toggle]');
  const list = toggle?.closest('[data-show-more]');
  if (!list) {
    return;
  }
  const collapsed = list.dataset.collapsed !== 'true';
  list.dataset.collapsed = String(collapsed);
  toggle.setAttribute('aria-expanded', String(!collapsed));
  toggle.textContent = collapsed ? 'Mostrar más' : 'Mostrar menos';
});

// Navegación de secciones: resalta el enlace de la sección visible ([data-section-nav] > a[href^="#"]).
document.querySelectorAll('[data-section-nav]').forEach((nav) => {
  const links = [...nav.querySelectorAll('a[href^="#"]')];
  const sections = links.map((a) => document.getElementById(a.hash.slice(1))).filter(Boolean);
  if (!('IntersectionObserver' in window) || sections.length === 0) {
    return;
  }
  const observer = new IntersectionObserver((entries) => {
    entries.filter((e) => e.isIntersecting).forEach((entry) => {
      links.forEach((a) => a.setAttribute('aria-current', String(a.hash === `#${entry.target.id}`)));
    });
  }, { rootMargin: '-35% 0px -60% 0px' });
  sections.forEach((s) => observer.observe(s));
});

// Área de usuario en móvil: el menú es una barra deslizable; se centra la sección actual para que se vea.
const accountCurrent = document.querySelector('.account-nav [aria-current="page"]');
if (accountCurrent && accountCurrent.parentElement.scrollWidth > accountCurrent.parentElement.clientWidth) {
  const nav = accountCurrent.parentElement;
  nav.scrollLeft += accountCurrent.getBoundingClientRect().left - nav.getBoundingClientRect().left - (nav.clientWidth - accountCurrent.offsetWidth) / 2;
}

