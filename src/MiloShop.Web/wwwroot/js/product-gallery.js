// Adapted from the supplied Polaroid Line Carousel. Coordinates start at the right in RTL.
const wall = document.querySelector(".photo-wall");
if (wall) mountPhotoLine(wall);

function mountPhotoLine(wall) {
    const line = wall.querySelector(".photo-line");
    const cards = [...line.querySelectorAll(".photo-card")];
    const controls = wall.querySelector(".photo-controls");
    if (cards.length < 2 || !controls) return;

    const position = controls.querySelector(".photo-position");
    const previous = controls.querySelector("[data-prev]");
    const next = controls.querySelector("[data-next]");
    const play = controls.querySelector("[data-play]");
    const reduce = matchMedia("(prefers-reduced-motion: reduce)");
    const numbers = new Intl.NumberFormat("fa-IR");
    const swing = cards.map(() => ({ angle: 0, speed: 0 }));
    let active = -1, target = 0, offset = 0, velocity = 0;
    let width, cardWidth, spacing;
    let allVisible = false;
    let visible = false, paused = reduce.matches, drag = null, suppressClick = false;
    let frame = 0, lastFrame = 0, timer = 0;

    function select(index) {
        if (index === active) return;
        active = index;
        cards.forEach((card, i) => {
            card.classList.toggle("is-current", i === index);
            card.tabIndex = allVisible || i === index ? 0 : -1;
        });
        position.textContent = "مجموعه " + numbers.format(index + 1) + " از " + numbers.format(cards.length);
    }

    function draw(now, dt) {
        const near = Math.max(0, Math.min(cards.length - 1, Math.round(offset / spacing)));
        select(near);
        const anchor = allVisible ? (cards.length - 1) * spacing / 2 : offset;
        cards.forEach((card, i) => {
            const x = width / 2 + anchor - i * spacing;
            const t = Math.max(0, Math.min(1, x / width));
            const y = 10 + 156 * t * (1 - t) - 6;
            const s = swing[i];
            if (reduce.matches) s.angle = s.speed = 0;
            else {
                const breeze = Math.sin(now / 1300 + i * 1.7) * .52;
                s.speed += (-38 * s.angle - 4.2 * s.speed + velocity * .0034 + breeze) * dt;
                s.angle = Math.max(-.6, Math.min(.6, s.angle + s.speed * dt));
            }
            card.style.transform = 'translate(' + (x - cardWidth / 2).toFixed(2) + 'px,' + y.toFixed(2) + 'px) rotate(' + s.angle.toFixed(4) + 'rad)';
        });
    }

    function tick(now) {
        frame = 0;
        const dt = Math.min(.033, (now - lastFrame) / 1000);
        lastFrame = now;
        if (!drag?.moved) {
            velocity += (70 * (target * spacing - offset) - 2 * Math.sqrt(70) * velocity) * dt;
            offset += velocity * dt;
        }
        draw(now, dt);
        scheduleFrame();
    }

    function scheduleFrame() {
        if (visible && !document.hidden && !reduce.matches && !frame) frame = requestAnimationFrame(tick);
    }

    function go(index) {
        target = (index + cards.length) % cards.length;
        if (reduce.matches) {
            offset = target * spacing;
            velocity = 0;
            draw(0, 0);
        }
    }

    function resize() {
        width = line.clientWidth;
        if (!width) return;
        cardWidth = cards[0].offsetWidth;
        spacing = cardWidth * 1.08;
        const showAll = (cards.length - 1) * spacing + cardWidth + 32 <= width;
        if (allVisible !== showAll) {
            allVisible = showAll;
            active = -1;
        }
        offset = target * spacing;
        velocity = 0;
        draw(0, 0);
    }

    function resetTimer() {
        clearTimeout(timer);
        if (!visible || paused || document.hidden || drag) return;
        timer = setTimeout(() => { go(target + 1); resetTimer(); }, 4500);
    }

    function setPaused(value) {
        paused = value;
        play.classList.toggle("is-paused", paused);
        play.setAttribute("aria-label", paused ? "شروع پخش خودکار" : "توقف پخش خودکار");
        position.setAttribute("aria-live", paused ? "polite" : "off");
        resetTimer();
    }

    wall.classList.add("is-ready");
    controls.hidden = false;
    resize();
    new ResizeObserver(resize).observe(line);
    function refresh() {
        cancelAnimationFrame(frame);
        frame = 0;
        lastFrame = performance.now();
        scheduleFrame();
        resetTimer();
    }
    new IntersectionObserver(([entry]) => { visible = entry.isIntersecting; refresh(); }).observe(wall);
    document.addEventListener("visibilitychange", refresh);
    reduce.addEventListener("change", () => { setPaused(reduce.matches); resize(); refresh(); });
    setPaused(paused);
    // Stop automatic advancement while a shopper reads or operates the gallery.
    wall.addEventListener("focusin", event => { if (event.target !== play) setPaused(true); });
    play.addEventListener("click", () => setPaused(!paused));
    function step(delta) { setPaused(true); go(target + delta); }
    previous.addEventListener("click", () => step(-1));
    next.addEventListener("click", () => step(1));
    wall.addEventListener("keydown", event => {
        if (event.key !== "ArrowLeft" && event.key !== "ArrowRight") return;
        event.preventDefault();
        const forward = event.key === "ArrowLeft";
        if (line.contains(document.activeElement)) (forward ? next : previous).focus({ preventScroll: true });
        step(forward ? 1 : -1);
    });

    line.addEventListener("pointerdown", event => {
        if (event.button !== 0 || !event.isPrimary) return;
        suppressClick = false;
        drag = { id: event.pointerId, x: event.clientX, offset, lastX: event.clientX, time: event.timeStamp, moved: false };
        setPaused(true);
    });
    line.addEventListener("pointermove", event => {
        if (!drag || drag.id !== event.pointerId) return;
        const distance = event.clientX - drag.x;
        if (!drag.moved && Math.abs(distance) < 6) return;
        drag.moved = true;
        line.setPointerCapture(event.pointerId);
        line.classList.add("is-dragging");
        velocity = .7 * (event.clientX - drag.lastX) * 1000 / Math.max(1, event.timeStamp - drag.time) + .3 * velocity;
        drag.lastX = event.clientX;
        drag.time = event.timeStamp;
        offset = Math.max(0, Math.min((cards.length - 1) * spacing, drag.offset + distance));
        if (reduce.matches) draw(0, 0);
    });
    function release(event) {
        if (!drag || drag.id !== event.pointerId) return;
        if (drag.moved) {
            suppressClick = true;
            if (event.timeStamp - drag.time > 100 || event.type === "pointercancel") velocity = 0;
            const projected = Math.round((offset + velocity * .18) / spacing);
            go(Math.max(0, Math.min(cards.length - 1, projected)));
        }
        drag = null;
        line.classList.remove("is-dragging");
    }
    window.addEventListener("pointerup", release);
    window.addEventListener("pointercancel", release);
    line.addEventListener("click", event => {
        if (event.detail && suppressClick) { event.preventDefault(); suppressClick = false; return; }
        const index = cards.indexOf(event.target.closest(".photo-card"));
        if (!allVisible && index >= 0 && index !== active && !event.ctrlKey && !event.metaKey && !event.shiftKey) {
            event.preventDefault();
            go(index);
        }
    });
}
