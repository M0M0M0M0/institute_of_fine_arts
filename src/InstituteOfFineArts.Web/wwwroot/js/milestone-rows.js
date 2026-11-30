// Timeline rows of the competition create / edit form (Areas/Staff/Views/Competitions/_MilestoneRows.cshtml).
// "Add milestone" copies the <template> with a fresh key (bound through Milestones.Index, so keys need not be
// consecutive) and offers the first type not used yet. Types other than OTHER are used once: the other rows cannot choose
// them, and their title is replaced by what the system does on that day. "Remove" drops a new row, or marks an existing
// milestone Remove=true and greys it out (click again to keep it).
(function () {
    "use strict";
    const OTHER = "OTHER";
    document.querySelectorAll("[data-milestone-rows]").forEach(function (box) {
        const list = box.querySelector("[data-milestone-list]");
        const template = box.querySelector("[data-milestone-template]");
        let next = 0;

        // Rows that count: not marked as removed
        function kept() {
            return Array.from(list.querySelectorAll("[data-milestone-row]")).filter(function (r) { return !r.classList.contains("is-removed"); });
        }

        // Shows the title (OTHER) or the effect (other types) of every row and disables the types already used
        function refresh() {
            const rows = kept();
            const used = rows.map(function (r) { return r.querySelector("[data-milestone-type]").value; });
            list.querySelectorAll("[data-milestone-row]").forEach(function (row) {
                const select = row.querySelector("[data-milestone-type]");
                const other = select.value === OTHER;
                const effect = row.querySelector("[data-milestone-effect]");
                row.querySelector("[data-milestone-title]").hidden = !other;
                effect.hidden = other;
                effect.textContent = select.selectedOptions[0].dataset.effect || "";
                Array.from(select.options).forEach(function (o) {
                    o.disabled = o.value !== OTHER && o.value !== select.value && used.includes(o.value);
                });
            });
        }

        box.querySelector("[data-milestone-add]").addEventListener("click", function () {
            const key = "n" + (next++);
            const used = kept().map(function (r) { return r.querySelector("[data-milestone-type]").value; });
            list.insertAdjacentHTML("beforeend", template.innerHTML.replaceAll("__i__", key));
            const select = list.lastElementChild.querySelector("[data-milestone-type]");
            const free = Array.from(select.options).find(function (o) { return o.value === OTHER || !used.includes(o.value); });
            select.value = free.value;
            refresh();
            select.focus();
        });

        list.addEventListener("change", function (e) {
            if (e.target.closest("[data-milestone-type]")) { refresh(); }
        });

        list.addEventListener("click", function (e) {
            const button = e.target.closest("[data-milestone-remove]");
            if (!button) { return; }
            const row = button.closest("[data-milestone-row]");
            const flag = row.querySelector("[data-milestone-remove-flag]");
            if (!flag) { row.remove(); refresh(); return; }
            const removed = flag.value !== "true";
            flag.value = removed ? "true" : "false";
            row.classList.toggle("is-removed", removed);
            button.setAttribute("aria-label", removed ? "Keep this milestone" : "Remove this milestone");
            button.querySelector(".bi").className = removed ? "bi bi-arrow-counterclockwise" : "bi bi-x-lg";
            refresh();
        });

        refresh();
    });
})();
