const main = document.querySelector("#main");
const headings = [...main.querySelectorAll(".paper-title")].map(heading => {
    const baseline = document.createElement("span");
    baseline.className = "paper-title__baseline";
    baseline.setAttribute("aria-hidden", "true");
    heading.prepend(baseline);
    return { heading, baseline, offset: 0 };
});

if (headings.length) {
    let frame = 0;
    function alignTitles() {
        frame = 0;
        const step = parseFloat(getComputedStyle(document.documentElement).getPropertyValue("--paper-line-step"));
        const scroll = window.scrollY;
        const offsets = headings.map(({ baseline, offset }) => {
            const documentBaseline = baseline.getBoundingClientRect().top + scroll - offset;
            return Math.round(documentBaseline / step) * step - documentBaseline;
        });
        headings.forEach((entry, index) => {
            const offset = offsets[index];
            if (offset === entry.offset) return;
            entry.heading.style.setProperty("--paper-title-offset", offset + "px");
            entry.offset = offset;
        });
    }

    function scheduleAlignment() {
        if (!frame) frame = requestAnimationFrame(alignTitles);
    }

    const layout = new ResizeObserver(scheduleAlignment);
    layout.observe(main);
    for (const { heading } of headings) layout.observe(heading);
    window.addEventListener("resize", scheduleAlignment);
    window.addEventListener("pageshow", scheduleAlignment);
    document.fonts.ready.then(scheduleAlignment);
    scheduleAlignment();
}
