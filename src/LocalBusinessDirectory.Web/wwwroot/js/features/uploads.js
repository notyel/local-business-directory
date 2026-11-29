// Cargador de imágenes (Shared/Forms/_ImageDropzone): arrastrar y soltar, vista previa, validación de tipo y tamaño
// en el navegador y subida con barra de progreso. Con varias fotos, cada una se sube por separado (el servidor recibe
// una por petición) y su resultado se muestra en la lista. Sin JavaScript queda un <input type="file"> normal.
//
//   <div data-dropzone data-max-bytes="5242880" data-max-files="6"> <input type="file" class="dropzone-input"> … </div>
//   <form data-upload-form> … </form>   el formulario que lo contiene sube con fetch/XHR y recarga al terminar.

const formatSize = (bytes) => (bytes >= 1024 * 1024 ? `${(bytes / 1024 / 1024).toFixed(1).replace('.', ',')} MB` : `${Math.max(1, Math.round(bytes / 1024))} KB`);

const ICON_X = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" aria-hidden="true"><path d="M6 6l12 12M18 6 6 18"/></svg>';
const ICON_OK = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="m5 12.5 4.5 4.5L19 7.5"/></svg>';
const ICON_ERR = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round" aria-hidden="true"><path d="M12 7v6"/><path d="M12 17h.01"/></svg>';

class Dropzone {
  constructor(root) {
    this.root = root;
    this.input = root.querySelector('.dropzone-input');
    this.area = root.querySelector('.dropzone-area');
    this.queue = root.querySelector('.dropzone-queue');
    this.error = root.querySelector('.dropzone-error');
    this.preview = root.querySelector('.dropzone-preview');
    this.form = root.closest('form');
    this.submit = this.form?.querySelector('[type="submit"]');
    this.maxBytes = Number(root.dataset.maxBytes) || Infinity;
    this.maxFiles = this.input.multiple ? Number(root.dataset.maxFiles) || Infinity : 1;
    this.accept = (this.input.accept || '').split(',').map((t) => t.trim()).filter(Boolean);
    this.files = [];
    this.originalPreview = this.preview?.getAttribute('src') ?? null;

    this.input.addEventListener('change', () => this.take([...this.input.files]));
    ['dragenter', 'dragover'].forEach((type) => this.area.addEventListener(type, (event) => {
      event.preventDefault();
      this.root.classList.add('is-dragging');
    }));
    ['dragleave', 'dragend', 'drop'].forEach((type) => this.area.addEventListener(type, (event) => {
      event.preventDefault();
      if (type !== 'dragleave' || !this.area.contains(event.relatedTarget)) {
        this.root.classList.remove('is-dragging');
      }
    }));
    this.area.addEventListener('drop', (event) => this.take([...(event.dataTransfer?.files ?? [])], true));
    this.form?.addEventListener('submit', (event) => this.upload(event));
    this.sync();
  }

  take(incoming, append = false) {
    const errors = [];
    const valid = incoming.filter((file) => {
      if (this.accept.length > 0 && !this.accept.includes(file.type)) {
        errors.push(`«${file.name}» no es JPEG, PNG ni WebP.`);
        return false;
      }
      if (file.size > this.maxBytes) {
        errors.push(`«${file.name}» pesa ${formatSize(file.size)}; el máximo es ${formatSize(this.maxBytes)}.`);
        return false;
      }
      return true;
    });
    let files = this.input.multiple && append ? [...this.files, ...valid] : valid;
    if (files.length > this.maxFiles) {
      errors.push(this.maxFiles === 1 ? 'Elige una sola imagen.' : `Tu plan permite ${this.maxFiles} foto(s) más; se tomaron las primeras.`);
      files = files.slice(0, this.maxFiles);
    }
    this.files = files;
    this.showError(errors.join(' '));
    this.sync();
  }

  remove(file) {
    this.files = this.files.filter((f) => f !== file);
    this.sync();
  }

  /** Refleja this.files en el <input>, la vista previa, la lista y el botón de envío. */
  sync() {
    const transfer = new DataTransfer();
    this.files.forEach((file) => transfer.items.add(file));
    this.input.files = transfer.files;
    this.root.classList.toggle('has-files', this.files.length > 0);
    if (this.submit) {
      this.submit.disabled = this.files.length === 0;
      const count = this.files.length;
      const label = this.submit.dataset.labelMany && count > 1 ? this.submit.dataset.labelMany.replace('{n}', count) : this.submit.dataset.label;
      if (label) {
        this.submit.querySelector('span')?.replaceChildren(label);
      }
    }

    if (this.preview) {
      const file = this.files[0];
      if (this.objectUrl) {
        URL.revokeObjectURL(this.objectUrl);
      }
      this.objectUrl = file ? URL.createObjectURL(file) : null;
      const src = this.objectUrl ?? this.originalPreview;
      this.preview.hidden = !src;
      if (src) {
        this.preview.src = src;
      }
      this.root.classList.toggle('has-preview', Boolean(src));
    }

    if (this.queue) {
      this.queue.hidden = this.files.length === 0 || !this.input.multiple;
      this.queue.replaceChildren(...this.files.map((file) => this.queueItem(file)));
    }
  }

