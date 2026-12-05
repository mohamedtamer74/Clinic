(() => {
    const activationForm = document.querySelector('[data-clinic-activation-form]');
    if (activationForm) {
        const token = activationForm.elements.Token;
        if (window.location.hash) {
            token.value = window.location.hash.slice(1);
            window.history.replaceState(null, '', window.location.pathname + window.location.search);
        }
        const tokenIsValid = /^[0-9a-f]{64}$/i.test(token.value);
        activationForm.querySelector('button[type="submit"]').disabled = !tokenIsValid;
        activationForm.querySelector('[data-clinic-activation-missing]').classList.toggle('d-none', tokenIsValid);
    }

    const invitationLink = document.querySelector('[data-clinic-invitation-link]');
    if (invitationLink) {
        invitationLink.value = new URL(invitationLink.value, window.location.origin).href;
        document.querySelector('[data-clinic-copy-link]').addEventListener('click', async () => {
            const status = document.querySelector('[data-clinic-copy-status]');
            try {
                await navigator.clipboard.writeText(invitationLink.value);
                status.textContent = status.dataset.message;
            } catch {
                invitationLink.focus();
                invitationLink.select();
            }
        });
    }

    const expiry = document.querySelector('[data-clinic-expiry]');
    if (expiry) {
        expiry.textContent = new Intl.DateTimeFormat(document.documentElement.lang, {
            dateStyle: 'medium', timeStyle: 'short'
        }).format(new Date(expiry.dateTime));
    }
})();
