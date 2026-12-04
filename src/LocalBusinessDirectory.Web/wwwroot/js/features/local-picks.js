// Recomendaciones locales en la portada (Home/_LocalPicks, Styles/features/local-picks.css).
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
