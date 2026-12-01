// Timeline of the competition create / edit form (Areas/Staff/Views/Competitions/_MilestoneRows.cshtml). The six fixed
// dates stay where they are; the staff's own milestones are added after a fixed row ("+") or at the end, from the
// <template> with a fresh key (bound through Milestones.Index, so keys need not be consecutive). Once a date is entered,
// an own milestone moves to the place of that date. It can be dragged by its handle (mouse, finger) or moved with the arrow
// keys: it stays where it was put; a date that does not fit there turns red with the days that do, and the form cannot be
// saved until it is corrected (the server checks too). "Remove" drops a new row, or marks an existing milestone Remove=true
// and greys it out (click again to keep it). The calendar only offers the days the server accepts: tomorrow at the earliest
// and, for a fixed date, not before the fixed date above it.
(function () {
    "use strict";
    document.querySelectorAll("[data-milestone-rows]").forEach(function (box) {
        const list = box.querySelector("[data-milestone-list]");
        const template = box.querySelector("[data-milestone-template]");
        let next = 0;

        function dateOf(row) { return row.querySelector("input[type=date]").value; }

        // The day after a yyyy-MM-dd date
        function dayAfter(date) {
            const d = new Date(date + "T00:00:00Z");
            d.setUTCDate(d.getUTCDate() + 1);
            return d.toISOString().slice(0, 10);
        }

        // First day that can be chosen for a date field; a fixed date comes after one that counts until 23:59:59, otherwise
        // on the same day or later
        function earliest(input) {
            let min = box.dataset.earliest;
            const row = input.closest("[data-milestone-fixed]");
            if (row) {
                const fixed = Array.from(list.querySelectorAll("[data-milestone-fixed]"));
                const previous = fixed[fixed.indexOf(row) - 1];
                const date = previous && dateOf(previous);
                if (date) {
                    const after = previous.dataset.endOfDay === "true" ? dayAfter(date) : date;
                    if (after > min) { min = after; }
                }
            }
            return min;
        }

        // Adds an empty own milestone after a row (null = at the end)
        function add(after) {
            const holder = document.createElement("div");
            holder.innerHTML = template.innerHTML.replaceAll("__i__", "n" + (next++));
            const row = holder.firstElementChild;
            if (after) { after.after(row); } else { list.append(row); }
            row.querySelector("input:not([type=hidden])").focus();
        }

        function isMoved(row) { return row.querySelector("[data-milestone-place]").value !== ""; }
        function isRemoved(row) { return row.classList.contains("is-removed"); }
        function dayBefore(date) {
            const d = new Date(date + "T00:00:00Z");
            d.setUTCDate(d.getUTCDate() - 1);
            return d.toISOString().slice(0, 10);
        }
        function shown(date) {
            return new Date(date + "T00:00:00Z").toLocaleDateString("en-GB", { day: "2-digit", month: "short", year: "numeric", timeZone: "UTC" });
        }

        // First and last day that fit where a row is ("" = no limit)
        function limits(row) {
            let low = "", high = "", above = true;
            Array.from(list.children).forEach(function (other) {
                if (other === row) { above = false; return; }
                const date = dateOf(other);
                if (!date) { return; }
                const fixed = other.matches("[data-milestone-fixed]");
                // Own milestones still at a wrong place do not limit the others
                if (!fixed && (isMoved(other) || isRemoved(other))) { return; }
                const endOfDay = other.dataset.endOfDay === "true";
                if (above) {
                    const from = fixed && endOfDay ? dayAfter(date) : date;
                    if (from > low) { low = from; }
                } else {
                    const to = fixed && !endOfDay ? dayBefore(date) : date;
                    if (high === "" || to < high) { high = to; }
                }
            });
            return { low: low, high: high };
        }

        // Marks the dragged rows whose date does not fit; a row that fits is an ordinary row again
        function check() {
            list.querySelectorAll("[data-milestone-row]").forEach(function (row) {
                const old = row.querySelector("[data-milestone-place-error]");
                if (old) { old.remove(); }
                const input = row.querySelector("input[type=date]");
                input.classList.remove("input-validation-error");
                input.removeAttribute("aria-invalid");
                if (!isMoved(row) || isRemoved(row) || !input.value) { return; }
                const l = limits(row);
                if ((l.low === "" || input.value >= l.low) && (l.high === "" || input.value <= l.high)) {
                    row.querySelector("[data-milestone-place]").value = "";
                    return;
                }
                // Another date must also be tomorrow or later
                if (l.low < box.dataset.earliest) { l.low = box.dataset.earliest; }
                const error = document.createElement("span");
                error.className = "text-danger small milestone-error";
                error.setAttribute("data-milestone-place-error", "");
                error.textContent = l.high && l.low > l.high
                    ? "No day is left at this place. Move the milestone or change the dates around it."
                    : "This date does not fit here. Choose a day "
                        + (!l.high ? "from " + shown(l.low) : l.low === l.high ? "on " + shown(l.low) : "from " + shown(l.low) + " to " + shown(l.high))
                        + ", or move the milestone.";
                row.append(error);
                input.classList.add("input-validation-error");
                input.setAttribute("aria-invalid", "true");
            });
        }

        // After a row was put somewhere by hand: remembers the fixed date above it and checks the dates
        function moved(row) {
            const above = Array.from(list.querySelectorAll("[data-milestone-fixed]")).filter(function (f) {
                return f.compareDocumentPosition(row) & Node.DOCUMENT_POSITION_FOLLOWING;
            });
            row.querySelector("[data-milestone-place]").value = String(above.length - 1);
            // The server's message of the last save is about the old place
            row.querySelectorAll(".milestone-error").forEach(function (x) { x.remove(); });
            check();
            const last = above[above.length - 1];
            const error = row.querySelector("[data-milestone-place-error]");
            box.querySelector("[data-milestone-status]").textContent =
                (last ? "Moved after " + last.querySelector("label").textContent.replace("*", "").trim() : "Moved to the top") + ". " + (error ? error.textContent : "");
        }

        function startDrag(e, row) {
            const before = row.nextElementSibling;
            row.classList.add("is-dragging");
            function move(ev) {
                ev.preventDefault();
                if (ev.clientY < 90) { window.scrollBy(0, -12); } else if (ev.clientY > window.innerHeight - 60) { window.scrollBy(0, 12); }
                const next = Array.from(list.children).find(function (other) {
                    if (other === row) { return false; }
                    const r = other.getBoundingClientRect();
                    return ev.clientY < r.top + r.height / 2;
                }) || null;
                if (next !== row.nextElementSibling) { list.insertBefore(row, next); }
            }
            function end(ev) {
                document.removeEventListener("pointermove", move);
                document.removeEventListener("pointerup", end);
                document.removeEventListener("pointercancel", end);
                row.classList.remove("is-dragging");
                if (ev.type === "pointercancel") { list.insertBefore(row, before); return; }
                if (row.nextElementSibling !== before) { moved(row); }
            }
            document.addEventListener("pointermove", move);
            document.addEventListener("pointerup", end);
            document.addEventListener("pointercancel", end);
        }

        // Moves own milestones that have a date to the place of that date (dates are yyyy-MM-dd, so text compares); rows
        // dragged to a place their date does not fit stay there
        function place(rows) {
            const fixed = Array.from(list.querySelectorAll("[data-milestone-fixed]")).filter(dateOf);
            if (fixed.length === 0) { return; }
            rows.filter(function (r) { return dateOf(r) && !isMoved(r); })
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

        // Set only while the field is used, so a stored date that has passed is not marked invalid
        list.addEventListener("focusin", function (e) {
            if (e.target.matches("input[type=date]") && !e.target.readOnly) { e.target.min = earliest(e.target); }
        });
        list.addEventListener("focusout", function (e) {
            if (e.target.matches("input[type=date]")) { e.target.removeAttribute("min"); }
        });

        list.addEventListener("change", function (e) {
            if (!e.target.matches("input[type=date]")) { return; }
            const row = e.target.closest("[data-milestone-row]");
            place(row ? [row] : Array.from(list.querySelectorAll("[data-milestone-row]")));
            check();
        });

        list.addEventListener("pointerdown", function (e) {
            const handle = e.target.closest("[data-milestone-handle]");
            if (!handle || e.button !== 0) { return; }
            e.preventDefault();
            handle.focus();
            startDrag(e, handle.closest("[data-milestone-row]"));
        });

        list.addEventListener("keydown", function (e) {
            const handle = e.target.closest("[data-milestone-handle]");
            if (!handle || (e.key !== "ArrowUp" && e.key !== "ArrowDown")) { return; }
            e.preventDefault();
            const row = handle.closest("[data-milestone-row]");
            const other = e.key === "ArrowUp" ? row.previousElementSibling : row.nextElementSibling;
            if (!other) { return; }
            if (e.key === "ArrowUp") { other.before(row); } else { other.after(row); }
            handle.focus();
            moved(row);
        });

        const form = box.closest("form");
        if (form) {
            form.addEventListener("submit", function (e) {
                check();
                const error = list.querySelector("[data-milestone-place-error]");
                if (!error) { return; }
                e.preventDefault();
                e.stopImmediatePropagation();
                error.closest("[data-milestone-row]").querySelector("input[type=date]").focus();
            }, true);
        }
        check();

        list.addEventListener("click", function (e) {
            const insert = e.target.closest("[data-milestone-insert]");
            if (insert) { add(insert.closest("[data-milestone-fixed]")); return; }
            const button = e.target.closest("[data-milestone-remove]");
            if (!button) { return; }
            const row = button.closest("[data-milestone-row]");
            const flag = row.querySelector("[data-milestone-remove-flag]");
            if (!flag) { row.remove(); check(); return; }
            const removed = flag.value !== "true";
            flag.value = removed ? "true" : "false";
            row.classList.toggle("is-removed", removed);
            button.setAttribute("aria-label", removed ? "Keep this milestone" : "Remove this milestone");
            check();
            button.querySelector(".bi").className = removed ? "bi bi-arrow-counterclockwise" : "bi bi-x-lg";
        });
    });
})();
