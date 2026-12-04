$(function () {
    const form = document.getElementById('appointment-form');
    const doctor = document.getElementById('doctor-select');
    const appointmentId = form.elements.Id.value;
    const dateInput = document.getElementById('appointment-date-input');
    const timeInput = document.getElementById('appointment-time-input');
    const submit = document.getElementById('submit-btn');
    const daysSection = document.getElementById('available-days-section');
    const daysContainer = document.getElementById('available-days-container');
    const daysStatus = document.getElementById('available-days-status');
    const timesSection = document.getElementById('available-times-section');
    const timesContainer = document.getElementById('available-times-container');
    const timesStatus = document.getElementById('available-times-status');
    let daysRequest;
    let timesRequest;

    $(doctor).select2({ width: '100%', placeholder: form.dataset.selectDoctor, allowClear: true });
    $(doctor).on('change', () => loadDays());
    loadDays(form.dataset.initialDate, form.dataset.initialTime);

    async function loadDays(initialDate, initialTime) {
        daysRequest?.abort();
        const request = daysRequest = new AbortController();
        resetTimes();
        dateInput.value = '';
        submit.disabled = true;
        daysContainer.replaceChildren();
        daysSection.hidden = !doctor.value;
        if (!doctor.value) return;

        daysStatus.textContent = form.dataset.loading;
        try {
            const days = await getAvailability(form.dataset.daysUrl, {}, request.signal);
            if (request.signal.aborted) return;
            daysStatus.textContent = days.length ? '' : form.dataset.noDays;
            for (const day of days) {
                const column = document.createElement('div');
                column.className = 'col-6 col-sm-4 col-md-3 col-lg-2';
                const button = createButton('day-card w-100');
                const name = document.createElement('span');
                name.className = 'day-name d-block';
                name.textContent = day.dayName;
                const date = document.createElement('span');
                date.className = 'day-date d-block';
                date.dir = 'ltr';
                date.textContent = day.formattedDate;
                button.append(name, date);
                button.addEventListener('click', () => selectDay(day, button));
                column.append(button);
                daysContainer.append(column);
                if (day.formattedDate === initialDate) selectDay(day, button, initialTime);
            }
        } catch {
            if (!request.signal.aborted) daysStatus.textContent = form.dataset.loadError;
        }
    }

    async function selectDay(day, button, initialTime) {
        markSelected(daysContainer, button);
        resetTimes();
        dateInput.value = day.formattedDate;
        submit.disabled = day.requiresTime;
        if (!day.requiresTime) return;

        const request = timesRequest = new AbortController();
        timesSection.hidden = false;
        timesStatus.textContent = form.dataset.loading;
        try {
            const slots = await getAvailability(form.dataset.timesUrl, { date: day.formattedDate }, request.signal);
            if (request.signal.aborted) return;
            timesStatus.textContent = slots.length ? '' : form.dataset.noTimes;
            for (const slot of slots) {
                const time = createButton('btn btn-outline-primary');
                time.dir = 'ltr';
                time.textContent = `${formatTime(slot.startsAt)} – ${formatTime(slot.endsAt)}`;
                const chooseTime = () => {
                    timeInput.value = slot.startsAt;
                    markSelected(timesContainer, time);
                    submit.disabled = false;
                };
                time.addEventListener('click', chooseTime);
                timesContainer.append(time);
                if (slot.startsAt === initialTime) chooseTime();
            }
        } catch {
            if (!request.signal.aborted) timesStatus.textContent = form.dataset.loadError;
        }
    }

    function formatTime(value) {
        const [hours, minutes] = value.split(':');
        const hour = Number(hours);
        const period = hour < 12 ? form.dataset.am : form.dataset.pm;
        return `${hour % 12 || 12}:${minutes} ${period}`;
    }

    function resetTimes() {
        timesRequest?.abort();
        timesSection.hidden = true;
        timesContainer.replaceChildren();
        timeInput.value = '';
    }

    async function getAvailability(path, query, signal) {
        const url = new URL(path, window.location.href);
        url.search = new URLSearchParams({ doctorId: doctor.value, ...query });
        if (appointmentId) url.searchParams.set('appointmentId', appointmentId);
        const response = await fetch(url, { signal, cache: 'no-store' });
        if (!response.ok) throw new Error(response.status);
        return response.json();
    }

    function createButton(className) {
        const button = document.createElement('button');
        button.type = 'button';
        button.className = className;
        button.setAttribute('aria-pressed', 'false');
        return button;
    }

    function markSelected(container, button) {
        const previous = container.querySelector('[aria-pressed="true"]');
        previous?.classList.remove('active', 'selected');
        previous?.setAttribute('aria-pressed', 'false');
        button.classList.add('active', 'selected');
        button.setAttribute('aria-pressed', 'true');
    }
});
