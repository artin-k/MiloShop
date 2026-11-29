(() => {
    const shell = document.querySelector('.dash-shell');
    const menu = shell.querySelector('.dash-menu');
    const button = shell.querySelector('.dash-collapse');
    const smallScreen = matchMedia('(max-width: 760px)');
    const key = 'milo-dashboard-compact';
    let compact = false;
    try { compact = localStorage.getItem(key) === 'true'; } catch { /* Optional preference. */ }

    function updateLayout() {
        const mobile = smallScreen.matches;
        menu.open = !mobile;
        shell.classList.toggle('is-compact', compact && !mobile);
        button.hidden = mobile;
        button.setAttribute('aria-expanded', String(!compact));
        button.setAttribute('aria-label', compact ? 'باز کردن فهرست' : 'جمع کردن فهرست');
        button.title = button.getAttribute('aria-label');
    }
    button.addEventListener('click', () => {
        compact = !compact;
        try { localStorage.setItem(key, String(compact)); } catch { /* Works for this page. */ }
        updateLayout();
    });
    smallScreen.addEventListener('change', updateLayout);
    menu.addEventListener('keydown', event => {
        if (smallScreen.matches && event.key === 'Escape' && menu.open) {
            menu.open = false;
            menu.querySelector('summary').focus();
        }
    });
    updateLayout();
})();
