const number = new Intl.NumberFormat('fa-IR');

for (const stage of document.querySelectorAll('[data-product-photos]')) {
    const frame = stage.querySelector('.product-photos__frame');
    const image = frame.querySelector('img');
    if (!image) continue;
    const fallback = frame.querySelector('[data-photo-fallback]');
    function showFallback() {
        image.hidden = true;
        fallback.hidden = false;
        if (frame.hasAttribute('data-full-image')) frame.removeAttribute('href');
    }
    image.addEventListener('error', showFallback);
    if (image.complete && !image.naturalWidth) showFallback();

    const controls = stage.querySelector('.product-photos__controls');
    if (!controls) continue;
    const dots = [...controls.querySelectorAll('[data-photo-url]')];
    const counter = controls.querySelector('.product-photos__counter bdi');
    let index = 0;
    counter.textContent = number.format(1) + ' / ' + number.format(dots.length);

    function select(next) {
        dots[index].setAttribute('aria-pressed', 'false');
        index = (next + dots.length) % dots.length;
        const dot = dots[index];
        image.hidden = false;
        fallback.hidden = true;
        image.src = dot.dataset.photoUrl;
        if (frame.hasAttribute('data-full-image')) frame.href = image.src;
        dot.setAttribute('aria-pressed', 'true');
        counter.textContent = number.format(index + 1) + ' / ' + number.format(dots.length);
        stage.querySelector('[data-photo-status]').textContent = dot.getAttribute('aria-label');
    }

    image.addEventListener('load', () => {
        if (!matchMedia('(prefers-reduced-motion: reduce)').matches)
            image.animate?.([{opacity: .45}, {opacity: 1}], {duration: 180, easing: 'ease-out'});
    });
    let touchStart;
    let swiped = false;
    frame.addEventListener('pointerdown', event => {
        swiped = false;
        touchStart = event.isPrimary && event.pointerType === 'touch' ? [event.clientX, event.clientY] : null;
    });
    frame.addEventListener('pointercancel', () => { touchStart = null; });
    frame.addEventListener('pointerup', event => {
        if (!touchStart) return;
        const dx = event.clientX - touchStart[0];
        const dy = event.clientY - touchStart[1];
        touchStart = null;
        if (Math.abs(dx) < 36 || Math.abs(dx) < Math.abs(dy) * 1.5) return;
        swiped = true;
        select(index + (dx > 0 ? 1 : -1));
    });
    frame.addEventListener('click', event => {
        if (swiped) event.preventDefault();
        swiped = false;
    });
    controls.hidden = false;
    controls.addEventListener('click', event => {
        const button = event.target.closest('button');
        if (!button) return;
        select(button.hasAttribute('data-photo-step') ? index + Number(button.dataset.photoStep) : dots.indexOf(button));
    });
    controls.addEventListener('keydown', event => {
        if (event.key !== 'ArrowLeft' && event.key !== 'ArrowRight') return;
        event.preventDefault();
        select(index + (event.key === 'ArrowLeft' ? 1 : -1));
        if (dots[index].getClientRects().length) dots[index].focus();
    });
}

const savedKey = 'miloshop-saved-products-v1';
function readSaved() {
    try {
        const entries = JSON.parse(localStorage.getItem(savedKey) || '[]');
        return new Map(entries.filter(entry => Array.isArray(entry) && /^[1-9]\d*$/.test(entry[0]) && typeof entry[1] === 'string'));
    } catch { return new Map(); }
}
let saved = readSaved();
const lists = document.querySelectorAll('[data-saved-products]');
const hearts = document.querySelectorAll('[data-save-id]');

function renderSaved() {
    for (const heart of hearts) {
        heart.hidden = false;
        heart.setAttribute('aria-pressed', String(saved.has(heart.dataset.saveId)));
    }
    for (const list of lists) {
        list.hidden = false;
        list.querySelector('[data-saved-count]').textContent = number.format(saved.size);
        const body = list.querySelector('.saved-products__list');
        body.replaceChildren();
        if (!saved.size) {
            const empty = document.createElement('p');
            empty.textContent = 'هنوز محصولی در این مرورگر ذخیره نکرده‌اید.';
            body.append(empty);
        }
        for (const [id, title] of saved) {
            const row = document.createElement('div');
            const link = document.createElement('a');
            link.textContent = title;
            link.href = list.dataset.productRoute.replace(/0$/, id);
            const remove = document.createElement('button');
            remove.type = 'button';
            remove.textContent = 'حذف';
            remove.setAttribute('aria-label', 'حذف ' + title + ' از ذخیره‌ها');
            remove.addEventListener('click', () => {
                toggleSaved(id, title);
                list.querySelector('summary').focus();
            });
            row.append(link, remove);
            body.append(row);
        }
    }
}

function toggleSaved(id, title) {
    // Read again so saving in a second tab retains the first tab's selections.
    if (storageAvailable) saved = readSaved();
    if (saved.has(id)) saved.delete(id);
    else saved.set(id, title);
    try { localStorage.setItem(savedKey, JSON.stringify([...saved])); }
    catch { storageAvailable = false; }
    renderSaved();
}
let storageAvailable = true;
for (const heart of hearts) {
    heart.addEventListener('click', () => toggleSaved(heart.dataset.saveId, heart.dataset.title));
}
window.addEventListener('storage', event => {
    if (event.key === savedKey || event.key === null) {
        saved = readSaved();
        renderSaved();
    }
});
renderSaved();

for (const form of document.querySelectorAll('.catalog-purchase')) {
    const buy = form.querySelector('button[type=submit]');
    const label = buy.querySelector('span');
    const icon = buy.querySelector('use');
    const initialLabel = label.textContent;
    const feedback = form.querySelector('.purchase-feedback');
    const message = feedback.querySelector('span');
    const cart = feedback.querySelector('a');
    form.addEventListener('submit', async event => {
        event.preventDefault();
        if (buy.disabled) return;
        const data = new FormData(form);
        data.set('inline', 'true');
        buy.disabled = true;
        label.textContent = 'در حال افزودن…';
        buy.removeAttribute('data-added');
        icon.setAttribute('href', '#milo-cart');
        message.textContent = '';
        cart.hidden = true;
        try {
            const result = await fetch(form.action, { method: 'POST', body: data, headers: { Accept: 'application/json' } });
            if (result.status === 401 || (result.redirected && new URL(result.url).pathname === new URL(form.dataset.login, location.href).pathname)) {
                location.assign(form.dataset.login);
                return;
            }
            if (!result.headers.get('Content-Type')?.includes('application/json')) throw new Error();
            const payload = await result.json();
            message.textContent = payload.message;
            if (result.ok) {
                buy.setAttribute('data-added', '');
                icon.setAttribute('href', '#milo-check');
                cart.hidden = false;
            }
        } catch {
            message.textContent = 'وضعیت افزودن مشخص نیست. سبد خرید را بررسی کنید.';
            cart.hidden = false;
        } finally {
            label.textContent = buy.hasAttribute('data-added') ? 'افزودن دوباره' : initialLabel;
            buy.disabled = false;
        }
    });
}
