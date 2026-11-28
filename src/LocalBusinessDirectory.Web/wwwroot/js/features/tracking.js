// Registro de interacciones (llamar, WhatsApp, web, correo, cómo llegar) sin bloquear la navegación.
document.addEventListener('click', (event) => {
  const link = event.target.closest('[data-track][data-business]');
  if (!link || !navigator.sendBeacon) {
    return;
  }
  const body = new FormData();
  body.append('businessId', link.dataset.business);
  body.append('type', link.dataset.track);
  navigator.sendBeacon('/a/evento', body);
});
