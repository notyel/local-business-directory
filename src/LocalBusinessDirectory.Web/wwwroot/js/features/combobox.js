// Combo-box con búsqueda: mejora progresiva de <select data-combobox> (simple o múltiple).
// El <select> nativo sigue en el formulario (envío, validación del servidor, scripts que lo leen o lo rellenan) y se
// oculta; el componente refleja sus opciones y su valor, y cada elección dispara «change» sobre el <select>.
//
//   <select data-combobox data-search-placeholder="Buscar categoría…">            simple
//   <select multiple data-combobox data-max-selected="3" data-add-label="Agregar">  múltiple (chips)
//
// Teclado: ↑/↓ recorren, Enter elige, Esc cierra, Inicio/Fin van a los extremos; escribir filtra (sin tildes).
// Sin JavaScript queda el <select> nativo.

let counter = 0;

const normalize = (text) => text.normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase().trim();

const icon = (path) => `<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${path}</svg>`;
const ICONS = {
  chevron: icon('<path d="m6 9 6 6 6-6"/>'),
  search: icon('<circle cx="11" cy="11" r="7"/><path d="m20 20-3.5-3.5"/>'),
  check: icon('<path d="m5 12.5 4.5 4.5L19 7.5"/>'),
  x: icon('<path d="M6 6l12 12M18 6 6 18"/>'),
  plus: icon('<path d="M12 5v14M5 12h14"/>')
};

function el(tag, attrs = {}, html) {
  const node = document.createElement(tag);
  Object.entries(attrs).forEach(([key, value]) => {
    if (value !== null && value !== undefined && value !== false) {
      node.setAttribute(key, value === true ? '' : value);
    }
  });
  if (html !== undefined) {
    node.innerHTML = html;
  }
  return node;
}

class Combobox {
  constructor(select) {
    this.select = select;
    this.multiple = select.multiple;
    this.max = Number(select.dataset.maxSelected) || Infinity;
    this.id = `combo-${++counter}`;
    this.active = -1;
    this.build();
    this.render();

    // El <select> puede cambiar desde fuera: otro script lo rellena (departamento → municipio) o fija su valor.
    new MutationObserver(() => this.render()).observe(select, { childList: true, subtree: true, attributes: true, attributeFilter: ['disabled'] });
    select.addEventListener('change', () => this.renderValue());
    select.addEventListener('municipalities-loaded', () => this.render());
    select.form?.addEventListener('reset', () => setTimeout(() => this.render()));

    // data-exclude-from="#otro-select": la opción elegida allí no se puede elegir aquí (p. ej. la categoría principal
    // no puede ser también secundaria; el servidor la descartaría).
    const other = select.dataset.excludeFrom ? document.querySelector(select.dataset.excludeFrom) : null;
    if (other) {
      const exclude = () => {
        [...select.options].forEach((option) => {
          const blocked = option.value !== '' && option.value === other.value;
          option.disabled = blocked;
          if (blocked && option.selected) {
            option.selected = false;
          }
        });
        this.render();
      };
      other.addEventListener('change', exclude);
      exclude();
    }
  }

