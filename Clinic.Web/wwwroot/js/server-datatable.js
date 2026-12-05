var ServerDataTable = (function () {
    'use strict';

    function parseDefaultOrder(value) {
        if (value === 'server') return [];
        if (!value) return [[0, 'asc']];

        var parts = value.split(',');
        var column = parseInt(parts[0], 10);
        var direction = (parts[1] || 'asc').toLowerCase() === 'desc' ? 'desc' : 'asc';

        return [[isNaN(column) ? 0 : column, direction]];
    }

    function buildColumns($table) {
        var columns = [];

        $table.find('thead th').each(function () {
            var $th = $(this);
            columns.push({
                data: null,
                name: $th.data('name') || '',
                orderable: !$th.hasClass('js-no-sort'),
                searchable: !$th.hasClass('js-no-search'),
                defaultContent: ''
            });
        });

        return columns;
    }

    function parseRowsHtml(rows) {
        if (!rows.length) return [];

        // Parse the response once, without creating jQuery objects for every row and cell.
        var body = document.createElement('tbody');
        body.innerHTML = rows.join('');
        var tableRows = body.rows;
        var data = new Array(tableRows.length);

        for (var rowIndex = 0; rowIndex < tableRows.length; rowIndex++) {
            var cells = tableRows[rowIndex].cells;
            var values = new Array(cells.length);
            for (var columnIndex = 0; columnIndex < cells.length; columnIndex++) {
                values[columnIndex] = cells[columnIndex].innerHTML;
            }
            data[rowIndex] = values;
        }

        return data;
    }

    function formatExportCell(inner) {
        try {
            if (!inner || typeof inner !== 'string' || inner.trim().length === 0)
                return '';

            var parser = new DOMParser();
            var doc = parser.parseFromString(inner, 'text/html');
            var userNameElements = doc.querySelectorAll('.user-name');

            if (userNameElements.length > 0) {
                return Array.from(userNameElements).map(function (el) {
                    return (
                        el.querySelector('.fw-medium')?.textContent ||
                        el.querySelector('.d-block')?.textContent ||
                        el.textContent
                    ).trim();
                }).join(' ');
            }

            return (doc.body.textContent || doc.body.innerText || '').trim();
        } catch (e) {
            console.error('Error parsing export cell:', e);
            return inner ?? '';
        }
    }

    function buildExportButtons(exportAction) {
        var exportLabel = typeof localization !== 'undefined' ? localization.Export : 'Export';

        return ['print', 'excel'].map(function (type) {
            var icons = { print: 'bx-printer', excel: 'bxs-file-export' };
            var labels = { print: 'Print', excel: 'Excel' };
            var button = {
                extend: type,
                action: function (event, table, node, config, done) {
                    exportAction.call(this, type, event, table, node, config, done);
                },
                text: '<span class="d-flex align-items-center"><i class="icon-base bx ' + icons[type] + ' me-1"></i>' + labels[type] + '</span>',
                className: 'dropdown-item',
                exportOptions: {
                    columns: ':not(.js-no-export)',
                    format: {
                        body: function (html) {
                            var text = formatExportCell(html);
                            return type === 'print'
                                ? text.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;')
                                : text;
                        }
                    }
                }
            };

            if (type === 'print' && typeof config !== 'undefined') {
                button.customize = function (win) {
                    win.document.body.style.color = config.colors.headingColor;
                    win.document.body.style.borderColor = config.colors.borderColor;
                    win.document.body.style.backgroundColor = config.colors.bodyBg;
                    var table = win.document.body.querySelector('table');
                    table.classList.add('compact');
                    table.style.color = 'inherit';
                    table.style.borderColor = 'inherit';
                    table.style.backgroundColor = 'inherit';
                };
            }

            return button;
        });
    }

    function applyLayoutStyles(tableSelector) {
        var wrapperSelector = tableSelector + '_wrapper';

        setTimeout(function () {
            var elementsToModify = [
                { selector: wrapperSelector, classToAdd: 'p-2' },
                { selector: '.dt-buttons .btn', classToRemove: 'btn-secondary' },
                { selector: '.dt-search .form-control', classToRemove: 'form-control-sm', classToAdd: 'ms-4' },
                { selector: '.dt-length .form-select', classToRemove: 'form-select-sm' },
                { selector: '.dt-layout-table', classToRemove: 'row mt-2' },
                { selector: '.dt-layout-end', classToAdd: 'mt-0' },
                { selector: '.dt-layout-end .dt-search', classToAdd: 'mt-0 mt-md-6' },
                { selector: '.dt-layout-start', classToAdd: 'mt-0' },
                { selector: '.dt-layout-end .dt-buttons', classToAdd: 'mb-0' }
            ];

            elementsToModify.forEach(function (item) {
                var $el = $(item.selector);
                if (item.classToRemove) $el.removeClass(item.classToRemove);
                if (item.classToAdd) $el.addClass(item.classToAdd);
            });
        }, 100);
    }

    function buildLayout(tableTitle, createButton, tableSelector, exportAction) {
        var layout = {
            top2Start: {
                rowClass: 'row card-header flex-column flex-md-row pb-0',
                features: []
            },
            top2End: {
                features: []
            }
        };

        if (tableTitle) {
            var title = document.createElement('h5');
            title.classList.add('card-title', 'mb-0', 'text-md-start', 'text-center', 'text-primary');
            title.innerHTML = tableTitle;
            layout.top2Start.features.push(title);
        }

        var exportLabel = typeof localization !== 'undefined' ? localization.Export : 'Export';
        var topButtons = [{
            extend: 'collection',
            className: 'btn btn-label-primary dropdown-toggle me-4',
            text: '<span class="d-flex align-items-center gap-2">' +
                '<i class="icon-base bx bx-export me-sm-1"></i>' +
                '<span class="d-none d-sm-inline-block">' + exportLabel + '</span>' +
                '</span>',
            buttons: buildExportButtons(exportAction)
        }];

        if (createButton && !$(tableSelector).hasClass('js-hide-create')) {
            topButtons.push({
                text: '<span class="d-flex align-items-center gap-2 js-create-action"' +
                    ' data-mode="' + createButton.mode + '"' +
                    ' data-title="' + createButton.title + '"' +
                    ' data-url="' + createButton.url + '">' +
                    '<i class="icon-base bx bx-plus icon-sm"></i>' +
                    '<span class="d-none d-sm-inline-block">' + createButton.label + '</span>' +
                    '</span>',
                className: 'btn create-new btn-primary'
            });
        }

        layout.top2End.features.push({ buttons: topButtons });

        return layout;
    }

    function init(options) {
        var $table = $(options.tableSelector);
        if (!$table.length || $.fn.DataTable.isDataTable($table)) return null;

        var columns = buildColumns($table);
        var columnCount = columns.length;
        var dataColumns = Array.from({ length: columnCount }, function (_, index) {
            return {
                data: index,
                name: columns[index].name,
                orderable: columns[index].orderable,
                searchable: columns[index].searchable,
                render: function (data) {
                    return data ?? '';
                }
            };
        });

        var columnDefs = [];
        $table.find('thead th').each(function (index) {
            var $th = $(this);
            var def = { targets: index };

            if ($th.hasClass('js-no-sort')) def.orderable = false;
            if ($th.hasClass('js-no-export')) def.className = (def.className || '') + ' js-no-export';

            columnDefs.push(def);
        });

        var listUrl = options.listUrl || $table.data('list-url');
        var defaultOrder = parseDefaultOrder(options.defaultOrder || $table.data('default-order'));
        var antiForgeryToken = options.antiForgeryToken || '';
        var customDataFn = options.customDataFn || function () { return {}; };

        var datatable;
        var api;
        var selectedLength = 10;
        var virtualMode = false;
        var switchPending = false;
        var switching = false;
        var switchTimer;

        function pageLengthControl(settings) {
            var container = document.createElement('div');
            container.className = 'dt-length server-table-length';
            var select = document.createElement('select');
            select.className = 'form-select';
            select.id = $table.attr('id') + '_length';
            select.setAttribute('aria-controls', $table.attr('id'));
            (options.pagedOnly ? [10, 50, 100] : [10, 50, 100, -1]).forEach(function (length) {
                select.add(new Option(length === -1 ? 'All' : length, length));
            });
            select.value = selectedLength;
            select.addEventListener('change', function () {
                datatable.page.len(Number(select.value)).draw();
            });
            var label = document.createElement('label');
            label.htmlFor = select.id;
            var parts = settings.oLanguage.sLengthMenu.split('_MENU_');
            label.append(document.createTextNode(parts[0]), select, document.createTextNode(parts[1] || ''));
            container.appendChild(label);
            return container;
        }

        function exportAction(type, event, table, node, config, done) {
            var context = this;
            var action = $.fn.dataTable.ext.buttons[type === 'excel' ? 'excelHtml5' : 'print'].action;
            if (!virtualMode) {
                return action.call(context, event, table, node, config, done);
            }

            // Scroller only retains a window of records. Fetch all matching rows for an explicit export.
            var request = $.extend(true, {}, table.ajax.params(), { start: 0, length: -1 });
            $.ajax({
                url: listUrl,
                type: 'POST',
                data: request,
                success: function (json) {
                    try {
                        var rows = parseRowsHtml(json.data || []);
                        var indexes = table.columns(config.exportOptions.columns).indexes().toArray();
                        var exportConfig = $.extend(true, {}, config);
                        exportConfig.exportOptions.customizeData = function (data) {
                            data.body = rows.map(function (row, rowIndex) {
                                return indexes.map(function (index) {
                                    return config.exportOptions.format.body(row[index], rowIndex, index);
                                });
                            });
                        };
                        action.call(context, event, table, node, exportConfig, done);
                    } catch (error) {
                        if (done) done();
                        if (typeof showErrorNotyf === 'function') showErrorNotyf(options.errorMessage);
                        console.error('Error exporting table:', error);
                    }
                },
                error: function () {
                    if (done) done();
                    if (typeof showErrorNotyf === 'function') showErrorNotyf(options.errorMessage);
                }
            });
        }

        function createTable(state) {
            var layout = buildLayout(options.tableTitle, options.createButton, options.tableSelector, exportAction);
            layout.topStart = pageLengthControl;
            layout.bottomEnd = virtualMode ? null : 'paging';
            $table.toggleClass('dt-virtual-table', virtualMode);
            datatable = $table.DataTable({
                processing: true,
                serverSide: true,
                lengthMenu: [[10, 50, 100, -1], [10, 50, 100, 'All']],
                pageLength: virtualMode ? 50 : selectedLength,
                search: { search: options.initialSearch || "" },
                lengthChange: false,
                deferRender: true,
                autoWidth: !virtualMode && options.autoWidth !== false,
                scrollX: options.scrollX !== false,
                scrollY: virtualMode ? 480 : '',
                scrollCollapse: virtualMode,
                scroller: virtualMode ? { rowHeight: 80, displayBuffer: 5, serverWait: 100 } : false,
                order: state ? state.order : defaultOrder,
                search: { search: state ? state.search : '' },
                preDrawCallback: function () { return !switchPending; },
                language: {
                    url: options.languageUrl || (typeof isRTL !== 'undefined' && isRTL ? '/lib/datatable/ar.json' : '')
                },
                ajax: {
                    url: listUrl,
                    type: 'POST',
                    data: function (d) {
                        d.__RequestVerificationToken = antiForgeryToken;
                        var customData = customDataFn();
                        $.extend(d, customData);
                        return d;
                    },
                    dataSrc: function (json) {
                        return parseRowsHtml(json.data || []);
                    },
                    error: function (xhr, status) {
                        if (status === 'abort') return;
                        if (typeof showErrorNotyf === 'function') {
                            showErrorNotyf(options.errorMessage);
                        }
                    }
                },
                columns: dataColumns,
                columnDefs: columnDefs,
                layout: layout
            });

            // Preserve the API held by index-page filters when changing display modes.
            if (api) api.context = datatable.context;
            else api = datatable;
            applyLayoutStyles(options.tableSelector);
        }

        $table.on('length.dt.serverVirtual', function (event, settings, length) {
            if (switching) return;
            selectedLength = length;
            var needsVirtual = length === -1;
            if (needsVirtual === virtualMode) return;
            switchPending = true;
            clearTimeout(switchTimer);
            switchTimer = setTimeout(function () {
                var state = { order: datatable.order(), search: datatable.search() };
                var xhr = datatable.settings()[0].jqXHR;
                if (xhr && xhr.readyState !== 4) xhr.abort();
                switching = true;
                datatable.destroy();
                $table.find('tbody').empty();
                virtualMode = selectedLength === -1;
                switchPending = false;
                createTable(state);
                switching = false;
            }, 0);
        });

        $table.on('destroy.dt.serverVirtual', function () {
            if (switching) return;
            clearTimeout(switchTimer);
            $table.off('.serverVirtual');
        });

        createTable();
        return api;
    }

    return {
        init: init
    };
})();
