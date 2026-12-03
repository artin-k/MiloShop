(() => {
    const surfaces = ".glow-card, .commerce-page :is(.button, .btn, .milo-button, .admin-nav a, .bookshelf-volumes button, .orb-pause)";
    const reducedMotion = matchMedia("(prefers-reduced-motion: reduce)");
    const reducedTransparency = matchMedia("(prefers-reduced-transparency: reduce)");
    const properties = ["--glow-card-x", "--glow-card-y", "--glow-card-phase", "--glow-card-active"];
    let litSurface = null;
    let pointer = null;
    let frame = 0;
    let touchId = null;
    let releaseTimer;

    function clearGlow() {
        if (!litSurface) return;
        for (const property of properties) litSurface.style.removeProperty(property);
        litSurface = null;
    }

    function paintGlow() {
        frame = 0;
        const { surface, x, y } = pointer;
        const bounds = surface.getBoundingClientRect();
        if (!bounds.width || !bounds.height) {
            clearGlow();
            return;
        }
        if (surface !== litSurface) {
            clearGlow();
            litSurface = surface;
        }

        const style = surface.style;
        style.setProperty("--glow-card-x", ((x - bounds.left) / bounds.width * surface.offsetWidth).toFixed(2) + "px");
        style.setProperty("--glow-card-y", ((y - bounds.top) / bounds.height * surface.offsetHeight).toFixed(2) + "px");
        style.setProperty("--glow-card-phase", (x / window.innerWidth).toFixed(3));
        style.setProperty("--glow-card-active", "1");
    }

    function reset() {
        clearTimeout(releaseTimer);
        touchId = null;
        cancelAnimationFrame(frame);
        frame = 0;
        pointer = null;
        clearGlow();
    }

    function track(event) {
        if (!event.isPrimary || reducedMotion.matches || reducedTransparency.matches) return;
        const surface = event.target instanceof Element && event.target.closest(surfaces);
        if (!surface || surface.matches(":disabled")) {
            reset();
            return;
        }
        clearTimeout(releaseTimer);
        pointer = { surface, x: event.clientX, y: event.clientY };
        if (!frame) frame = requestAnimationFrame(paintGlow);
    }

    document.addEventListener("pointerdown", event => {
        if (event.pointerType === "touch" && event.isPrimary) touchId = event.pointerId;
        track(event);
    }, { passive: true });
    document.addEventListener("pointermove", event => {
        if (event.pointerType !== "touch" || touchId === event.pointerId) track(event);
    }, { passive: true });
    document.addEventListener("pointerup", event => {
        if (touchId !== event.pointerId) return;
        touchId = null;
        releaseTimer = setTimeout(reset, 160);
    }, { passive: true });

    document.addEventListener("pointerleave", event => {
        if (event.pointerType !== "touch") reset();
    });
    document.addEventListener("pointercancel", reset);
    window.addEventListener("blur", reset);
    window.addEventListener("scroll", reset, { capture: true, passive: true });
    reducedMotion.addEventListener("change", reset);
    reducedTransparency.addEventListener("change", reset);
})();
