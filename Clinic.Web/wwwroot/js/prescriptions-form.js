$(function () {

    // ---- إضافة صف جديد ----
    $('#addItemBtn').on('click', function () {
        var index = $('#itemsBody tr').length;

        var row = '<tr>' +
            '<td>' +
                '<input name="Items[' + index + '].MedicineName" class="form-control form-control-sm" placeholder="' + medicineLabel + '" />' +
            '</td>' +
            '<td>' +
                '<input name="Items[' + index + '].Dosage" class="form-control form-control-sm" placeholder="' + dosageLabel + '" />' +
            '</td>' +
            '<td>' +
                '<input name="Items[' + index + '].Duration" class="form-control form-control-sm" placeholder="' + durationLabel + '" />' +
            '</td>' +
            '<td class="text-center">' +
                '<button type="button" class="btn btn-sm btn-icon btn-label-danger js-remove-row">' +
                    '<i class="bx bx-trash"></i>' +
                '</button>' +
            '</td>' +
        '</tr>';

        $('#itemsBody').append(row);
        reIndex();
    });

    // ---- حذف صف ----
    $(document).on('click', '.js-remove-row', function () {
        $(this).closest('tr').remove();
        reIndex();
    });

    // ---- إعادة ترقيم الـ indexes بعد الحذف ----
    function reIndex() {
        $('#itemsBody tr').each(function (i) {
            $(this).find('input, select, textarea').each(function () {
                var name = $(this).attr('name');
                if (name) {
                    $(this).attr('name', name.replace(/Items\[\d+\]/, 'Items[' + i + ']'));
                }
            });
        });
    }

});
