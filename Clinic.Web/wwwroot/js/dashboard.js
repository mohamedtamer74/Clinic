/* ══════════════════════════════════════════════════════════════════════
   Dashboard page script
   - Loads data from /api/Dashboard (with optional doctor + date range)
   - Renders KPIs, charts, ranked lists and comparison
   Requires: ApexCharts, flatpickr (validated on the page).
══════════════════════════════════════════════════════════════════════ */
(function () {
    "use strict";

    /* ── config ────────────────────────────────────────────────────── */
    const root = document.getElementById('dashboard-root');
    const isDoctor = root && root.dataset.isDoctor === 'true';
    const initialDoctorId = root && root.dataset.doctorId ? parseInt(root.dataset.doctorId, 10) : null;

    const i18n = window.dashboardI18n || {};
    const culture = (root && root.dataset.culture) || 'ar';
    const locale = culture.indexOf('ar') === 0 ? 'ar-EG' : 'en-US';

    const REFRESH_INTERVAL = 10000;

    const statusPalette = getComputedStyle(document.documentElement);
    const STATUS_COLORS = Object.fromEntries(Object.entries({
        1: 'booked', 2: 'cancelled', 3: 'completed', 4: 'noshow',
        5: 'waiting', 6: 'inprogress', 7: 'skipped', 8: 'attendednotseen'
    }).map(([status, name]) => [status, statusPalette.getPropertyValue('--status-' + name).trim() || '#64748b']));

    const RANK_COLORS = ['bg-label-danger', 'bg-label-warning', 'bg-label-primary', 'bg-label-info', 'bg-label-secondary'];
    const EMPTY_TEMPLATE = `<div class="db-empty"><i class="bx bx-bar-chart"></i><p class="mb-0 mt-2">${i18n.noDataInPeriod || ''}</p></div>`;

    const statusLabel = s => (i18n.statuses && i18n.statuses[String(s)]) || String(s);

    /* ── state ─────────────────────────────────────────────────────── */
    let patientsChart = null, revenueChart = null, statusChart = null;
    let rangePicker = null;
    let startDate = '', endDate = '';
    let suppressFilterChange = false;

    let doctorFilter, dateRange, refreshBtn, todayBtn, currentDateLabel, lastUpdated;

    /* ── helpers ───────────────────────────────────────────────────── */
    const fmtInt = v => Number(v || 0).toLocaleString('en-US');

    const fmtMoney = v => Number(v || 0).toLocaleString('en-US', {
        minimumFractionDigits: 2,
        maximumFractionDigits: 2
    });

    const toKey = d => {
        const m = String(d.getMonth() + 1).padStart(2, '0');
        const day = String(d.getDate()).padStart(2, '0');
        return `${d.getFullYear()}-${m}-${day}`;
    };

    const todayKey = () => toKey(new Date());

    const byId = id => document.getElementById(id);

    function initialsOf(name) {
        if (!name) return '—';
        return name.trim().split(/\s+/).slice(0, 2).map(p => p.charAt(0)).join('');
    }

    function formatDate(key) {
        return new Date(key + 'T00:00:00').toLocaleDateString(locale, {
            weekday: 'long', year: 'numeric', month: 'long', day: 'numeric'
        });
    }

    /* ── hero date ─────────────────────────────────────────────────── */
    function renderHeroDate() {
        const el = byId('heroDate');
        if (!el) return;
        el.textContent = new Date().toLocaleDateString(locale, {
            weekday: 'long', year: 'numeric', month: 'long', day: 'numeric'
        });
    }

    /* ── period label ──────────────────────────────────────────────── */
    function updateRangeLabel() {
        if (!currentDateLabel) return;

        if (!startDate) {
            currentDateLabel.textContent = i18n.allPeriods || '';
            return;
        }
        if (startDate === endDate) {
            currentDateLabel.textContent = formatDate(startDate);
            return;
        }
        currentDateLabel.textContent = `${i18n.rangeFrom} ${formatDate(startDate)} ${i18n.rangeTo} ${formatDate(endDate)}`;
    }

    function isLiveRange() {
        return !endDate || endDate === todayKey();
    }

    /* ── comparison helpers ────────────────────────────────────────── */
    function setTrend(el, current, previous) {
        if (!el) return;

        const c = Number(current || 0), p = Number(previous || 0);
        if (c === 0 && p === 0) {
            el.className = 'db-trend bg-label-secondary';
            el.textContent = '—';
            return;
        }

        const diff = c - p;
        const pct = p > 0 ? Math.round((diff / p) * 100) : (c > 0 ? 100 : 0);
        const up = diff >= 0;

        el.className = 'db-trend ' + (up ? 'bg-label-success' : 'bg-label-danger');
        el.innerHTML = `<i class="bx ${up ? 'bx-trending-up' : 'bx-trending-down'}"></i>${Math.abs(pct)}%`;
    }

    function setBar(el, current, previous) {
        if (!el) return;
        const c = Number(current || 0), p = Number(previous || 0);
        const max = Math.max(c, p);
        el.style.width = (max > 0 ? Math.round((c / max) * 100) : 0) + '%';
    }

    /* ── charts ────────────────────────────────────────────────────── */
    function renderPatientsChart(rows) {
        const data = Array.isArray(rows) ? rows : [];
        const container = document.querySelector('#patientsPerHourChart');
        if (!container) return;

        const categories = data.map(d => `${d.hour}:00`);
        const counts = data.map(d => d.count);

        const totalEl = byId('chartPatientsTotal');
        if (totalEl) totalEl.textContent = counts.reduce((a, b) => a + b, 0) + ' ' + i18n.appointmentsUnit;

        if (patientsChart) {
            patientsChart.destroy();
            patientsChart = null;
        }

        if (data.length === 0) {
            container.innerHTML = EMPTY_TEMPLATE;
            return;
        }

        container.innerHTML = '';
        patientsChart = new ApexCharts(container, {
            chart: { height: 290, type: 'area', toolbar: { show: false }, fontFamily: 'inherit' },
            series: [{ name: i18n.appointmentsUnit, data: counts }],
            xaxis: { categories, labels: { style: { colors: '#a1acb8', fontSize: '12px' } } },
            yaxis: { labels: { style: { colors: '#a1acb8', fontSize: '12px' } } },
            grid: { borderColor: 'rgba(161,172,184,.2)', strokeDashArray: 4 },
            colors: ['#696cff'],
            stroke: { curve: 'smooth', width: 3 },
            fill: { type: 'gradient', gradient: { opacityFrom: .45, opacityTo: .05, stops: [0, 90, 100] } },
            dataLabels: { enabled: false },
            markers: { size: 0, hover: { size: 6 } },
            tooltip: { y: { formatter: v => `${v} ${i18n.patientsUnit}` } }
        });
        patientsChart.render();
    }

    function renderRevenueChart(rows) {
        const data = Array.isArray(rows) ? rows : [];
        const container = document.querySelector('#revenuePerHourChart');
        if (!container) return;

        const categories = data.map(d => `${d.hour}:00`);
        const revenues = data.map(d => Number(d.revenue || 0));

        if (revenueChart) {
            revenueChart.destroy();
            revenueChart = null;
        }

        if (data.length === 0) {
            container.innerHTML = EMPTY_TEMPLATE;
            return;
        }

        container.innerHTML = '';
        revenueChart = new ApexCharts(container, {
            chart: { height: 290, type: 'bar', toolbar: { show: false }, fontFamily: 'inherit' },
            series: [{ name: i18n.revenueUnit, data: revenues }],
            xaxis: { categories, labels: { style: { colors: '#a1acb8', fontSize: '12px' } } },
            yaxis: { labels: { style: { colors: '#a1acb8', fontSize: '12px' }, formatter: v => Number(v).toLocaleString('en-US') } },
            grid: { borderColor: 'rgba(161,172,184,.2)', strokeDashArray: 4 },
            colors: ['#71dd37'],
            plotOptions: { bar: { borderRadius: 6, columnWidth: '45%', borderRadiusApplication: 'end' } },
            dataLabels: { enabled: false },
            tooltip: { y: { formatter: v => `${fmtMoney(v)} ${i18n.currency}` } }
        });
        revenueChart.render();
    }

    function renderStatusChart(rows) {
        const data = Array.isArray(rows) ? rows : [];
        const container = document.querySelector('#statusDistributionChart');
        if (!container) return;

        const labels = data.map(d => statusLabel(d.status));
        const counts = data.map(d => d.count);
        const colors = data.map(d => STATUS_COLORS[d.status] || '#696cff');
        const total = counts.reduce((a, b) => a + b, 0);

        if (statusChart) {
            statusChart.destroy();
            statusChart = null;
        }

        if (total <= 0) {
            container.innerHTML = EMPTY_TEMPLATE;
            return;
        }

        container.innerHTML = '';
        statusChart = new ApexCharts(container, {
            chart: { height: 290, type: 'donut', toolbar: { show: false }, fontFamily: 'inherit' },
            series: counts,
            labels,
            colors,
            legend: { show: true, position: 'bottom', fontSize: '13px' },
            dataLabels: { enabled: false },
            stroke: { width: 2 },
            plotOptions: {
                pie: {
                    donut: {
                        size: '68%',
                        labels: {
                            show: true,
                            total: { show: true, label: i18n.total, fontSize: '13px', formatter: () => total }
                        }
                    }
                }
            },
            tooltip: { y: { formatter: v => `${v} ${i18n.casesUnit}` } }
        });
        statusChart.render();
    }

    /* ── ranked lists ──────────────────────────────────────────────── */
    function buildRankedRow(rank, title, badgeClass, badgeText, percent, avatarHtml) {
        return `<div class="db-list-row">
                    <div class="db-rank ${RANK_COLORS[Math.min(rank, RANK_COLORS.length - 1)]}">${rank + 1}</div>
                    ${avatarHtml || ''}
                    <div class="flex-grow-1">
                        <div class="d-flex justify-content-between align-items-center mb-1">
                            <span class="fw-semibold">${title}</span>
                            <span class="badge ${badgeClass}">${badgeText}</span>
                        </div>
                        <div class="progress db-cmp-progress">
                            <div class="progress-bar ${badgeClass.replace('bg-label-', 'bg-')}" style="width:${percent}%"></div>
                        </div>
                    </div>
                </div>`;
    }

    function renderBusiestHours(rows) {
        const container = byId('busiestHoursList');
        if (!container) return;

        const data = (Array.isArray(rows) ? rows : [])
            .filter(r => Number(r.count) > 0)
            .slice(0, 5);

        if (!data.length) {
            container.innerHTML = EMPTY_TEMPLATE;
            return;
        }

        const max = data[0].count;
        container.innerHTML = data.map((r, i) => buildRankedRow(
            i,
            `${r.hour}:00`,
            'bg-label-primary',
            `${r.count} ${i18n.patientsUnit}`,
            max > 0 ? Math.round((r.count / max) * 100) : 0
        )).join('');
    }

    function renderTopDoctors(rows) {
        const container = byId('topDoctorsList');
        const card = byId('topDoctorsCard');
        if (!container) return;

        // Hide the whole card when a specific doctor is selected
        if (card) card.classList.toggle('d-none', !!resolveDoctorId());

        const data = Array.isArray(rows) ? rows : [];
        if (!data.length) {
            container.innerHTML = EMPTY_TEMPLATE;
            return;
        }

        const max = data[0].appointmentsCount || 1;
        container.innerHTML = data.map((d, i) => buildRankedRow(
            i,
            d.doctorName,
            'bg-label-primary',
            `${d.appointmentsCount} ${i18n.bookingsUnit}`,
            max > 0 ? Math.round((d.appointmentsCount / max) * 100) : 0,
            `<div class="avatar avatar-sm flex-shrink-0">
                <span class="avatar-initial rounded-circle bg-label-primary">${initialsOf(d.doctorName)}</span>
            </div>`
        )).join('');
    }

    /* ── apply data ────────────────────────────────────────────────── */
    function applyDashboard(model) {
        if (!model) return;

        /* KPIs */
        byId('kpiTotalPatients').textContent = fmtInt(model.totalPatientsToday);
        byId('kpiCompleted').textContent = fmtInt(model.completedToday);
        byId('kpiWaiting').textContent = fmtInt(model.waitingToday);
        byId('kpiInProgress').textContent = fmtInt(model.inProgressToday);
        byId('kpiNoShow').textContent = fmtInt(model.noShowToday);
        byId('kpiCancelled').textContent = fmtInt(model.cancellationCount);
        if (byId('kpiRevenue')) {
            byId('kpiRevenue').innerHTML = fmtMoney(model.totalRevenueToday) + ` <small class="fs-6 fw-normal">${i18n.currency}</small>`;
            byId('kpiNetRevenue').innerHTML = fmtMoney(model.netRevenueToday) + ` <small class="fs-6 fw-normal">${i18n.currency}</small>`;
            byId('kpiAvgWait').innerHTML = Math.round(model.averageWaitingTimeMinutes || 0) + ` <small class="fs-6 fw-normal">${i18n.minutes}</small>`;
            byId('kpiPaidInvoices').textContent = fmtInt(model.paidInvoicesToday);
        }

        /* Comparison */
        const cmp = model.comparison || {};
        setTrend(byId('trendPatients'), cmp.totalPatientsToday, cmp.totalPatientsYesterday);
        setTrend(byId('trendCompleted'), cmp.completedToday, cmp.completedYesterday);
        setTrend(byId('trendRevenue'), cmp.revenueToday, cmp.revenueYesterday);

        byId('compPatientsToday').textContent = fmtInt(cmp.totalPatientsToday);
        byId('compPatientsYesterday').textContent = fmtInt(cmp.totalPatientsYesterday);
        if (byId('compRevenueToday')) {
            byId('compRevenueToday').textContent = fmtMoney(cmp.revenueToday);
            byId('compRevenueYesterday').textContent = fmtMoney(cmp.revenueYesterday);
        }
        byId('compCompletedToday').textContent = fmtInt(cmp.completedToday);
        byId('compCompletedYesterday').textContent = fmtInt(cmp.completedYesterday);

        setTrend(byId('cmpTrendPatients'), cmp.totalPatientsToday, cmp.totalPatientsYesterday);
        setTrend(byId('cmpTrendRevenue'), cmp.revenueToday, cmp.revenueYesterday);
        setTrend(byId('cmpTrendCompleted'), cmp.completedToday, cmp.completedYesterday);

        setBar(byId('cmpPatientsBar'), cmp.totalPatientsToday, cmp.totalPatientsYesterday);
        setBar(byId('cmpRevenueBar'), cmp.revenueToday, cmp.revenueYesterday);
        setBar(byId('cmpCompletedBar'), cmp.completedToday, cmp.completedYesterday);

        if (byId('finPaid')) {
            /* Financial summary */
            byId('finPaid').textContent = fmtInt(model.paidInvoicesToday);
            byId('finUnpaid').textContent = fmtInt(model.unpaidInvoicesToday);
            byId('finRefunded').textContent = fmtInt(model.refundedInvoicesToday);
            byId('finNet').textContent = Number(model.netRevenueToday || 0).toLocaleString('en-US', { maximumFractionDigits: 0 });
            byId('finTotal').textContent = fmtInt(
                (model.paidInvoicesToday || 0) + (model.unpaidInvoicesToday || 0) + (model.refundedInvoicesToday || 0)
            );
        }

        /* Charts + lists */
        renderPatientsChart(model.hourlyPatients);
        renderRevenueChart(model.hourlyRevenue);
        renderStatusChart(model.statusDistribution);
        renderBusiestHours(model.topBusiestHours);
        renderTopDoctors(model.topDoctors);
    }

    /* ── data loading ──────────────────────────────────────────────── */
    function resolveDoctorId() {
        if (isDoctor) return initialDoctorId;
        if (!doctorFilter || !doctorFilter.value) return null;
        const id = parseInt(doctorFilter.value, 10);
        return isNaN(id) ? null : id;
    }

    async function loadDoctors() {
        if (isDoctor || !doctorFilter) return;

        try {
            const res = await fetch(root.dataset.doctorsUrl);
            if (!res.ok) return;
            const doctors = await res.json();

            suppressFilterChange = true;
            doctors.forEach(doc => {
                const opt = document.createElement('option');
                opt.value = doc.id;
                opt.textContent = doc.name;
                doctorFilter.appendChild(opt);
            });

            if (window.jQuery && jQuery.fn.select2) {
                jQuery(doctorFilter).trigger('change'); // refresh select2 with the new options
            }
            suppressFilterChange = false;
        } catch (err) {
            console.error('loadDoctors failed', err);
        }
    }

    let activeFetchId = 0;
    async function fetchData() {
        const fetchId = ++activeFetchId;
        const params = new URLSearchParams();
        const doctorId = resolveDoctorId();

        if (doctorId) params.set('doctorId', doctorId);
        if (startDate) params.set('startDate', startDate);
        if (endDate) params.set('endDate', endDate);

        try {
            const res = await fetch(root.dataset.dashboardUrl + '?' + params.toString());
            if (!res.ok) return;
            const model = await res.json();
            if (fetchId !== activeFetchId) return; // Stale request, ignore
            applyDashboard(model);

            if (lastUpdated) {
                lastUpdated.textContent = `${i18n.lastUpdated}: ` +
                    new Date().toLocaleTimeString(locale, { hour: '2-digit', minute: '2-digit' });
            }
        } catch (err) {
            console.error('fetchData failed', err);
        }
    }

    /* ── range picker ──────────────────────────────────────────────── */
    function syncRange(dates) {
        if (!dates || dates.length === 0) {
            startDate = '';
            endDate = '';
        } else if (dates.length === 1) {
            startDate = endDate = toKey(dates[0]);
        } else {
            startDate = toKey(dates[0]);
            endDate = toKey(dates[dates.length - 1]);
        }
        updateRangeLabel();
    }

    function initRangePicker() {
        if (!dateRange || !window.flatpickr) return;

        rangePicker = flatpickr(dateRange, {
            mode: 'range',
            dateFormat: 'Y-m-d',
            allowInput: false,
            disableMobile: true,
            appendTo: document.body,
            defaultDate: [new Date(), new Date()],
            onChange: function (selectedDates) {
                if (selectedDates.length === 2 || selectedDates.length === 0) {
                    syncRange(selectedDates);
                    fetchData();
                }
            },
            onClose: function (selectedDates) {
                if (selectedDates.length === 1) {
                    syncRange(selectedDates);
                    fetchData();
                }
            }
        });

        syncRange(rangePicker.selectedDates);
    }

    /* ── init ──────────────────────────────────────────────────────── */
    document.addEventListener('DOMContentLoaded', function () {
        doctorFilter = byId('doctorFilter');
        dateRange = byId('dateRange');
        refreshBtn = byId('refreshBtn');
        todayBtn = byId('todayBtn');
        currentDateLabel = byId('currentDateLabel');
        lastUpdated = byId('lastUpdated');

        initRangePicker();
        renderHeroDate();

        if (doctorFilter && window.jQuery) {
            jQuery(doctorFilter).on('change', function () {
                if (!suppressFilterChange) fetchData();
            });
        }

        if (refreshBtn) refreshBtn.addEventListener('click', fetchData);

        if (todayBtn) {
            todayBtn.addEventListener('click', function () {
                const today = new Date();
                if (rangePicker) {
                    rangePicker.setDate([today, today], false);
                }
                syncRange([today, today]);
                fetchData();
            });
        }

        // initial load
        loadDoctors().then(fetchData);

        // keep the dashboard fresh only while the selected period includes today
        setInterval(function () {
            if (isLiveRange()) fetchData();
        }, REFRESH_INTERVAL);
    });
})();
