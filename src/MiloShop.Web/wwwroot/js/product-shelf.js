const reducedMotion = matchMedia("(prefers-reduced-motion: reduce)");
const shelf = document.querySelector("[data-product-shelf]");

if (shelf) {
    const tabList = shelf.querySelector('.shelf-tabs');
    if (tabList) {
        const tabs = [...tabList.querySelectorAll('[role="tab"]')];
        const panels = [...shelf.querySelectorAll('[data-shelf-panel]')];
        let active = 0;
        tabs.forEach((tab, index) => {
            panels[index].setAttribute('role', 'tabpanel');
            panels[index].setAttribute('aria-labelledby', tab.id);
            tab.addEventListener('click', () => select(index));
        });
        tabList.hidden = false;

        function select(index) {
            if (index === active) return;
            tabs[active].setAttribute('aria-selected', 'false');
            tabs[active].tabIndex = -1;
            panels[active].hidden = true;
            tabs[index].setAttribute('aria-selected', 'true');
            tabs[index].tabIndex = 0;
            const panel = panels[index];
            panel.hidden = false;
            panel.getAnimations?.().forEach(animation => animation.cancel());
            if (!reducedMotion.matches) {
                panel.animate?.([{ opacity: .45, translate: '0 4px' }, { opacity: 1, translate: '0 0' }],
                    { duration: 200, easing: 'ease-out' });
            }
            active = index;
        }

        tabList.addEventListener('keydown', event => {
            const rtl = getComputedStyle(tabList).direction === 'rtl';
            let index;
            switch (event.key) {
                case 'ArrowLeft': index = active + (rtl ? 1 : -1); break;
                case 'ArrowRight': index = active + (rtl ? -1 : 1); break;
                case 'Home': index = 0; break;
                case 'End': index = tabs.length - 1; break;
                default: return;
            }
            event.preventDefault();
            index = (index + tabs.length) % tabs.length;
            select(index);
            tabs[index].focus();
        });
    }
}
