function initInvoicesIndex(options) {
    var datatable;
    options = options || {};

    function loadDoctors(getDoctorsUrl) {
        var $filterDoctor = $('#filterDoctor');
        if (!$filterDoctor.length || !getDoctorsUrl) return;

        $.ajax({
            url: getDoctorsUrl,
            type: 'GET',
            success: function (doctors) {
                doctors.forEach(function (doctor) {
                    $filterDoctor.append('<option value="' + doctor.value + '">' + doctor.text + '</option>');
                });
                applySelect2();
            }
        });
    }

    // Initialize select2
    applySelect2();

    loadDoctors(options.getDoctorsUrl);

    var $dataDiv = $('#create-button-data');
    datatable = ServerDataTable.init({
        tableSelector: '#invoicesTable',
        listUrl: $('#invoicesTable').data('list-url'),
        defaultOrder: $('#invoicesTable').data('default-order'),
        antiForgeryToken: $('#invoicesAntiforgeryToken').val(),
        tableTitle: $dataDiv.data('address'),
        createButton: {
            mode: $dataDiv.data('mode'),
            title: $dataDiv.data('title'),
            url: $dataDiv.data('url'),
            label: $dataDiv.data('label')
        },
        customDataFn: function() {
            return {
                filterInvoiceStatus: $('#filterInvoiceStatus').val() || 0,
                filterDoctorId: $('#filterDoctor').val() || 0
            };
        },
        errorMessage: typeof localization !== 'undefined' ? localization.errorMessage : ''
    });

    // Filter change events
    $('#filterInvoiceStatus, #filterDoctor').on('change', function() {
        if (datatable) {
            datatable.ajax.reload();
        }
    });
}
