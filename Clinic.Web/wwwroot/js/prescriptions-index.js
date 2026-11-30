var prescriptionsIndex = (function () {
    'use strict';

    var datatable;

    function loadDoctors(getDoctorsUrl) {
        var $filterDoctor = $('#filterDoctor');
        if (!$filterDoctor.length) return;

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

    function getCustomData() {
        return {
            filterDoctorId: $('#filterDoctor').val() || 0,
            filterFromDate: $('#filterFromDate').val() || '',
            filterToDate: $('#filterToDate').val() || ''
        };
    }

    function init(options) {
        var $dataDiv = $('#create-button-data');
        
        loadDoctors(options.getDoctorsUrl);

        // Initialize select2
        applySelect2();

        // Initialize flatpickr
        var flatpickrOptions = {
            dateFormat: 'Y-m-d',
            locale: typeof isRTL !== 'undefined' && isRTL ? 'ar' : 'en',
            onChange: function() {
                if (datatable) {
                    datatable.ajax.reload();
                }
            }
        };
        flatpickr('#filterFromDate', flatpickrOptions);
        flatpickr('#filterToDate', flatpickrOptions);

        datatable = ServerDataTable.init({
            tableSelector: '#prescriptionsTable',
            listUrl: $('#prescriptionsTable').data('list-url'),
            defaultOrder: $('#prescriptionsTable').data('default-order'),
            antiForgeryToken: $('#prescriptionsAntiforgeryToken').val(),
            tableTitle: $dataDiv.data('address'),
            createButton: {
                mode: $dataDiv.data('mode'),
                title: $dataDiv.data('title'),
                url: $dataDiv.data('url'),
                label: $dataDiv.data('label')
            },
            customDataFn: getCustomData,
            errorMessage: options.errorMessage
        });

        // Filter change events
        $('#filterDoctor').on('change', function () {
            if (datatable) {
                datatable.ajax.reload();
            }
        });
    }

    return {
        init: init
    };
})();

$(function () {
    // This is kept for backward compatibility with the existing script block in the view
});
