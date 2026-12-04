'use strict';

document.querySelectorAll('[data-device-cancel]').forEach(button => {
    button.addEventListener('click', event => {
        if (!window.confirm(button.dataset.confirm)) event.preventDefault();
    });
});

const deviceForm = document.getElementById('device-reservation');
if (deviceForm) {
    const device = deviceForm.elements.DeviceId;
    const date = deviceForm.elements.Date;
    const start = deviceForm.elements.Start;
    const end = deviceForm.elements.End;
    const status = document.getElementById('device-slot-status');
    const submit = deviceForm.querySelector('button[type="submit"]');
    let request;
    let slots = [];

    function updateSelect(select, options, selected) {
        select.options.length = 1;
        for (const option of options) select.add(new Option(option.label, option.value));
        select.value = options.some(option => String(option.value) === selected) ? selected : '';
        select.disabled = options.length === 0;
        $(select).trigger('change.select2');
    }

    function loadEnds(selectedEnd) {
        const options = [];
        if (start.value) {
            let cursor = Number(start.value);
            const startIndex = slots.findIndex(slot => slot.start === cursor);
            for (let index = startIndex; index >= 0 && index < slots.length && slots[index].start === cursor; index++) {
                const slot = slots[index];
                options.push({ value: slot.end, label: slot.endLabel });
                cursor = slot.end;
            }
        }
        updateSelect(end, options, selectedEnd);
        submit.disabled = !end.value;
    }

    async function loadTimes(initialStart, initialEnd) {
        request?.abort();
        slots = [];
        updateSelect(start, []);
        loadEnds();
        const selectedDate = date.value;
        if (!device.value || !/^\d{4}-\d{2}-\d{2}$/.test(selectedDate) ||
            selectedDate < date.dataset.minDate || selectedDate > date.dataset.maxDate) {
            status.textContent = '';
            return;
        }

        const pending = request = new AbortController();
        const url = new URL(deviceForm.dataset.slotsUrl, window.location.href);
        url.search = new URLSearchParams({ deviceId: device.value, date: selectedDate });
        status.textContent = deviceForm.dataset.loading;
        try {
            const response = await fetch(url, { signal: pending.signal, cache: 'no-store' });
            if (!response.ok) throw new Error(response.status);
            const available = await response.json();
            if (pending.signal.aborted) return;

            slots = available;
            status.textContent = slots.length ? '' : deviceForm.dataset.empty;
            updateSelect(start, slots.map(slot => ({ value: slot.start, label: slot.startLabel })), initialStart);
            loadEnds(initialEnd);
        } catch {
            if (!pending.signal.aborted) status.textContent = deviceForm.dataset.error;
        }
    }

    $(device).on('change', () => loadTimes());
    date.addEventListener('change', () => loadTimes());
    $(start).on('change', () => loadEnds());
    $(end).on('change', () => { submit.disabled = !end.value; });
    $(function () { loadTimes(deviceForm.dataset.initialStart, deviceForm.dataset.initialEnd); });
}

const serviceLines = document.getElementById('device-service-lines');
if (serviceLines) {
    const template = document.getElementById('device-service-template');
    const add = document.getElementById('device-add-service');
    let nextIndex = Number(serviceLines.dataset.nextIndex);
    const maxLines = Number(serviceLines.dataset.maxLines);

    function updateLineButtons() {
        add.disabled = serviceLines.children.length >= maxLines;
        serviceLines.querySelectorAll('[data-remove-service]').forEach(button => {
            button.disabled = serviceLines.children.length <= 1;
        });
    }

    add.addEventListener('click', () => {
        serviceLines.insertAdjacentHTML('beforeend', template.innerHTML.replaceAll('__index__', String(nextIndex++)));
        applySelect2();
        updateLineButtons();
        $(serviceLines.lastElementChild.querySelector('select')).select2('open');
    });

    serviceLines.addEventListener('click', event => {
        const remove = event.target.closest('[data-remove-service]');
        if (!remove || remove.disabled) return;
        const row = remove.closest('[data-service-line]');
        const control = $(row.querySelector('select'));
        if (control.hasClass('select2-hidden-accessible')) control.select2('destroy');
        row.remove();
        updateLineButtons();
        add.focus();
    });

    updateLineButtons();
}