  build() {
    const { select } = this;
    const label = select.id ? document.querySelector(`label[for="${CSS.escape(select.id)}"]`) : null;
    this.root = el('div', { class: `combo${this.multiple ? ' combo-multiple' : ''}` });
    select.classList.add('combo-native');
    select.tabIndex = -1;
    select.setAttribute('aria-hidden', 'true');
    select.after(this.root);

    const triggerId = `${this.id}-trigger`;
    if (this.multiple) {
      this.chips = el('ul', { class: 'combo-chips', 'aria-label': `Seleccionadas${label ? `: ${label.textContent.trim()}` : ''}` });
      this.trigger = el('button', { type: 'button', id: triggerId, class: 'combo-add', 'aria-haspopup': 'listbox', 'aria-expanded': 'false', 'aria-controls': `${this.id}-panel` });
      const box = el('div', { class: 'combo-field' });
      box.append(this.chips, this.trigger);
      box.addEventListener('click', (event) => {
        if (event.target === box) {
          this.open();
        }
      });
      this.root.append(box);
    } else {
      this.trigger = el('button', { type: 'button', id: triggerId, class: 'combo-trigger', 'aria-haspopup': 'listbox', 'aria-expanded': 'false', 'aria-controls': `${this.id}-panel` });
      this.root.append(this.trigger);
    }
    if (label) {
      label.htmlFor = triggerId;
      label.id ||= `${this.id}-label`;
      this.trigger.setAttribute('aria-describedby', [select.getAttribute('aria-describedby'), label.id].filter(Boolean).join(' '));
    }

    this.panel = el('div', { class: 'combo-panel', id: `${this.id}-panel`, hidden: true });
    const search = el('div', { class: 'combo-search' }, ICONS.search);
    this.input = el('input', {
      type: 'text', class: 'combo-input', role: 'combobox', autocomplete: 'off', spellcheck: 'false',
      'aria-autocomplete': 'list', 'aria-expanded': 'true', 'aria-controls': `${this.id}-list`,
      'aria-label': select.dataset.searchLabel ?? `Buscar${label ? ` ${label.textContent.trim().toLowerCase()}` : ''}`,
      placeholder: select.dataset.searchPlaceholder ?? 'Buscar…'
    });
    search.append(this.input);
    this.list = el('ul', { class: 'combo-list', id: `${this.id}-list`, role: 'listbox', 'aria-multiselectable': this.multiple ? 'true' : null, 'aria-label': label?.textContent.trim() ?? 'Opciones' });
    this.empty = el('p', { class: 'combo-empty', hidden: true }, 'Sin resultados. Prueba con otra palabra.');
    this.panel.append(search, this.list, this.empty);
    if (this.multiple) {
      this.footer = el('div', { class: 'combo-footer' });
      this.counter = el('span', { 'aria-live': 'polite' });
      const done = el('button', { type: 'button', class: 'btn-dark btn-sm' }, 'Listo');
      done.addEventListener('click', () => this.close(true));
      this.footer.append(this.counter, done);
      this.panel.append(this.footer);
    }
    this.root.append(this.panel);

    this.trigger.addEventListener('click', () => (this.isOpen ? this.close(true) : this.open()));
    this.trigger.addEventListener('keydown', (event) => {
      if (['ArrowDown', 'ArrowUp'].includes(event.key)) {
        event.preventDefault();
        this.open();
      }
    });
    this.input.addEventListener('input', () => this.filter());
    this.input.addEventListener('keydown', (event) => this.onKey(event));
    this.list.addEventListener('mousedown', (event) => event.preventDefault()); // conserva el foco en la búsqueda
    this.list.addEventListener('click', (event) => {
      const option = event.target.closest('[role="option"]');
      if (option) {
        this.choose(option);
      }
    });
    document.addEventListener('pointerdown', (event) => {
      if (this.isOpen && !this.root.contains(event.target)) {
        this.close(false);
      }
    });
    this.root.addEventListener('focusout', (event) => {
      if (this.isOpen && event.relatedTarget && !this.root.contains(event.relatedTarget)) {
        this.close(false);
      }
    });
  }

  get isOpen() {
    return !this.panel.hidden;
  }

  /** Reconstruye la lista desde el <select> (opciones, grupos, deshabilitado) y el valor visible. */
  render() {
    this.list.replaceChildren();
    this.items = [];
    const addOption = (option, group) => {
      if (!option.value && !this.multiple) {
        this.placeholder = option.textContent.trim();
        return;
      }
      const item = el('li', { role: 'option', id: `${this.id}-o${this.items.length}`, class: 'combo-option', 'data-value': option.value, 'aria-selected': 'false' },
        `<span class="combo-option-text"></span><span class="combo-check">${ICONS.check}</span>`);
      item.querySelector('.combo-option-text').textContent = option.textContent.trim();
      item.dataset.text = normalize(option.textContent);
      item.dataset.search = normalize(`${option.textContent} ${group ?? ''}`);
      item.option = option;
      item.group = group;
      this.list.append(item);
      this.items.push(item);
    };
    [...this.select.children].forEach((child) => {
      if (child instanceof HTMLOptGroupElement) {
        const header = el('li', { role: 'presentation', class: 'combo-group' });
        header.textContent = child.label;
        header.dataset.group = child.label;
        this.list.append(header);
        [...child.children].forEach((option) => addOption(option, child.label));
      } else if (child instanceof HTMLOptionElement) {
        addOption(child, null);
      }
    });
    const disabled = this.select.disabled;
    this.trigger.disabled = disabled;
    this.root.classList.toggle('is-disabled', disabled);
    if (disabled && this.isOpen) {
      this.close(false);
    }
    this.renderValue();
    if (this.isOpen) {
      this.filter();
    }
  }

  renderValue() {
    const selected = [...this.select.selectedOptions].filter((o) => o.value);
    this.items?.forEach((item) => {
      const on = item.option.selected && item.option.value !== '';
      item.setAttribute('aria-selected', String(on));
      const blocked = this.multiple && !on && selected.length >= this.max;
      item.toggleAttribute('aria-disabled', blocked || item.option.disabled);
    });

    if (this.multiple) {
      this.chips.replaceChildren(...selected.map((option) => {
        const chip = el('li', { class: 'combo-chip' });
        const text = el('span');
        text.textContent = option.textContent.trim();
        const remove = el('button', { type: 'button', class: 'combo-chip-remove', 'aria-label': `Quitar ${option.textContent.trim()}` }, ICONS.x);
        remove.addEventListener('click', () => {
          option.selected = false;
          this.changed();
          this.trigger.focus();
        });
        chip.append(text, remove);
        return chip;
      }));
      const full = selected.length >= this.max;
      const addLabel = this.select.dataset.addLabel ?? 'Agregar';
      this.trigger.innerHTML = `${ICONS.plus}<span>${selected.length === 0 ? (this.select.dataset.emptyText ?? addLabel) : full ? 'Cambiar' : addLabel}</span>`;
      if (this.counter) {
        this.counter.textContent = Number.isFinite(this.max)
          ? `${selected.length} de ${this.max} seleccionadas${full ? ' · máximo alcanzado' : ''}`
          : `${selected.length} seleccionadas`;
      }
    } else {
      const option = selected[0];
      const text = option?.textContent.trim();
      this.trigger.innerHTML = `<span class="combo-value${text ? '' : ' is-placeholder'}"></span><span class="combo-chevron">${ICONS.chevron}</span>`;
      this.trigger.querySelector('.combo-value').textContent = text ?? this.placeholder ?? 'Selecciona…';
    }
  }

