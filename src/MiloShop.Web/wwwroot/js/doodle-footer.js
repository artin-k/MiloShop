const footer = document.querySelector('[data-doodle-footer]');

if (footer) {
    const stage = footer.querySelector('[data-doodle-stage]');
    const crew = [...stage.querySelectorAll('[data-crew-says]')];
    const confetti = [...stage.querySelectorAll('.doodle-confetti')];
    const speech = stage.querySelector('[data-crew-speech]');
    const toggle = footer.querySelector('[data-doodle-motion]');
    const preference = matchMedia('(prefers-reduced-motion: reduce)');
    let paused = false;
    let visible = false;
    let introduced = false;
    let speechTimer;
    let hop;
    let pointerFrame = 0;
    let pointer;

    function clearPointerEffects() {
        cancelAnimationFrame(pointerFrame);
        pointerFrame = 0;
        for (const member of crew) {
            member.style.removeProperty('--gaze-x');
            member.style.removeProperty('--gaze-y');
        }
        for (const doodle of confetti) {
            doodle.style.removeProperty('--scatter-x');
            doodle.style.removeProperty('--scatter-y');
        }
    }

    function clearPop(doodle) {
        doodle.getAnimations().find(animation => animation.id === 'doodle-pop')?.cancel();
    }

    function syncMotion() {
        const running = visible && !paused && !preference.matches && !document.hidden;
        footer.toggleAttribute('data-doodle-running', running);
        toggle.hidden = preference.matches;
        toggle.textContent = paused ? 'پخش پویانمایی' : 'توقف پویانمایی';
        if (!running) {
            footer.removeAttribute('data-doodle-intro');
            hop?.cancel();
            confetti.forEach(clearPop);
            clearPointerEffects();
        }
    }

    if ('IntersectionObserver' in window) {
        new IntersectionObserver(([entry]) => {
            visible = entry.isIntersecting;
            if (visible && !introduced) {
                introduced = true;
                if (!preference.matches && !paused) footer.setAttribute('data-doodle-intro', '');
            }
            syncMotion();
        }, { threshold: 0.08 }).observe(stage);
        preference.addEventListener('change', syncMotion);
        document.addEventListener('visibilitychange', syncMotion);
        toggle.addEventListener('click', () => {
            paused = !paused;
            syncMotion();
        });
        syncMotion();
    }

    function reactToPointer() {
        pointerFrame = 0;
        const offsets = crew.map(member => {
            const box = member.getBoundingClientRect();
            const dx = pointer.x - box.left - box.width / 2;
            const dy = pointer.y - box.top - box.height * .38;
            const distance = Math.max(45, Math.hypot(dx, dy));
            return [1.5 * dx / distance, 1.5 * dy / distance];
        });
        const sky = stage.getBoundingClientRect();
        const scatter = confetti.map(doodle => {
            const x = sky.left + sky.width * parseFloat(doodle.style.getPropertyValue('--doodle-x')) / 100;
            const y = sky.top + sky.height * parseFloat(doodle.style.getPropertyValue('--doodle-y')) / 100;
            const dx = x - pointer.x;
            const dy = y - pointer.y;
            const distance = Math.hypot(dx, dy);
            const force = Math.max(0, 1 - distance / 74) * 16 / Math.max(distance, 1);
            return [dx * force, dy * force];
        });
        crew.forEach((member, i) => {
            member.style.setProperty('--gaze-x', offsets[i][0] + 'px');
            member.style.setProperty('--gaze-y', offsets[i][1] + 'px');
        });
        confetti.forEach((doodle, i) => {
            doodle.style.setProperty('--scatter-x', scatter[i][0] + 'px');
            doodle.style.setProperty('--scatter-y', scatter[i][1] + 'px');
        });
    }

    stage.addEventListener('pointermove', event => {
        if (!footer.hasAttribute('data-doodle-running') || event.pointerType === 'touch') return;
        pointer = { x: event.clientX, y: event.clientY };
        if (!pointerFrame) pointerFrame = requestAnimationFrame(reactToPointer);
    });
    stage.addEventListener('pointerleave', clearPointerEffects);

    for (const doodle of confetti) {
        doodle.addEventListener('click', () => {
            if (!footer.hasAttribute('data-doodle-running')) return;
            clearPop(doodle);
            doodle.animate([
                { scale: 1 },
                { scale: 1.6, opacity: 0, offset: .25 },
                { scale: .65, opacity: 0, offset: .72 },
                { scale: 1, opacity: 1 }
            ], { duration: 1000, easing: 'ease-out', id: 'doodle-pop' });
        });
    }

    for (const member of crew) {
        member.disabled = false;
        member.addEventListener('click', () => {
            clearTimeout(speechTimer);
            const y = member.getBoundingClientRect().top - stage.getBoundingClientRect().top;
            speech.style.setProperty('--speech-x', member.style.getPropertyValue('--crew-x'));
            speech.style.setProperty('--speech-y', Math.max(0, y - 48) + 'px');
            speech.textContent = member.dataset.crewSays;
            if (!preference.matches && !paused) {
                hop?.cancel();
                hop = member.querySelector('svg').animate([
                    { transform: 'none' },
                    { transform: 'translateY(-12px) rotate(-5deg)', offset: .42 },
                    { transform: 'none' }
                ], { duration: 420, easing: 'ease-out' });
            }
            speechTimer = setTimeout(() => { speech.textContent = ''; }, 3200);
        });
    }
}
