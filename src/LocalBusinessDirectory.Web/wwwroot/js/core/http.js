// Acceso HTTP compartido. Todo fetch que modifique datos debe pasar por appFetch (envía el token CSRF).

/** Token antifalsificación incluido en cualquier formulario de la página. */
export function csrfToken() {
  return document.querySelector('input[name="__RequestVerificationToken"]')?.value ?? '';
}

/** fetch() con el token CSRF y la marca de petición parcial. */
export async function appFetch(url, options = {}) {
  const headers = new Headers(options.headers ?? {});
  headers.set('X-Requested-With', 'fetch');
  if ((options.method ?? 'GET').toUpperCase() !== 'GET') {
    headers.set('RequestVerificationToken', csrfToken());
  }
  return fetch(url, { credentials: 'same-origin', ...options, headers });
}

/** Retrasa la ejecución de fn hasta que pasen `wait` ms sin nuevas llamadas. */
export function debounce(fn, wait = 200) {
  let timer;
  return (...args) => {
    clearTimeout(timer);
    timer = setTimeout(() => fn(...args), wait);
  };
}
