// Plantillas de galería de la ficha: carrusel Cinemática (flechas, barra de avance) y miniaturas de Portada.
// Sin JavaScript el carrusel se desliza con el dedo o la rueda y las miniaturas abren la imagen.
document.querySelectorAll('[data-gallery-carousel]').forEach((carousel) => {
  const track = carousel.querySelector('[data-gallery-track]');
  const slides = [...carousel.querySelectorAll('[data-gallery-slide]')];
  const segs = [...carousel.querySelectorAll('[data-gallery-seg]')];
  const count = carousel.querySelector('[data-gallery-count]');
  const current = () => {
    const left = track.scrollLeft;
    let best = 0;
    slides.forEach((s, i) => {
      if (Math.abs(s.offsetLeft - track.offsetLeft - left) < Math.abs(slides[best].offsetLeft - track.offsetLeft - left)) best = i;
    });
    return best;
  };
  const paint = () => {
    const i = current();
    segs.forEach((s, k) => {
      s.classList.toggle('is-on', k === i);
      s.classList.toggle('is-past', k < i);
    });
    if (count) count.textContent = `${i + 1} de ${slides.length}`;
  };
  const go = (i) => {
    const target = (i + slides.length) % slides.length;
    track.scrollTo({ left: slides[target].offsetLeft - track.offsetLeft, behavior: 'smooth' });
  };
  carousel.querySelector('[data-gallery-prev]')?.addEventListener('click', () => go(current() - 1));
  carousel.querySelector('[data-gallery-next]')?.addEventListener('click', () => go(current() + 1));
  let frame = 0;
  track.addEventListener('scroll', () => {
    cancelAnimationFrame(frame);
    frame = requestAnimationFrame(paint);
  }, { passive: true });
  carousel.addEventListener('keydown', (event) => {
    if (event.key === 'ArrowLeft') go(current() - 1);
    if (event.key === 'ArrowRight') go(current() + 1);
  });
});

document.querySelectorAll('[data-gallery-spotlight]').forEach((spotlight) => {
  const stage = spotlight.querySelector('[data-gallery-stage]');
  const image = spotlight.querySelector('[data-gallery-stage-image]');
  const caption = spotlight.querySelector('[data-gallery-stage-caption]');
  const credit = spotlight.querySelector('[data-gallery-stage-credit]');
  const counter = spotlight.querySelector('[data-gallery-counter]');
  const thumbs = [...spotlight.querySelectorAll('[data-gallery-thumb]')];
  const fallback = caption?.textContent ?? '';
  const show = (thumb) => {
    stage.href = thumb.href;
    stage.dataset.caption = thumb.dataset.viewerCaption ?? thumb.dataset.caption ?? '';
    if (credit) credit.textContent = thumb.dataset.credit ? `Foto: ${thumb.dataset.credit}` : '';
    image.src = thumb.href;
    image.alt = thumb.dataset.caption || image.alt;
    if (caption) caption.textContent = thumb.dataset.caption || fallback;
    if (counter) counter.textContent = thumb.dataset.counter ?? '';
    thumbs.forEach((t) => t.removeAttribute('aria-current'));
    thumb.setAttribute('aria-current', 'true');
  };
  const step = (direction) => {
    const i = thumbs.findIndex((t) => t.getAttribute('aria-current') === 'true');
    show(thumbs[(i + direction + thumbs.length) % thumbs.length]);
  };
  thumbs.forEach((thumb) => thumb.addEventListener('click', (event) => {
    event.preventDefault();
    show(thumb);
  }));
  spotlight.querySelector('[data-gallery-prev]')?.addEventListener('click', () => step(-1));
  spotlight.querySelector('[data-gallery-next]')?.addEventListener('click', () => step(1));
});
