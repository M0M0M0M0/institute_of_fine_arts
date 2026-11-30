// Timeline of the competition create / edit form (Areas/Staff/Views/Competitions/_MilestoneRows.cshtml). The six fixed
// dates stay where they are; the staff's own milestones are added after a fixed row ("+") or at the end, from the
// <template> with a fresh key (bound through Milestones.Index, so keys need not be consecutive). Once a date is entered,
// an own milestone moves to the place of that date. "Remove" drops a new row, or marks an existing milestone Remove=true
// and greys it out (click again to keep it).
(function () {
    "use strict";
    document.querySelectorAll("[data-milestone-rows]").forEach(function (box) {
        const list = box.querySelector("[data-milestone-list]");
        const template = box.querySelector("[data-milestone-template]");
        let next = 0;

        function dateOf(row) { return row.querySelector("input[type=date]").value; }

        // Adds an empty own milestone after a row (null = at the end)
        function add(after) {
            const holder = document.createElement("div");
            holder.innerHTML = template.innerHTML.replaceAll("__i__", "n" + (next++));
            const row = holder.firstElementChild;
            if (after) { after.after(row); } else { list.append(row); }
            row.querySelector("input:not([type=hidden])").focus();
        }

        // Moves the own milestones that have a date to the place of that date (dates are yyyy-MM-dd, so text compares)
        function place() {
            const fixed = Array.from(list.querySelectorAll("[data-milestone-fixed]")).filter(dateOf);
            if (fixed.length === 0) { return; }
            Array.from(list.querySelectorAll("[data-milestone-row]"))
                .filter(dateOf)
                .sort(function (a, b) { return dateOf(a) < dateOf(b) ? -1 : dateOf(a) > dateOf(b) ? 1 : 0; })
                .forEach(function (row) {
                    const date = dateOf(row);
                    // The last fixed date before it; a date that counts until 23:59:59 comes after the others of its day
                    const before = fixed.filter(function (f) {
                        return f.dataset.endOfDay === "true" ? dateOf(f) < date : dateOf(f) <= date;
                    }).pop();
                    if (!before) { list.insertBefore(row, list.querySelector("[data-milestone-fixed]")); return; }
                    // After the own milestones already placed there with an earlier or the same date
                    let at = before;
                    while (at.nextElementSibling && at.nextElementSibling !== row && at.nextElementSibling.matches("[data-milestone-row]")
                           && dateOf(at.nextElementSibling) && dateOf(at.nextElementSibling) <= date) {
                        at = at.nextElementSibling;
                    }
                    if (at.nextElementSibling !== row) { at.after(row); }
                });
        }

        box.querySelector("[data-milestone-add]").addEventListener("click", function () { add(null); });

        list.addEventListener("change", function (e) {
            if (e.target.matches("input[type=date]")) { place(); }
        });

        list.addEventListener("click", function (e) {
            const insert = e.target.closest("[data-milestone-insert]");
            if (insert) { add(insert.closest("[data-milestone-fixed]")); return; }
            const button = e.target.closest("[data-milestone-remove]");
            if (!button) { return; }
            const row = button.closest("[data-milestone-row]");
            const flag = row.querySelector("[data-milestone-remove-flag]");
            if (!flag) { row.remove(); return; }
            const removed = flag.value !== "true";
            flag.value = removed ? "true" : "false";
            row.classList.toggle("is-removed", removed);
            button.setAttribute("aria-label", removed ? "Keep this milestone" : "Remove this milestone");
            button.querySelector(".bi").className = removed ? "bi bi-arrow-counterclockwise" : "bi bi-x-lg";
        });
    });
})();
