// Refreshes the stat cards on the doctor dashboard when a notification arrives
(function () {
    var root = document.getElementById('doctorStatsRoot');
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

    connection.on('ReceiveNotification', function () {
        reloadStats();
    });

    connection.onreconnected(reloadStats);
    connection.start().catch(function () { });

    // Safety net: the doctor's own confirm, complete and reject actions send no notification to the doctor
    setInterval(reloadStats, 30000);
})();