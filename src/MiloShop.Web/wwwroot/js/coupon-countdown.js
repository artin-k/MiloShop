const labels = ['ساعت', 'دقیقه', 'ثانیه'];
const numberFormatter = new Intl.NumberFormat('fa-IR', { useGrouping: false });

function mountCountdown(offer) {
    const copy = offer.querySelector('[data-code]');
    copy.hidden = false;
    const deadline = Date.parse(offer.dataset.deadline);
    if (!Number.isFinite(deadline)) return;

    const clock = offer.querySelector('.coupon-countdown');
    const groups = [...clock.querySelectorAll('.coupon-countdown__digits')];
    const accessibleTime = clock.querySelector('time');
    const canvas = clock.querySelector('canvas');
    const reduceMotion = matchMedia('(prefers-reduced-motion: reduce)');
    const hoursWidth = Math.max(2, String(Math.floor((deadline - Date.now()) / 3600000)).length);
    const glyphs = new Map();
    const particles = [];
    let visible = false;
    let timer;
    let frame;
    let stopped = false;

    const observer = new IntersectionObserver(([entry]) => { visible = entry.isIntersecting; });
    observer.observe(offer);

    function digitPoints(digit, font, width, height) {
        const key = [digit, font, width, height].join('|');
        if (glyphs.has(key)) return glyphs.get(key);

        const sample = document.createElement('canvas');
        sample.width = width;
        sample.height = height;
        const context = sample.getContext('2d', { willReadFrequently: true });
        if (!context) return [];

        context.font = font;
        context.textBaseline = 'middle';
        context.textAlign = 'center';
        context.fillText(digit, width / 2, height / 2);
        const pixels = context.getImageData(0, 0, width, height).data;
        const points = [];
        for (let y = 0; y < height; y += 2) {
            for (let x = 0; x < width; x += 2) {
                if (pixels[(y * width + x) * 4 + 3] > 128) points.push({ x, y });
            }
        }
        glyphs.set(key, points);
        return points;
    }

    function animate(changes) {
        if (changes.length === 0 || !visible || document.hidden || reduceMotion.matches) return;
        const context = canvas.getContext('2d');
        if (!context) return;
        const bounds = canvas.getBoundingClientRect();
        const scale = Math.min(devicePixelRatio || 1, 2);
        canvas.width = Math.ceil(bounds.width * scale);
        canvas.height = Math.ceil(bounds.height * scale);
        context.scale(scale, scale);

        for (const { digit, previous } of changes) {
            const rect = digit.getBoundingClientRect();
            const style = getComputedStyle(digit);
            const font = `${style.fontWeight} ${style.fontSize} ${style.fontFamily}`;
            const width = Math.ceil(rect.width);
            const height = Math.ceil(rect.height);
            particles.push({
                digit, outgoing: digitPoints(previous, font, width, height),
                incoming: digitPoints(digit.textContent, font, width, height),
                ink: style.color, x: rect.left - bounds.left, y: rect.top - bounds.top
            });
        }

        const start = performance.now();
        function draw(now) {
            const progress = Math.min(1, (now - start) / 650);
            context.clearRect(0, 0, bounds.width, bounds.height);
            for (const { digit, outgoing, incoming, ink, x, y } of particles) {
                digit.style.opacity = reduceMotion.matches ? '' : String(Math.min(1, progress * 1.65));
                if (reduceMotion.matches) continue;
                context.fillStyle = ink;
                context.globalAlpha = (1 - progress) ** 2 * .7;
                for (const point of outgoing) {
                    const drift = Math.sin(point.x * .8 + point.y * .45);
                    context.fillRect(x + point.x + drift * 12 * progress,
                        y + point.y - (22 + drift * 12) * progress, 1.5, 1.5);
                }
                const distance = (1 - progress) ** 2;
                context.globalAlpha = .7 * Math.sin(progress * Math.PI);
                for (const point of incoming) {
                    const drift = Math.sin(point.x + point.y * .7);
                    context.fillRect(x + point.x + drift * 10 * distance,
                        y + point.y - (18 + drift * 8) * distance, 1.5, 1.5);
                }
            }
            if (progress === 1 || reduceMotion.matches || !visible) stopAnimation();
            else frame = requestAnimationFrame(draw);
        }
        draw(start);
    }

    function stopAnimation() {
        cancelAnimationFrame(frame);
        for (const { digit } of particles) digit.style.opacity = '';
        particles.length = 0;
        canvas.width = 0;
    }

    function tick() {
        clearTimeout(timer);
        if (stopped) return;
        const remaining = deadline - Date.now();
        if (remaining <= 0) {
            stopped = true;
            stopAnimation();
            observer.disconnect();
            document.removeEventListener('visibilitychange', tick);
            window.removeEventListener('pageshow', tick);
            offer.querySelector('.coupon-offer__clock').hidden = true;
            const redeem = offer.querySelector('.coupon-offer__redeem');
            const returnFocus = redeem.contains(document.activeElement);
            redeem.remove();
            const status = offer.querySelector('.coupon-offer__status');
            status.textContent = 'مهلت استفاده از این کد تخفیف پایان یافت.';
            if (returnFocus) {
                status.tabIndex = -1;
                status.focus({ preventScroll: true });
            }
            return;
        }

        const total = Math.ceil(remaining / 1000);
        const values = [Math.floor(total / 3600), Math.floor(total / 60) % 60, total % 60];
        const changes = [];
        values.forEach((value, groupIndex) => {
            const group = groups[groupIndex];
            const digits = String(value).padStart(groupIndex === 0 ? hoursWidth : 2, '0');
            if (group.children.length !== digits.length) {
                group.replaceChildren(...Array.from(digits, digit => {
                    const span = document.createElement('span');
                    span.textContent = digit;
                    return span;
                }));
                return;
            }
            Array.from(digits).forEach((digit, index) => {
                const span = group.children[index];
                if (span.textContent === digit) return;
                changes.push({ digit: span, previous: span.textContent });
                span.textContent = digit;
            });
        });

        accessibleTime.dateTime = `PT${values[0]}H${values[1]}M${values[2]}S`;
        accessibleTime.textContent = values.map((value, index) =>
            `${numberFormatter.format(value)} ${labels[index]}`).join('، ');
        if (changes.length) {
            stopAnimation();
            animate(changes);
        }
        timer = setTimeout(tick, Math.max(1, remaining - (total - 1) * 1000));
    }

    tick();
    if (stopped) return;
    clock.hidden = false;
    offer.querySelector('.coupon-offer__deadline').hidden = true;
    copy.addEventListener('click', event => {
        if (Date.now() >= deadline) {
            event.stopPropagation();
            tick();
        }
    });
    document.addEventListener('visibilitychange', tick);
    window.addEventListener('pageshow', tick);
}

document.querySelectorAll('.coupon-offer[data-promotion]').forEach(mountCountdown);
