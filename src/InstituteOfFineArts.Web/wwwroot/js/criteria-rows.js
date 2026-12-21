// Grading criteria rows of the competition create / edit form (Areas/Staff/Views/Competitions/_JuryCriteria.cshtml).
// "Add criterion" copies the <template>; "Remove" drops a row; the rows are renumbered Criteria[0..n] so MVC binds
// them as a list; the total of the weights is shown live (it must be exactly 100 – checked again by the server).
// Criteria chosen without a weight do not block the form: saving asks first, then shares the rest of the 100 % equally
// between them (same rule as Helpers/CriterionWeights; without JavaScript the server shows the shares to check).
(function () {
    "use strict";
    document.querySelectorAll("[data-criteria-rows]").forEach(function (box) {
        const list = box.querySelector("[data-criteria-list]");
        const template = box.querySelector("[data-criterion-template]");
        const total = box.querySelector("[data-criteria-total]");
        const add = box.querySelector("[data-criterion-add]");
        const form = box.closest("form");

        function renumber() {
            list.querySelectorAll("[data-criterion-row]").forEach(function (row, i) {
                row.querySelectorAll("[name^='Criteria[']").forEach(function (input) {
                    input.name = input.name.replace(/^Criteria\[[^\]]*\]/, "Criteria[" + i + "]");
                });
            });
        }

        function text(n) { return n.toLocaleString("en-US", { maximumFractionDigits: 2 }); }

        function updateTotal() {
            let sum = 0;
            list.querySelectorAll("[data-criterion-weight]").forEach(function (input) {
                const v = parseFloat(input.value);
                if (!isNaN(v)) { sum += v; }
            });
            sum = Math.round(sum * 100) / 100;
            total.textContent = text(sum);
            total.classList.toggle("text-danger", sum !== 100 && list.querySelector("[data-criterion-row]") !== null);
            total.classList.toggle("text-success", sum === 100);
            // The server's message about the total no longer applies
            const error = box.querySelector("[data-criteria-error]");
            if (error) { error.classList.toggle("d-none", sum === 100); error.classList.toggle("d-block", sum !== 100); }
        }

        // Shares of the chosen criteria without a weight: [{ input, name, share }], or [] when there is nothing to share
        // (no such row, or the weights entered already use the whole 100 %). Counted in hundredths, so the total is exact.
        function shares() {
            const blank = [];
            let used = 0;
            let invalid = false;
            list.querySelectorAll("[data-criterion-row]").forEach(function (row) {
                const select = row.querySelector("select");
                const input = row.querySelector("[data-criterion-weight]");
                if (input.validity.badInput) { invalid = true; return; }
                if (input.value.trim() !== "") { used += Math.round(parseFloat(input.value) * 100); return; }
                if (select.value !== "0") { blank.push({ input: input, name: select.selectedOptions[0].textContent.trim() }); }
            });
            const left = 10000 - used;
            if (invalid || blank.length === 0 || left < blank.length) { return []; }
            const each = Math.floor(left / blank.length);
            const extra = left - each * blank.length;
            blank.forEach(function (b, i) { b.share = (each + (i < extra ? 1 : 0)) / 100; });
            return blank;
        }

        if (add) {
            add.addEventListener("click", function () {
                list.insertAdjacentHTML("beforeend", template.innerHTML.replaceAll("__i__", "x"));
                renumber();
                list.lastElementChild.querySelector("select").focus();
                updateTotal();
            });
        }
        list.addEventListener("click", function (e) {
            const button = e.target.closest("[data-criterion-remove]");
            if (!button) { return; }
            button.closest("[data-criterion-row]").remove();
            renumber();
            updateTotal();
        });
        list.addEventListener("input", updateTotal);

        form.addEventListener("submit", function (e) {
            if (e.defaultPrevented || box.dataset.locked === "true") { return; }
            if (window.jQuery && jQuery.fn.valid && jQuery(form).data("validator") && !jQuery(form).valid()) { return; }
            const blank = shares();
            if (blank.length === 0) { return; }
            e.preventDefault();
            const message = "Some criteria have no percentage. The remaining "
                + text(Math.round(blank.reduce(function (s, b) { return s + b.share; }, 0) * 100) / 100)
                + " % will be shared equally: " + blank.map(function (b) { return b.name + " " + text(b.share) + " %"; }).join(", ") + ".";
            function apply() {
                blank.forEach(function (b) { b.input.value = b.share; });
                updateTotal();
                form.requestSubmit();
            }
            if (typeof Swal === "undefined") {
                if (window.confirm(message)) { apply(); }
                return;
            }
            Swal.fire({
                title: "Share the percentage equally?",
                text: message,
                showCancelButton: true,
                confirmButtonText: "Share and save",
                cancelButtonText: "Go back",
                buttonsStyling: false,
                reverseButtons: true,
                customClass: { confirmButton: "btn btn-primary", cancelButton: "btn btn-outline-primary" }
            }).then(function (result) {
                if (result.isConfirmed) { apply(); }
            });
        });
        // Not at load: an error sent by the server stays until a weight changes
        const sent = box.querySelector("[data-criteria-error]");
        if (sent) { sent.removeAttribute("data-criteria-error"); }
        updateTotal();
        if (sent) { sent.setAttribute("data-criteria-error", ""); }
    });
})();
