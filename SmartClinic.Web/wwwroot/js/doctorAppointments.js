(function () {
    var root = document.getElementById('appointmentListRoot');
    if (!root || !window.signalR) {
        return;
    }

    var listUrl = root.dataset.listUrl;
    var requestCounter = 0;

    // Creates tooltips for the buttons inside the list after it is replaced
    function initTooltips() {
        if (!window.bootstrap) {
            return;
        }
        root.querySelectorAll('[data-bs-toggle="tooltip"]').forEach(function (el) {
            bootstrap.Tooltip.getOrCreateInstance(el);
        });
    }

    // Loads the list from the server and swaps it in place
    function reloadList() {
        var currentRequest = ++requestCounter;

        fetch(listUrl, { headers: { 'X-Requested-With': 'XMLHttpRequest' } })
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

    // A new booking or a patient cancellation sends a notification signal
    connection.on('ReceiveNotification', function () {
        reloadList();
    });

    connection.onreconnected(reloadList);
    connection.start().catch(function () { });
}());