  open() {
    if (this.select.disabled || this.isOpen) {
      return;
    }
    this.panel.hidden = false;
    this.root.classList.add('is-open');
    this.trigger.setAttribute('aria-expanded', 'true');
    this.input.value = '';
    this.filter();
    const current = this.items.findIndex((item) => item.getAttribute('aria-selected') === 'true');
    this.setActive(current >= 0 ? current : this.visible()[0] ? this.items.indexOf(this.visible()[0]) : -1);
    this.input.focus();
  }

  close(returnFocus) {
    if (!this.isOpen) {
      return;
    }
    this.panel.hidden = true;
    this.root.classList.remove('is-open');
    this.trigger.setAttribute('aria-expanded', 'false');
    this.input.removeAttribute('aria-activedescendant');
    if (returnFocus) {
      this.trigger.focus();
    }
  }

  visible() {
    return this.items.filter((item) => !item.hidden);
  }

  filter() {
    const term = normalize(this.input.value);
    const words = term.split(/\s+/).filter(Boolean);
    // Primero por el nombre de la opción; el nombre del grupo solo cuenta si ninguna opción coincide por sí misma
    // («comida» muestra «Comida china», no todo el grupo «Restaurantes y comida»; «salud» sí muestra todo el grupo).
    const matches = (key) => (item) => words.every((word) => item.dataset[key].includes(word));
    const key = words.length > 0 && this.items.some(matches('text')) ? 'text' : 'search';
    this.items.forEach((item) => {
      item.hidden = words.length > 0 && !matches(key)(item);
    });
    this.list.querySelectorAll('.combo-group').forEach((header) => {
      header.hidden = !this.items.some((item) => item.group === header.dataset.group && !item.hidden);
    });
    const visible = this.visible();
    this.empty.hidden = visible.length > 0;
    if (!visible.includes(this.items[this.active])) {
      this.setActive(visible[0] ? this.items.indexOf(visible[0]) : -1);
    }
  }

  setActive(index) {
    this.items.forEach((item) => item.classList.remove('is-active'));
    this.active = index;
    const item = this.items[index];
    if (!item) {
      this.input.removeAttribute('aria-activedescendant');
      return;
    }
    item.classList.add('is-active');
    this.input.setAttribute('aria-activedescendant', item.id);
    item.scrollIntoView({ block: 'nearest' });
  }

  move(step) {
    const visible = this.visible();
    if (visible.length === 0) {
      return;
    }
    const position = visible.indexOf(this.items[this.active]);
    const next = step === Infinity ? visible.length - 1 : step === -Infinity ? 0 : Math.min(visible.length - 1, Math.max(0, position + step));
    this.setActive(this.items.indexOf(visible[next]));
  }

  onKey(event) {
    switch (event.key) {
      case 'ArrowDown': event.preventDefault(); this.move(1); break;
      case 'ArrowUp': event.preventDefault(); this.move(-1); break;
      case 'Home': if (!this.input.value) { event.preventDefault(); this.move(-Infinity); } break;
      case 'End': if (!this.input.value) { event.preventDefault(); this.move(Infinity); } break;
      case 'Enter':
        event.preventDefault();
        if (this.items[this.active] && !this.items[this.active].hidden) {
          this.choose(this.items[this.active]);
        }
        break;
      case 'Escape': event.preventDefault(); event.stopPropagation(); this.close(true); break;
      case 'Tab': this.close(false); break;
      default: break;
    }
  }

  choose(item) {
    if (item.hasAttribute('aria-disabled')) {
      return;
    }
    if (this.multiple) {
      item.option.selected = !item.option.selected;
      this.changed();
      this.setActive(this.items.indexOf(item));
    } else {
      this.select.value = item.option.value;
      this.changed();
      this.close(true);
    }
  }

  changed() {
    this.renderValue();
    this.select.dispatchEvent(new Event('input', { bubbles: true }));
    this.select.dispatchEvent(new Event('change', { bubbles: true }));
  }
}

document.querySelectorAll('select[data-combobox]').forEach((select) => new Combobox(select));
