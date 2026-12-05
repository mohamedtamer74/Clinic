const platformChart = document.getElementById('platform-request-chart');
if (platformChart && typeof ApexCharts !== 'undefined') {
    const points = JSON.parse(platformChart.dataset.points);
    new ApexCharts(platformChart, {
        chart: { type: 'bar', height: 280, toolbar: { show: false } },
        series: [
            { name: platformChart.dataset.submitted, data: points.map(point => point.submitted) },
            { name: platformChart.dataset.approved, data: points.map(point => point.approved) }
        ],
        colors: ['#7367f0', '#28c76f'],
        xaxis: { categories: points.map(point => point.label) },
        yaxis: { min: 0, decimalsInFloat: 0 },
        plotOptions: { bar: { borderRadius: 3, columnWidth: '55%' } },
        dataLabels: { enabled: false }
    }).render();
}
