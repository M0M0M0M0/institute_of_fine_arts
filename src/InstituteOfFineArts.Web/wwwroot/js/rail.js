// Institute of Fine Arts – collapsing the navy rail of the working screens to its icons (large screens).
// Loaded in <head>: the saved choice is applied before the first paint. The choice is kept in localStorage.
(function () {
    "use strict";
    const KEY = "ifa.rail";
    const root = document.documentElement;
    function saved() { try { return localStorage.getItem(KEY) === "collapsed"; } catch { return false; } }
    function save(on) { try { localStorage.setItem(KEY, on ? "collapsed" : "open"); } catch { /* private window: this page only */ } }

    function show(on) {
        root.classList.toggle("rail-collapsed", on);
        const button = document.querySelector("[data-rail-collapse]");
        if (button) {
            const label = on ? "Expand menu" : "Collapse menu";
            button.setAttribute("aria-expanded", String(!on));
            button.setAttribute("aria-label", label);
            button.title = label;
        }
        // Without its text, a link shows its name on hover
        document.querySelectorAll(".rail-nav a").forEach(function (link) {
            if (on) { link.title = link.textContent.trim(); } else { link.removeAttribute("title"); }
        });
    }

    root.classList.toggle("rail-collapsed", saved());
    document.addEventListener("DOMContentLoaded", function () {
        show(saved());
        document.querySelector("[data-rail-collapse]")?.addEventListener("click", function () {
            const on = !root.classList.contains("rail-collapsed");
            save(on);
            show(on);
        });
    });
})();
