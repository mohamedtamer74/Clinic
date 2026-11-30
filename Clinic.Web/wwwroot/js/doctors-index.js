function initDoctorsIndex(options) {
    const {
        errorMessage
    } = options;

    // ── Details Offcanvas ───────────────────────────────────────────────
    $(document).on('click', '.js-show-details', function () {
        var id = $(this).data('id');
        var name = $(this).find('.fw-semibold').text().trim();
        var offcanvas = new bootstrap.Offcanvas(document.getElementById('doctorDetailsOffcanvas'));

        $('#doctorDetailsName').text(name);
        $('#doctorDetailsBody').html(
            '<div class="text-center py-5"><div class="spinner-border text-primary" role="status"></div></div>'
        );

        offcanvas.show();

        $.get('/Doctors/DetailsPartial/' + id, function (html) {
            $('#doctorDetailsBody').html(html);
        }).fail(function () {
            $('#doctorDetailsBody').html(
                '<div class="alert alert-danger m-3">' + errorMessage + '</div>'
            );
        });
    });

    // ── Schedules and leave offcanvas ───────────────────────────────────
    var activePanel = null;
    var _schedulesOffcanvas = new bootstrap.Offcanvas(document.getElementById('schedulesOffcanvas'));

    function loadCalendarPanel(panel) {
        $('#schedulesBody').html(
            '<div class="text-center py-5"><div class="spinner-border text-info" role="status"></div></div>'
        );
        $.get(panel.url, function (html) {
            if (activePanel !== panel) return;
            $('#schedulesBody').html(html);

            // init flatpickr time pickers on the newly loaded inputs
            $('#schedulesBody .js-offcanvas-timepicker').each(function () {
                flatpickr(this, {
                    enableTime: true,
                    noCalendar: true,
                    dateFormat: 'H:i',
                    time_24hr: true,
                    minuteIncrement: 15,
                    // append inside offcanvas so z-index works correctly
                    appendTo: document.getElementById('schedulesOffcanvas')
                });
            });

            // init select2 — use dropdownParent to render inside offcanvas
            $('#schedulesBody .js-select2-offcanvas').each(function () {
                var $el = $(this);
                if ($el.hasClass('select2-hidden-accessible')) return;
                $el.select2({
                    width: '100%',
                    dropdownParent: $('#schedulesOffcanvas')
                });
            });
        }).fail(function () {
            if (activePanel !== panel) return;
            $('#schedulesBody').html(
                '<div class="alert alert-danger m-3">' + errorMessage + '</div>'
            );
        });
    }

    $(document).on('click', '.js-doctor-calendar', function () {
        var $button = $(this);
        activePanel = { url: $button.data('url') };
        $('#doctorCalendarSection').text($button.data('title'));
        $('#scheduleDoctorName').text($button.data('name'));
        loadCalendarPanel(activePanel);
        _schedulesOffcanvas.show();
    });

    // Add a weekly schedule or single leave day
    $(document).on('submit', '#add-schedule-form, #add-leave-form', function (e) {
        e.preventDefault();
        var $form = $(this);
        var $btn = $form.find('[type=submit]');
        var panel = activePanel;
        $btn.prop('disabled', true);

        // serialize form data and append the CSRF token
        var formData = $form.serialize() +
            '&__RequestVerificationToken=' +
            encodeURIComponent($('input[name="__RequestVerificationToken"]').val());

        $.ajax({
            url: $form.attr('action') || '/Doctors/AddSchedule',
            type: 'POST',
            data: formData,
            success: function (res) {
                if (activePanel !== panel) return;
                if (res.success) {
                    loadCalendarPanel(panel);
                } else {
                    showScheduleAlert(res.message || errorMessage, 'danger');
                    $btn.prop('disabled', false);
                }
            },
            error: function () {
                if (activePanel !== panel) return;
                showScheduleAlert(errorMessage, 'danger');
                $btn.prop('disabled', false);
            }
        });
    });

    // Delete a weekly schedule or single leave day
    $(document).on('click', '.js-delete-schedule, .js-delete-leave', function () {
        var $btn = $(this);
        var panel = activePanel;
        $btn.prop('disabled', true);

        $.ajax({
            url: $btn.data('url') || '/Doctors/DeleteSchedule',
            type: 'POST',
            data: {
                id: $btn.data('id'),
                '__RequestVerificationToken': $('input[name="__RequestVerificationToken"]').val()
            },
            success: function (res) {
                if (activePanel !== panel) return;
                if (res.success) {
                    loadCalendarPanel(panel);
                } else {
                    showScheduleAlert(res.message || errorMessage, 'danger');
                    $btn.prop('disabled', false);
                }
            },
            error: function () {
                if (activePanel !== panel) return;
                showScheduleAlert(errorMessage, 'danger');
                $btn.prop('disabled', false);
            }
        });
    });

    function showScheduleAlert(msg, type) {
        var $alert = $('<div class="alert alert-' + type + ' alert-dismissible" role="alert">' +
            msg +
            '<button type="button" class="btn-close" data-bs-dismiss="alert"></button>' +
            '</div>');
        $('#schedules-alert-area').html($alert);
    }
}
