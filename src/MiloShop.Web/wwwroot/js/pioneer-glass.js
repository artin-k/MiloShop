(() => {
    if (!CSS.supports("mask-composite", "exclude")) return;

    const glass = ".pioneer-glass, .commerce-page :is(.button, .btn, .milo-button, .admin-nav a, .bookshelf-volumes button, .orb-pause)";
    const hover = matchMedia("(any-hover: hover) and (prefers-reduced-motion: no-preference)");
    const reducedTransparency = matchMedia("(prefers-reduced-transparency: reduce)");
    const properties = ["--pioneer-glow-x", "--pioneer-glow-y", "--pioneer-glow-phase", "--pioneer-glow-strength"];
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
        const localX = x - bounds.left;
        const localY = y - bounds.top;
        const cornerX = Math.min(localX, bounds.width - localX);
        const cornerY = Math.min(localY, bounds.height - localY);
        if (cornerX < 0 || cornerY < 0 || !bounds.width || !bounds.height) {
            clearGlow();
            return;
        }

        const reach = Math.min(115, Math.max(50, Math.min(bounds.width, bounds.height) * 1.4));
        const strength = 1 - Math.hypot(cornerX, cornerY) / reach;
        if (strength <= 0) {
            clearGlow();
            return;
        }
        if (surface !== litSurface) {
            clearGlow();
            litSurface = surface;
        }

        const style = surface.style;
        style.setProperty("--pioneer-glow-x", (localX / bounds.width * surface.offsetWidth).toFixed(2) + "px");
        style.setProperty("--pioneer-glow-y", (localY / bounds.height * surface.offsetHeight).toFixed(2) + "px");
        style.setProperty("--pioneer-glow-phase", (x / window.innerWidth).toFixed(3));
        style.setProperty("--pioneer-glow-strength", strength.toFixed(3));
    }

    function reset() {
        cancelAnimationFrame(frame);
        frame = 0;
        pointer = null;
        clearGlow();
    }

    document.addEventListener("pointermove", event => {
        if (!hover.matches || reducedTransparency.matches || event.pointerType === "touch") return;
        const surface = event.target instanceof Element && event.target.closest(glass);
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
