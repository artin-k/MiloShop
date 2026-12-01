const months = ['فروردین', 'اردیبهشت', 'خرداد', 'تیر', 'مرداد', 'شهریور', 'مهر', 'آبان', 'آذر', 'دی', 'بهمن', 'اسفند'];
const weekdays = ['ش', 'ی', 'د', 'س', 'چ', 'پ', 'ج'];
const number = new Intl.NumberFormat('fa-IR', { useGrouping: false });
const ascii = text => text.replace(/[۰-۹]/g, c => String(c.charCodeAt(0) - 1776))
    .replace(/[٠-٩]/g, c => String(c.charCodeAt(0) - 1632));

for (const field of document.querySelectorAll('.jalali-field')) {
    const input = field.querySelector('input');
    const toggle = field.querySelector('[data-open]');
    const calendar = field.querySelector('.jalali-calendar');
    const heading = calendar.querySelector('strong');
    const days = calendar.querySelector('[data-days]');
    let month;
    let year;
    let request = 0;
    toggle.hidden = false;

    function close() {
        request++;
        calendar.hidden = true;
        toggle.setAttribute('aria-expanded', 'false');
    }
    async function show(y, m) {
        const version = ++request;
        const url = new URL(field.dataset.calendarUrl, location.origin);
        if (y && m) {
            url.searchParams.set('year', y);
            url.searchParams.set('month', m);
        }
        try {
            const response = await fetch(url);
            if (!response.ok) throw new Error();
            const data = await response.json();
            if (request !== version) return;
            year = data.year;
            month = data.month;
            heading.textContent = months[month - 1] + ' ' + number.format(year);
            days.replaceChildren();
            for (const name of weekdays) {
                const label = document.createElement('span');
                label.textContent = name;
                days.append(label);
            }
            for (let i = 0; i < data.offset; i++) days.append(document.createElement('span'));
            for (let d = 1; d <= data.days; d++) {
                const value = [year, month, d].map(n => String(n).padStart(2, '0')).join('/');
                const button = document.createElement('button');
                button.type = 'button';
                button.textContent = number.format(d);
                button.dataset.value = value;
                button.setAttribute('aria-label', number.format(d) + ' ' + heading.textContent);
                button.setAttribute('aria-pressed', String(value === ascii(input.value)));
                if (value === data.today) button.setAttribute('aria-current', 'date');
                days.append(button);
            }
        } catch {
            if (request !== version) return;
            heading.textContent = 'تقویم بارگذاری نشد. تاریخ را وارد کنید.';
            days.replaceChildren();
        }
    }

    input.addEventListener('change', () => {
        input.classList.remove('input-validation-error');
        const feedback = field.querySelector('[data-valmsg-for]');
        if (feedback) feedback.textContent = '';
    });
    toggle.addEventListener('click', () => {
        if (!calendar.hidden) { close(); return; }
        calendar.hidden = false;
        toggle.setAttribute('aria-expanded', 'true');
        const match = /^(\d{4})\/(\d{1,2})\//.exec(ascii(input.value.trim()));
        if (match && +match[2] >= 1 && +match[2] <= 12) show(+match[1], +match[2]);
        else show();
    });
    calendar.addEventListener('click', event => {
        const button = event.target.closest('button');
        if (!button) return;
        if (button.dataset.value) {
            input.value = button.dataset.value;
            input.dispatchEvent(new Event('change', { bubbles: true }));
            close();
            toggle.focus();
        } else if (button.dataset.month && year) {
            const next = year * 12 + month - 1 + Number(button.dataset.month);
            show(Math.floor(next / 12), next % 12 + 1);
        }
    });
    field.addEventListener('keydown', event => {
        if (event.key === 'Escape' && !calendar.hidden) { close(); toggle.focus(); }
    });
    document.addEventListener('click', event => {
        if (!calendar.hidden && !field.contains(event.target)) close();
    });
}
