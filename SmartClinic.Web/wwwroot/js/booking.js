(function () {
    var root = document.getElementById('bookingRoot');
    if (!root) {
        return;
    }

    var doctorId = root.dataset.doctorId;
    var maxDays = parseInt(root.dataset.maxDays, 10);
    var slotsUrl = root.dataset.slotsUrl;
    var workingDays = root.dataset.workingDays
        .split(',')
        .filter(function (x) { return x !== ''; })
        .map(Number);

    var dayStrip = document.getElementById('dayStrip');
    var slotList = document.getElementById('slotList');
    var slotHint = document.getElementById('slotHint');
    var confirmButton = document.getElementById('confirmBooking');
    var selectedDate = document.getElementById('SelectedDate');
    var selectedScheduleId = document.getElementById('SelectedScheduleId');
    var selectedStartTime = document.getElementById('SelectedStartTime');

    var lang = document.documentElement.lang || 'en';
    var requestCounter = 0;

    // Formats a local date as yyyy-MM-dd (toISOString would shift the day by the time zone)
    function formatDate(date) {
        var month = String(date.getMonth() + 1).padStart(2, '0');
        var day = String(date.getDate()).padStart(2, '0');
        return date.getFullYear() + '-' + month + '-' + day;
    }

    function clearSelection() {
        selectedDate.value = '';
        selectedScheduleId.value = '';
        selectedStartTime.value = '';
        confirmButton.disabled = true;
    }

    function enableConfirm() {
        confirmButton.disabled = false;

        // The tooltip only makes sense while the button is disabled
        var wrapper = confirmButton.parentElement;
        if (window.bootstrap && wrapper) {
            var tip = bootstrap.Tooltip.getInstance(wrapper);
            if (tip) {
                tip.dispose();
            }
        }
    }

    function buildDays() {
        var today = new Date();
        today.setHours(0, 0, 0, 0);

        for (var i = 0; i <= maxDays; i++) {
            var date = new Date(today);
            date.setDate(today.getDate() + i);

            var button = document.createElement('button');
            button.type = 'button';
            button.className = 'sc-day';
            button.dataset.date = formatDate(date);
            button.disabled = workingDays.indexOf(date.getDay()) === -1;

            var name = document.createElement('span');
            name.className = 'sc-day-name';
            name.textContent = date.toLocaleDateString(lang, { weekday: 'short' });

            var num = document.createElement('span');
            num.className = 'sc-day-num';
            num.textContent = date.getDate();

            button.appendChild(name);
            button.appendChild(num);
            button.addEventListener('click', function () {
                selectDay(this);
            });

            dayStrip.appendChild(button);
        }
    }

    function selectDay(button) {
        var active = dayStrip.querySelector('.sc-day.active');
        if (active) {
            active.classList.remove('active');
        }
        button.classList.add('active');

        clearSelection();
        loadSlots(button.dataset.date);
    }

    function loadSlots(date) {
        var currentRequest = ++requestCounter;
        slotList.innerHTML = '';
        slotHint.textContent = (window.scBooking && window.scBooking.loading) || 'Loading...';

        fetch(slotsUrl + '?doctorId=' + doctorId + '&date=' + date)
            .then(function (response) {
                if (!response.ok) {
                    throw new Error('Request failed');
                }
                return response.json();
            })
            .then(function (slots) {
                // Ignore an old response if the patient already picked another day
                if (currentRequest !== requestCounter) {
                    return;
                }
                renderSlots(slots, date);
            })
            .catch(function () {
                if (currentRequest !== requestCounter) {
                    return;
                }
                slotHint.textContent = (window.scBooking && window.scBooking.loadFailed) || 'Could not load the times. Try again.';
            });
    }

    function renderSlots(slots, date) {
        slotList.innerHTML = '';

        if (slots.length === 0) {
            slotHint.textContent = (window.scBooking && window.scBooking.noTimes) || 'No free times on this day.';
            return;
        }

        slotHint.textContent = '';

        slots.forEach(function (slot) {
            var button = document.createElement('button');
            button.type = 'button';
            button.className = 'sc-slot';
            button.textContent = slot.startTime.substring(0, 5);
            button.addEventListener('click', function () {
                var active = slotList.querySelector('.sc-slot.active');
                if (active) {
                    active.classList.remove('active');
                }
                button.classList.add('active');

                selectedDate.value = date;
                selectedScheduleId.value = slot.scheduleId;
                selectedStartTime.value = slot.startTime;
                enableConfirm();
            });
            slotList.appendChild(button);
        });
    }
    // Live connection: reload the visible slots when this doctor's times change
    function startLiveConnection() {
        if (!window.signalR) {
            return;
        }

        var connection = new signalR.HubConnectionBuilder()
            .withUrl('/hubs/notifications')
            .withAutomaticReconnect()
            .build();

        connection.on('SlotsChanged', function (changedDoctorId) {
            if (String(changedDoctorId) !== String(doctorId)) {
                return;
            }

            var active = dayStrip.querySelector('.sc-day.active');
            if (!active) {
                return;
            }

            // Keep the chosen time only if it is still free after the reload
            selectDay(active);
        });

        // Join the doctor's group again after every reconnect
        function joinGroup() {
            connection.invoke('JoinDoctor', parseInt(doctorId, 10)).catch(function () { });
        }

        connection.onreconnected(joinGroup);
        connection.start().then(joinGroup).catch(function () { });
    }

    startLiveConnection();
    buildDays();
}());