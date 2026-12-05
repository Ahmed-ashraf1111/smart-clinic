// Animated counters on the home page
(function () {
    var counters = document.querySelectorAll(".hm-count");

    function animate(el) {
        var target = parseInt(el.getAttribute("data-target"), 10) || 0;
        var duration = 1400;
        var start = null;

        function step(time) {
            if (start === null) start = time;
            var progress = Math.min((time - start) / duration, 1);
            // Ease out so the number slows down near the end
            var eased = 1 - Math.pow(1 - progress, 3);
            el.textContent = Math.round(target * eased);
            if (progress < 1) requestAnimationFrame(step);
        }

        requestAnimationFrame(step);
    }

    // Start counting when the numbers become visible
    var observer = new IntersectionObserver(function (entries) {
        entries.forEach(function (entry) {
            if (entry.isIntersecting) {
                animate(entry.target);
                observer.unobserve(entry.target);
            }
        });
    });

    counters.forEach(function (el) { observer.observe(el); });
})();