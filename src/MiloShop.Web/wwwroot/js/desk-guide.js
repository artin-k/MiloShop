const cards = document.querySelector('.desk-guide__cards');

if (cards && 'IntersectionObserver' in window && !matchMedia('(prefers-reduced-motion: reduce)').matches) {
    const observer = new IntersectionObserver(([entry]) => {
        if (!entry.isIntersecting) return;
        cards.classList.add('is-in-view');
        observer.disconnect();
    }, { threshold: 0.12 });

    observer.observe(cards);
}
