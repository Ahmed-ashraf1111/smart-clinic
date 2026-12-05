// Draws the appointments chart on the doctor dashboard and keeps it in sync with the stat cards
(function () {
    var canvas = document.getElementById('appointmentsChart');
    if (!canvas || typeof Chart === 'undefined') {
        return;
    }

    var statsRoot = document.getElementById('doctorStatsRoot');
    var chart = null;

    function themeColor(name) {
        return getComputedStyle(document.documentElement).getPropertyValue(name).trim();
    }

    // Reads the chart data from the hidden element, or from the canvas as a fallback
    function readData() {
        var source = document.getElementById('chartData') || canvas;
        return {
            labels: JSON.parse(source.dataset.labels),
            values: JSON.parse(source.dataset.values)
        };
    }

    function drawChart() {
        if (chart) {
            chart.destroy();
        }

        var data = readData();
        var accent = themeColor('--sc-accent-text');
        var muted = themeColor('--sc-text-muted');
        var border = themeColor('--sc-border');

        chart = new Chart(canvas, {
            type: 'bar',
            data: {
                labels: data.labels,
                datasets: [{
                    data: data.values,
                    backgroundColor: accent,
                    borderRadius: 6
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: { display: false }
                },
                scales: {
                    x: {
                        ticks: { color: muted },
                        grid: { display: false }
                    },
                    y: {
                        beginAtZero: true,
                        ticks: { color: muted, precision: 0 },
                        grid: { color: border }
                    }
                }
            }
        });
    }

    // Updates the bars in place after the stat cards are replaced
    function updateChart() {
        if (!chart) {
            return;
        }

        var data = readData();
        chart.data.labels = data.labels;
        chart.data.datasets[0].data = data.values;
        chart.update();
    }

    drawChart();

    // Redraw when the theme changes
    new MutationObserver(drawChart).observe(document.documentElement, {
        attributes: true,
        attributeFilter: ['data-theme']
    });

    // Update the chart when the live refresh swaps the stat cards
    if (statsRoot) {
        new MutationObserver(updateChart).observe(statsRoot, { childList: true });
    }
})();