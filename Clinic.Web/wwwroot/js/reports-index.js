function initReportsIndex(options) {
    options = options || {};

    var filters = {
        startDate: $('#startDate').val() || '',
        endDate: $('#endDate').val() || '',
        doctorId: $('#reportDoctorId').val() || options.doctorId || '',
        date: $('#reportDate').val() || ''
    };

    applySelect2();

    if (options.getDoctorsUrl) {
        $.ajax({
            url: options.getDoctorsUrl,
            type: 'GET',
            success: function (doctors) {
                var $select = $('#doctorId');
                doctors.forEach(function (doctor) {
                    $select.append(new Option(doctor.text, doctor.value));
                });
                $select.val(filters.doctorId).trigger('change');
            }
        });
    }

    return ServerDataTable.init({
        tableSelector: '#reportsTable',
        listUrl: $('#reportsTable').data('list-url'),
        defaultOrder: $('#reportsTable').data('default-order'),
        antiForgeryToken: $('#reportsAntiforgeryToken').val(),
        tableTitle: options.tableTitle,
        customDataFn: function () {
            return filters;
        },
        errorMessage: typeof localization !== 'undefined' ? localization.errorMessage : ''
    });
}