  queueItem(file) {
    const item = document.createElement('li');
    item.className = 'dropzone-item';
    const thumb = document.createElement('img');
    thumb.alt = '';
    thumb.src = URL.createObjectURL(file);
    thumb.addEventListener('load', () => URL.revokeObjectURL(thumb.src), { once: true });
    const info = document.createElement('div');
    info.className = 'dropzone-item-info';
    const name = document.createElement('p');
    name.className = 'dropzone-item-name';
    name.textContent = file.name;
    const meta = document.createElement('p');
    meta.className = 'dropzone-item-meta';
    meta.textContent = formatSize(file.size);
    const bar = document.createElement('div');
    bar.className = 'dropzone-progress';
    bar.innerHTML = '<span></span>';
    info.append(name, meta, bar);
    const status = document.createElement('button');
    status.type = 'button';
    status.className = 'dropzone-item-action';
    status.setAttribute('aria-label', `Quitar ${file.name}`);
    status.innerHTML = ICON_X;
    status.addEventListener('click', () => this.remove(file));
    item.append(thumb, info, status);
    item.file = file;
    file.item = item;
    return item;
  }

  showError(message) {
    if (this.error) {
      this.error.textContent = message;
      this.error.hidden = !message;
    }
  }

  async upload(event) {
    if (this.files.length === 0 || this.busy) {
      event.preventDefault();
      return;
    }
    event.preventDefault();
    this.busy = true;
    this.root.classList.add('is-uploading');
    this.submit?.setAttribute('aria-busy', 'true');
    if (this.submit) {
      this.submit.disabled = true;
    }
    this.root.querySelectorAll('.dropzone-item-action').forEach((button) => { button.disabled = true; });

    let ok = 0;
    const errors = [];
    for (const file of this.files) {
      const item = file.item;
      item?.classList.add('is-active');
      try {
        await this.send(file, (fraction) => item?.style.setProperty('--progress', `${Math.round(fraction * 100)}%`));
        ok += 1;
        this.mark(item, true, 'Subida');
      } catch (error) {
        errors.push(`${file.name}: ${error.message}`);
        this.mark(item, false, error.message);
      }
    }

    this.busy = false;
    this.root.classList.remove('is-uploading');
    this.submit?.removeAttribute('aria-busy');
    if (errors.length === 0) {
      this.root.classList.add('is-done');
      window.location.reload();
      return;
    }
    this.showError(ok > 0
      ? `Se subieron ${ok} de ${this.files.length}. Revisa las que fallaron y recarga la página para ver la galería.`
      : errors.length === 1 && !this.input.multiple ? errors[0].replace(/^.*?: /, '') : 'No se pudo subir ninguna imagen. Revisa los errores.');
    if (ok > 0) {
      const reload = document.createElement('button');
      reload.type = 'button';
      reload.className = 'btn-secondary btn-sm mt-2';
      reload.textContent = 'Ver la galería actualizada';
      reload.addEventListener('click', () => window.location.reload());
      this.error.append(document.createElement('br'), reload);
    } else if (this.submit) {
      this.submit.disabled = false;
    }
  }

  mark(item, success, text) {
    if (!item) {
      return;
    }
    item.classList.remove('is-active');
    item.classList.add(success ? 'is-ok' : 'is-error');
    item.style.setProperty('--progress', '100%');
    item.querySelector('.dropzone-item-meta').textContent = text;
    const action = item.querySelector('.dropzone-item-action');
    action.outerHTML = `<span class="dropzone-item-status" aria-hidden="true">${success ? ICON_OK : ICON_ERR}</span>`;
  }

  /** Sube un archivo con los demás campos del formulario; resuelve con la respuesta JSON del servidor. */
  send(file, onProgress) {
    return new Promise((resolve, reject) => {
      const data = new FormData(this.form);
      data.delete(this.input.name);
      data.append(this.input.name, file, file.name);
      const request = new XMLHttpRequest();
      request.open('POST', this.form.action);
      request.setRequestHeader('Accept', 'application/json');
      request.upload.addEventListener('progress', (e) => e.lengthComputable && onProgress(e.loaded / e.total));
      request.addEventListener('load', () => {
        let body = null;
        try {
          body = JSON.parse(request.responseText);
        } catch {
          body = null;
        }
        if (request.status >= 200 && request.status < 300 && body?.ok !== false) {
          resolve(body);
        } else if (request.status === 429) {
          reject(new Error('Demasiadas subidas seguidas. Espera un minuto.'));
        } else if (request.status === 413) {
          reject(new Error('La imagen es demasiado grande.'));
        } else {
          reject(new Error(body?.message ?? 'No se pudo subir.'));
        }
      });
      request.addEventListener('error', () => reject(new Error('Sin conexión. Inténtalo de nuevo.')));
      request.send(data);
    });
  }
}

document.querySelectorAll('[data-dropzone]').forEach((root) => new Dropzone(root));
