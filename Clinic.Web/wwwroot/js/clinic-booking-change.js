'use strict';

const effectiveDate = document.getElementById('effectiveDate');
const changeImpact = document.getElementById('clinic-change-impact');
if (effectiveDate && changeImpact) {
    const dateEdited = document.getElementById('clinic-change-date-edited');
    const updatePreviewVisibility = () => {
        changeImpact.hidden = effectiveDate.value !== effectiveDate.defaultValue;
        dateEdited.hidden = !changeImpact.hidden;
    };
    effectiveDate.addEventListener('input', updatePreviewVisibility);
    window.addEventListener('pageshow', updatePreviewVisibility);
    updatePreviewVisibility();
}

document.querySelectorAll('[data-dialog-open]').forEach(button => {
    button.addEventListener('click', () => {
        if (button.hasAttribute('data-check-form') && !button.form.reportValidity()) return;
        document.getElementById(button.dataset.dialogOpen).showModal();
    });
});

document.querySelectorAll('[data-dialog-close]').forEach(button => {
    button.addEventListener('click', () => button.closest('dialog').close());
});
