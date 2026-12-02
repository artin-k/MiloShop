(() => {
    const surfaces = ".glow-card, .commerce-page :is(.button, .btn, .milo-button, .admin-nav a, .bookshelf-volumes button, .orb-pause)";
    const hover = matchMedia("(any-hover: hover) and (prefers-reduced-motion: no-preference)");
    const reducedTransparency = matchMedia("(prefers-reduced-transparency: reduce)");
    const properties = ["--glow-card-x", "--glow-card-y", "--glow-card-phase", "--glow-card-active"];
    let litSurface = null;
    let pointer = null;
    let frame = 0;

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
        cancelAnimationFrame(frame);
        frame = 0;
        pointer = null;
        clearGlow();
    }

    document.addEventListener("pointermove", event => {
        if (!hover.matches || reducedTransparency.matches || event.pointerType === "touch") return;
        const surface = event.target instanceof Element && event.target.closest(surfaces);
        if (!surface || surface.matches(":disabled")) {
            reset();
            return;
        }
        pointer = { surface, x: event.clientX, y: event.clientY };
        if (!frame) frame = requestAnimationFrame(paintGlow);
    }, { passive: true });

    document.addEventListener("pointerleave", reset);
    document.addEventListener("pointercancel", reset);
    window.addEventListener("blur", reset);
    window.addEventListener("scroll", reset, { capture: true, passive: true });
    hover.addEventListener("change", reset);
    reducedTransparency.addEventListener("change", reset);
})();
