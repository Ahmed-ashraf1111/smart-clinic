(function () {
    var root = document.getElementById('dashboardStatsRoot');
    if (!root || !window.signalR) {
        return;
    }

    var statsUrl = root.dataset.listUrl;
    var requestCounter = 0;

    // Creates tooltips for the cards after the stats are replaced
    function initTooltips() {
        if (!window.bootstrap) {
            return;
        }
        root.querySelectorAll('[data-bs-toggle="tooltip"]').forEach(function (el) {
            bootstrap.Tooltip.getOrCreateInstance(el);
        });
    }

    // Loads the stat cards from the server and swaps them in place
    function reloadStats() {
        var currentRequest = ++requestCounter;

        fetch(statsUrl, { headers: { 'X-Requested-With': 'XMLHttpRequest' } })
            .then(function (response) {
                if (!response.ok) {
                    throw new Error('Request failed');
                }
                return response.text();
            })
            .then(function (html) {
                // Ignore an old response if a newer request was started
                if (currentRequest !== requestCounter) {
                    return;
                }
                root.innerHTML = html;
                initTooltips();
            })
            .catch(function () { });
    }

    var connection = new signalR.HubConnectionBuilder()
        .withUrl('/hubs/notifications')
        .withAutomaticReconnect()
        .build();

    // Any notification sent to the admin may change the numbers
    connection.on('ReceiveNotification', function () {
        reloadStats();
    });

    connection.onreconnected(reloadStats);
    connection.start().catch(function () { });

    // Safety net: appointment changes do not notify the admin, so refresh every 30 seconds
    setInterval(reloadStats, 30000);
}());