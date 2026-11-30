// Jury of the competition create / edit form (Areas/Staff/Views/Competitions/_JuryCriteria.cshtml). The chair is one of the
// judges: the "Chair" radio of a teacher who is not ticked is locked, unticking a teacher clears their chair, and a single
// judge is the chair. Without JavaScript the radios stay usable and CompetitionService refuses a chair off the jury.
(function () {
    "use strict";
    document.querySelectorAll("[data-jury]").forEach(function (table) {
        const rows = Array.from(table.querySelectorAll("[data-jury-row]")).map(function (row) {
            return { on: row.querySelector("input[name=JudgeIds]"), chair: row.querySelector("input[name=ChairId]") };
        });

        function refresh() {
            rows.forEach(function (r) {
                r.chair.disabled = !r.on.checked;
                if (!r.on.checked) { r.chair.checked = false; }
            });
            const jury = rows.filter(function (r) { return r.on.checked; });
            if (jury.length === 1) { jury[0].chair.checked = true; }
        }

        table.addEventListener("change", function (e) {
            if (e.target.matches("input[name=JudgeIds]")) { refresh(); }
        });
        refresh();
    });
})();
