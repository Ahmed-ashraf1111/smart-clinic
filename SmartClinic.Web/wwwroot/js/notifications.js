// Loads the latest notifications for the navbar bell and listens for live ones
(function () {
    var bell = document.getElementById("notifBell");
    if (!bell) {
        return;
    }

    var badge = document.getElementById("notifBadge");
    var list = document.getElementById("notifList");
    var tokenInput = document.querySelector("input[name='__RequestVerificationToken']");

    function render(data) {
        if (data.unreadCount > 0) {
            badge.textContent = data.unreadCount > 9 ? "9+" : data.unreadCount;
            badge.classList.remove("d-none");
        } else {
            badge.classList.add("d-none");
        }

        list.innerHTML = "";

        if (data.items.length === 0) {
            var empty = document.createElement("div");
            empty.className = "sc-notif-empty";
            empty.textContent = (window.scNotif && window.scNotif.empty) || "No notifications yet.";
            list.appendChild(empty);
            return;
        }

        data.items.forEach(function (n) {
            var a = document.createElement("a");
            a.className = "sc-notif-item" + (n.isRead ? "" : " unread");
            a.href = n.link || "#";
            a.dataset.id = n.id;

            var title = document.createElement("div");
            title.className = "sc-notif-title";
            title.textContent = n.title;

            var text = document.createElement("div");
            text.className = "sc-notif-text";
            text.textContent = n.message;

            a.appendChild(title);
            a.appendChild(text);
            list.appendChild(a);
        });
    }

    function load() {
        fetch("/Notifications/Latest", { credentials: "same-origin" })
            .then(function (r) { return r.json(); })
            .then(render)
            .catch(function () { });
    }

    // Mark the notification as read, then follow its link
    list.addEventListener("click", function (e) {
        var item = e.target.closest(".sc-notif-item");
        if (!item || !item.classList.contains("unread")) {
            return;
        }

        e.preventDefault();
        var href = item.getAttribute("href");
        var body = new URLSearchParams();
        body.append("id", item.dataset.id);
        if (tokenInput) {
            body.append("__RequestVerificationToken", tokenInput.value);
        }

        fetch("/Notifications/MarkRead", { method: "POST", body: body, credentials: "same-origin" })
            .finally(function () { window.location.href = href; });
    });
    // On small screens the menu is fixed, so place it right under the bell
    function placeMenu() {
        var menu = bell.parentElement.querySelector(".sc-notif-menu");
        if (!menu || window.innerWidth >= 576) {
            return;
        }
        var bottom = bell.getBoundingClientRect().bottom;
        menu.style.setProperty("top", (bottom + 6) + "px", "important");
    }

    bell.addEventListener("shown.bs.dropdown", placeMenu);
    // Live connection: reload the bell when the server pushes a new notification
    if (window.signalR) {
        var connection = new signalR.HubConnectionBuilder()
            .withUrl("/hubs/notifications")
            .withAutomaticReconnect()
            .build();

        connection.on("ReceiveNotification", function () {
            load();
        });

        connection.start().catch(function () { });
    }

    load();
})();