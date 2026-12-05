(function () {
    var root = document.getElementById('appointmentTabsRoot');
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

    // Loads the tabs and cards from the server and swaps them in place
    function reloadList() {
        var currentRequest = ++requestCounter;

        // Remember which tab the patient is looking at
        var activeTab = root.querySelector('#apptTabs .nav-link.active');
        var activeTabId = activeTab ? activeTab.id : null;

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

                // Show the same tab again after the swap
                if (activeTabId && window.bootstrap) {
                    var tabButton = root.querySelector('#' + activeTabId);
                    if (tabButton) {
                        bootstrap.Tab.getOrCreateInstance(tabButton).show();
                    }
                }

                initTooltips();
            })
            .catch(function () { });
    }

    var connection = new signalR.HubConnectionBuilder()
        .withUrl('/hubs/notifications')
        .withAutomaticReconnect()
        .build();

    // The doctor's confirm, reject and complete send a notification signal to the patient
    connection.on('ReceiveNotification', function () {
        reloadList();
    });

    connection.onreconnected(reloadList);
    connection.start().catch(function () { });
}());