(() => {
    const dialog = document.querySelector('.clinic-request-dialog');
    if (!dialog?.showModal) return;

    const content = dialog.querySelector('[data-clinic-request-content]');
    const requestHeaders = { 'X-Requested-With': 'XMLHttpRequest' };
    let openedBy;
    let requestNumber = 0;
    let submitting = false;

    function message(text, role) {
        const element = document.createElement('p');
        element.setAttribute('role', role);
        element.className = role === 'alert' ? 'alert alert-danger mb-0' : 'text-body-secondary mb-0';
        element.textContent = text;
        return element;
    }

    async function render(url, options, currentRequest) {
        const response = await fetch(url, { ...options, headers: requestHeaders });
        if ((!response.ok && response.status !== 422) || response.redirected) {
            throw new Error('Clinic request could not be loaded.');
        }

        const html = await response.text();
        if (!dialog.open || currentRequest !== requestNumber) return;

        content.innerHTML = html;
        window.jQuery?.validator?.unobtrusive?.parse(content);
        content.querySelector('[data-request-success], .validation-summary-errors, input:not([type="hidden"])')?.focus();
    }

    document.addEventListener('click', async event => {
        const link = event.target.closest('[data-clinic-request-url]');
        if (!link || event.defaultPrevented || event.button !== 0 ||
            event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;

        event.preventDefault();
        openedBy = link;
        content.replaceChildren(message(dialog.dataset.loading, 'status'));
        dialog.showModal();
        const currentRequest = ++requestNumber;

        try {
            await render(link.dataset.clinicRequestUrl, {}, currentRequest);
        } catch {
            if (dialog.open && currentRequest === requestNumber) {
                const feedback = message(dialog.dataset.error, 'alert');
                const fallback = document.createElement('a');
                fallback.href = link.href;
                fallback.textContent = link.textContent.trim();
                fallback.className = 'btn clinic-plans-outline mt-3';
                content.replaceChildren(feedback, fallback);
            }
        }
    });

    dialog.addEventListener('submit', async event => {
        const form = event.target;
        if (!form.matches('[data-clinic-request-form]') || event.defaultPrevented) return;
        event.preventDefault();
        if (submitting) return;
        if (window.jQuery?.validator && !window.jQuery(form).valid()) return;

        submitting = true;
        form.querySelector('button[type="submit"]').disabled = true;
        form.setAttribute('aria-busy', 'true');
        const currentRequest = requestNumber;
        content.querySelector('[data-request-network-error]')?.remove();

        try {
            await render(form.action, { method: 'POST', body: new FormData(form) }, currentRequest);
        } catch {
            if (dialog.open && currentRequest === requestNumber) {
                const feedback = message(dialog.dataset.error, 'alert');
                feedback.dataset.requestNetworkError = '';
                content.prepend(feedback);
            }
        } finally {
            submitting = false;
            form.querySelector('button[type="submit"]').disabled = false;
            form.removeAttribute('aria-busy');
        }
    });

    dialog.addEventListener('close', () => {
        requestNumber++;
        openedBy?.focus();
    });
})();
