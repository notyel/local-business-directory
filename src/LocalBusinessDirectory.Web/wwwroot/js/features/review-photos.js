// Fotos en reseñas: vista previa y límite al subir (form[data-review-form]) y visor de fotos a pantalla completa
// (enlaces a[data-photo-viewer="grupo"] + dialog[data-photo-viewer-dialog]). Sin JavaScript, los enlaces abren la imagen.

// ───── Carga con vista previa ─────
document.querySelectorAll('form[data-review-form]').forEach((form) => {
  const input = form.querySelector('[data-photo-input]');
  const previews = form.querySelector('[data-photo-previews]');
  const hint = form.querySelector('[data-photo-hint]');
  const drop = form.querySelector('[data-photo-drop]');
  const max = Number(form.dataset.maxPhotos || 4);
  const allowed = ['image/jpeg', 'image/png', 'image/webp'];
  const maxBytes = 5 * 1024 * 1024;
  if (!input || !previews) {
    return;
  }

  let files = [];
  const kept = () => form.querySelectorAll('[data-remove-photo]:not(:checked)').length;
  const remaining = () => max - kept() - files.length;

  const sync = () => {
    // El input conserva la selección acumulada (DataTransfer permite reconstruir su FileList).
    const transfer = new DataTransfer();
    files.forEach((file) => transfer.items.add(file));
    input.files = transfer.files;

    previews.querySelectorAll('img').forEach((img) => URL.revokeObjectURL(img.src));
    previews.replaceChildren(...files.map((file, index) => {
      const item = document.createElement('li');
      item.className = 'photo-preview';
      const img = document.createElement('img');
      img.src = URL.createObjectURL(file);
      img.alt = `Vista previa: ${file.name}`;
      const remove = document.createElement('button');
      remove.type = 'button';
      remove.setAttribute('aria-label', `Quitar ${file.name}`);
      remove.textContent = '✕';
      remove.addEventListener('click', () => {
        files.splice(index, 1);
        sync();
      });
      item.append(img, remove);
      return item;
    }));

    const left = Math.max(0, remaining());
    if (hint) {
      hint.textContent = left === 0
        ? `Llegaste al máximo de ${max} fotos por reseña.`
        : `Te ${left === 1 ? 'queda 1 espacio' : `quedan ${left} espacios`} para fotos.`;
    }
    drop?.setAttribute('aria-disabled', left === 0 ? 'true' : 'false');
  };

  const add = (list) => {
    const rejected = [];
    [...list].forEach((file) => {
      if (!allowed.includes(file.type)) {
        rejected.push(`${file.name}: formato no permitido`);
      } else if (file.size > maxBytes) {
        rejected.push(`${file.name}: supera 5 MB`);
      } else if (remaining() <= 0) {
        rejected.push(`${file.name}: máximo ${max} fotos`);
      } else {
        files.push(file);
      }
    });
    sync();
    if (rejected.length > 0 && hint) {
      hint.textContent = `No se agregaron: ${rejected.join('; ')}.`;
    }
  };

  // "change" reemplaza la selección del input: las fotos nuevas se suman a las ya elegidas.
  input.addEventListener('change', () => add([...input.files]));

  form.querySelectorAll('[data-remove-photo]').forEach((box) => box.addEventListener('change', sync));

  if (drop) {
    ['dragenter', 'dragover'].forEach((type) => drop.addEventListener(type, (event) => {
      event.preventDefault();
      drop.dataset.dragging = '';
    }));
    ['dragleave', 'drop'].forEach((type) => drop.addEventListener(type, () => delete drop.dataset.dragging));
    drop.addEventListener('drop', (event) => {
      event.preventDefault();
      add(event.dataTransfer?.files ?? []);
    });
  }
});

// ───── Visor de fotos ─────
const dialog = document.querySelector('dialog[data-photo-viewer-dialog]');
if (dialog) {
  const image = dialog.querySelector('[data-photo-viewer-image]');
  const caption = dialog.querySelector('[data-photo-viewer-caption]');
  const prev = dialog.querySelector('[data-photo-viewer-prev]');
  const next = dialog.querySelector('[data-photo-viewer-next]');
  let group = [];
  let index = 0;
  let opener = null;

  const show = () => {
    const link = group[index];
    image.src = link.href;
    image.alt = link.querySelector('img')?.alt ?? '';
    caption.textContent = `${link.dataset.caption ?? ''}${group.length > 1 ? ` — ${index + 1} de ${group.length}` : ''}`;
    prev.disabled = index === 0;
    next.disabled = index === group.length - 1;
  };

  document.addEventListener('click', (event) => {
    const link = event.target.closest('a[data-photo-viewer]');
    if (!link || event.ctrlKey || event.metaKey || event.shiftKey) {
      return;
    }
    event.preventDefault();
    group = [...document.querySelectorAll(`a[data-photo-viewer="${CSS.escape(link.dataset.photoViewer)}"]`)];
    index = group.indexOf(link);
    opener = link;
    show();
    dialog.showModal();
  });

  prev.addEventListener('click', () => { if (index > 0) { index--; show(); } });
  next.addEventListener('click', () => { if (index < group.length - 1) { index++; show(); } });
  dialog.querySelector('[data-photo-viewer-close]').addEventListener('click', () => dialog.close());
  dialog.addEventListener('click', (event) => { if (event.target === dialog || event.target.classList.contains('photo-viewer-inner')) { dialog.close(); } });
  dialog.addEventListener('keydown', (event) => {
    if (event.key === 'ArrowLeft') { prev.click(); }
    if (event.key === 'ArrowRight') { next.click(); }
  });
  dialog.addEventListener('close', () => { image.removeAttribute('src'); opener?.focus(); });
}
