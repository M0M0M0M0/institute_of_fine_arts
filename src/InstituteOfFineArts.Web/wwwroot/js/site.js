// Institute of Fine Arts – shared behaviour of every page (FE1-01, FE2-01).
// 1. Menus on small screens (navy rail of the working screens, public top bar).
// 2. Confirmations with SweetAlert2: <form data-confirm="Delete this competition?" data-confirm-ok="Delete"> asks before submitting.
// 3. Image fallback: a painting that cannot be loaded shows a quiet "Image not available" note instead of a broken icon.
// 4. Painting viewer: <div class="artwork-frame" data-zoom data-zoom-download="...?download=true"><img ...></div> opens the
//    painting full screen at its real resolution: wheel / pinch / +/- to zoom, drag or arrow keys to move, double click
//    for 100 %, Esc to close, so teachers can study line work and colour while grading.
// 5. Back to top (FE101, public layout): the round button appears after scrolling down and scrolls back up.
// 6. A form sent back by the server with errors: the messages are repeated in a box at the top of the form.
// 7. Active filters: under a search form, one chip for each filter in the address, with a link that removes only that one.
// 8. File fields: the browser writes "Choose file" in its own language; an English button and file name are shown instead.
(function () {
    "use strict";

    // ---- 1. Menus ----
    const app = document.getElementById("app");
    document.addEventListener("click", function (e) {
        const railToggle = e.target.closest("[data-rail-toggle]");
        if (railToggle && app) {
            const open = app.classList.toggle("is-rail-open");
            railToggle.setAttribute("aria-expanded", String(open));
            return;
        }
        if (e.target.closest("[data-rail-close]") && app) {
            app.classList.remove("is-rail-open");
            document.querySelector("[data-rail-toggle]")?.setAttribute("aria-expanded", "false");
            return;
        }
        const siteToggle = e.target.closest("[data-site-menu]");
        if (siteToggle) {
            const header = document.getElementById("site-header");
            const open = header.classList.toggle("is-open");
            siteToggle.setAttribute("aria-expanded", String(open));
        }
    });
    // Escape closes the rail
    document.addEventListener("keydown", function (e) {
        if (e.key === "Escape" && app && app.classList.contains("is-rail-open")) {
            app.classList.remove("is-rail-open");
            document.querySelector("[data-rail-toggle]")?.focus();
        }
    });

    // ---- 6. Errors of a form sent back by the server ----
    // The page opens at its top while the red text may be far below: a box at the top of the form repeats the messages.
    (function () {
        const errors = Array.from(document.querySelectorAll("form[method=post] .field-validation-error, form[method=post] [data-server-error]"))
            .filter(function (el) { return el.textContent.trim() !== "" && el.offsetParent !== null; });
        if (errors.length === 0) { return; }
        const form = errors[0].closest("form");
        // Some forms already list their errors at the top
        const summary = form.querySelector(".validation-summary-errors");
        if (summary && summary.textContent.trim() !== "") {
            summary.scrollIntoView({ block: "center" });
            return;
        }
        const texts = Array.from(new Set(errors.filter(function (el) { return form.contains(el); })
            .map(function (el) { return el.textContent.trim(); })));
        if (form.querySelector("input[type=file][data-upload-multi]")) {
            texts.push("If you had chosen pictures, please choose them again.");
        }
        const box = document.createElement("div");
        box.className = "alert alert-danger";
        box.setAttribute("role", "alert");
        box.tabIndex = -1;
        const icon = document.createElement("i");
        icon.className = "bi bi-x-circle";
        icon.setAttribute("aria-hidden", "true");
        const body = document.createElement("div");
        texts.forEach(function (text) {
            const line = document.createElement("div");
            line.textContent = text;
            body.append(line);
        });
        box.append(icon, body);
        form.prepend(box);
        box.scrollIntoView({ block: "center" });
        box.focus({ preventScroll: true });
    })();

    // A message that disappears while the mouse button is down would move the page under the pointer and the click would
    // miss: once shown, the line keeps its height.
    document.querySelectorAll("[data-valmsg-for]").forEach(function (span) {
        function hold() {
            if (!span.classList.contains("field-validation-error") || span.style.minHeight) { return; }
            span.style.display = "block";
            span.style.minHeight = span.offsetHeight + "px";
        }
        hold();
        new MutationObserver(hold).observe(span, { attributes: true, attributeFilter: ["class"], childList: true, subtree: true });
    });

    // ---- 2. Confirmations ----
    // Forms keep working without JavaScript (the server checks everything); with it, a styled dialog asks first.
    document.addEventListener("submit", function (e) {
        const form = e.target;
        if (!(form instanceof HTMLFormElement) || !form.dataset.confirm || form.dataset.confirmed === "1") {
            return;
        }
        // Client-side validation already stopped the submit (missing field…): no dialog for a form that will not be sent
        if (e.defaultPrevented) { return; }
        if (window.jQuery && jQuery.fn.valid && jQuery(form).data("validator") && !jQuery(form).valid()) { return; }
        if (typeof Swal === "undefined") {
            if (!window.confirm(form.dataset.confirm)) { e.preventDefault(); }
            return;
        }
        e.preventDefault();
        const submitter = e.submitter;
        const danger = form.dataset.confirmTone !== "neutral";
        Swal.fire({
            title: form.dataset.confirmTitle || "Please confirm",
            text: form.dataset.confirm,
            showCancelButton: true,
            confirmButtonText: form.dataset.confirmOk || "Confirm",
            cancelButtonText: form.dataset.confirmCancel || "Cancel",
            buttonsStyling: false,
            reverseButtons: true,
            focusCancel: danger,
            customClass: {
                confirmButton: danger ? "btn btn-danger" : "btn btn-primary",
                cancelButton: "btn btn-outline-primary"
            }
        }).then(function (result) {
            if (!result.isConfirmed) { return; }
            form.dataset.confirmed = "1";
            // Keep the clicked button's name/value (e.g. culture=vi-VN, Rating=BEST)
            if (submitter && submitter.name) {
                const hidden = document.createElement("input");
                hidden.type = "hidden";
                hidden.name = submitter.name;
                hidden.value = submitter.value;
                form.appendChild(hidden);
            }
            form.submit();
        });
    });

    // ---- 3. Image fallback ----
    function markMissing(img) {
        if (!(img instanceof HTMLImageElement) || img.dataset.fallbackDone) { return; }
        const frame = img.closest(".artwork-frame");
        if (!frame) { return; }
        img.dataset.fallbackDone = "1";
        img.style.visibility = "hidden";
        const note = document.createElement("span");
        note.className = "artwork-missing";
        note.textContent = "Image not available";
        frame.appendChild(note);
    }
    // Images that fail after this script runs
    document.addEventListener("error", function (e) { markMissing(e.target); }, true);
    // Images that already failed before it ran (scripts load at the end of the page)
    document.querySelectorAll(".artwork-frame img").forEach(function (img) {
        if (img.complete && img.naturalWidth === 0 && img.getAttribute("src")) { markMissing(img); }
    });
    // ---- 4. Painting viewer ----
    const MAX_ZOOM = 8; // ×8 of the real pixels at most
    let viewer = null;

    function buildViewer() {
        const dlg = document.createElement("dialog");
        dlg.className = "zoom-viewer";
        dlg.setAttribute("aria-label", "Painting viewer");
        dlg.innerHTML =
            '<div class="zoom-toolbar">' +
            '<span class="zoom-title"></span>' +
            '<div class="zoom-tools" role="toolbar" aria-label="Zoom">' +
            '<button type="button" data-zv="out" aria-label="Zoom out" title="Zoom out (-)"><i class="bi bi-zoom-out" aria-hidden="true"></i></button>' +
            '<output class="zoom-level num" aria-live="polite">100%</output>' +
            '<button type="button" data-zv="in" aria-label="Zoom in" title="Zoom in (+)"><i class="bi bi-zoom-in" aria-hidden="true"></i></button>' +
            '<button type="button" data-zv="fit" title="Fit to screen (0)"><i class="bi bi-arrows-angle-contract" aria-hidden="true"></i><span>Fit</span></button>' +
            '<button type="button" data-zv="actual" title="Real size: one image pixel per screen pixel (1)"><span>100%</span></button>' +
            '<a data-zv="download" title="Download original"><i class="bi bi-download" aria-hidden="true"></i><span>Original</span></a>' +
            '<button type="button" data-zv="close" aria-label="Close" title="Close (Esc)"><i class="bi bi-x-lg" aria-hidden="true"></i></button>' +
            '</div>' +
            '</div>' +
            '<div class="zoom-stage"><img alt="" draggable="false" /></div>' +
            '<p class="zoom-hint">Scroll or pinch to zoom · drag to move · double click for 100%</p>';
        document.body.appendChild(dlg);

        const v = {
            dlg: dlg, stage: dlg.querySelector(".zoom-stage"), img: dlg.querySelector(".zoom-stage img"),
            level: dlg.querySelector(".zoom-level"), title: dlg.querySelector(".zoom-title"),
            download: dlg.querySelector('[data-zv="download"]'),
            scale: 1, fit: 1, x: 0, y: 0, pointers: new Map(), pinch: null, opener: null
        };

        function apply() {
            v.img.style.transform = "translate(" + v.x + "px," + v.y + "px) scale(" + v.scale + ")";
            v.level.textContent = Math.round(v.scale * 100) + "%";
            v.stage.classList.toggle("is-pixels", v.scale > 1.001);
        }
        // Keeps the picture on screen: centred while smaller than the stage, edges never pulled inside otherwise
        function clamp() {
            const sw = v.stage.clientWidth, sh = v.stage.clientHeight;
            const w = v.img.naturalWidth * v.scale, h = v.img.naturalHeight * v.scale;
            v.x = w <= sw ? (sw - w) / 2 : Math.min(0, Math.max(sw - w, v.x));
            v.y = h <= sh ? (sh - h) / 2 : Math.min(0, Math.max(sh - h, v.y));
        }
        // Zoom to a scale keeping the stage point (px, py) still
        function zoomTo(scale, px, py) {
            const s = Math.max(v.fit, Math.min(MAX_ZOOM, scale));
            if (px === undefined) { px = v.stage.clientWidth / 2; py = v.stage.clientHeight / 2; }
            v.x = px - (px - v.x) * (s / v.scale);
            v.y = py - (py - v.y) * (s / v.scale);
            v.scale = s;
            clamp(); apply();
        }
        function fit() {
            if (!v.img.naturalWidth) { return; }
            v.fit = Math.min(1, v.stage.clientWidth / v.img.naturalWidth, v.stage.clientHeight / v.img.naturalHeight);
            v.scale = v.fit; v.x = 0; v.y = 0;
            clamp(); apply();
        }
        function point(e) {
            const r = v.stage.getBoundingClientRect();
            return { x: e.clientX - r.left, y: e.clientY - r.top };
        }
        v.fitNow = fit;

        v.img.addEventListener("load", function () { v.stage.classList.remove("is-loading"); fit(); });
        v.img.addEventListener("error", function () { v.stage.classList.remove("is-loading"); v.stage.classList.add("is-failed"); });
        window.addEventListener("resize", function () { if (dlg.open) { fit(); } });

        dlg.addEventListener("click", function (e) {
            const tool = e.target.closest("[data-zv]");
            if (!tool) { return; }
            switch (tool.dataset.zv) {
                case "in": zoomTo(v.scale * 1.5); break;
                case "out": zoomTo(v.scale / 1.5); break;
                case "fit": fit(); break;
                case "actual": zoomTo(1); break;
                case "close": dlg.close(); break;
            }
        });
        v.stage.addEventListener("wheel", function (e) {
            e.preventDefault();
            const p = point(e);
            zoomTo(v.scale * Math.exp(-e.deltaY * (e.deltaMode === 1 ? 0.05 : 0.0015)), p.x, p.y);
        }, { passive: false });
        v.stage.addEventListener("dblclick", function (e) {
            const p = point(e);
            if (v.scale < 0.999) { zoomTo(1, p.x, p.y); } else { fit(); }
        });

        // Drag with one pointer, pinch with two (touch screens)
        v.stage.addEventListener("pointerdown", function (e) {
            v.stage.setPointerCapture(e.pointerId);
            v.pointers.set(e.pointerId, point(e));
            v.pinch = null;
            v.stage.classList.add("is-dragging");
        });
        v.stage.addEventListener("pointermove", function (e) {
            if (!v.pointers.has(e.pointerId)) { return; }
            const prev = v.pointers.get(e.pointerId), now = point(e);
            v.pointers.set(e.pointerId, now);
            if (v.pointers.size === 1) {
                v.x += now.x - prev.x; v.y += now.y - prev.y;
                clamp(); apply();
            } else if (v.pointers.size === 2) {
                const pts = Array.from(v.pointers.values());
                const dist = Math.hypot(pts[0].x - pts[1].x, pts[0].y - pts[1].y);
                if (v.pinch) { zoomTo(v.scale * dist / v.pinch, (pts[0].x + pts[1].x) / 2, (pts[0].y + pts[1].y) / 2); }
                v.pinch = dist;
            }
        });
        function release(e) {
            v.pointers.delete(e.pointerId);
            v.pinch = null;
            if (v.pointers.size === 0) { v.stage.classList.remove("is-dragging"); }
        }
        v.stage.addEventListener("pointerup", release);
        v.stage.addEventListener("pointercancel", release);

        dlg.addEventListener("keydown", function (e) {
            const step = 80;
            switch (e.key) {
                case "+": case "=": zoomTo(v.scale * 1.5); break;
                case "-": case "_": zoomTo(v.scale / 1.5); break;
                case "0": fit(); break;
                case "1": zoomTo(1); break;
                case "ArrowLeft": v.x += step; clamp(); apply(); break;
                case "ArrowRight": v.x -= step; clamp(); apply(); break;
                case "ArrowUp": v.y += step; clamp(); apply(); break;
                case "ArrowDown": v.y -= step; clamp(); apply(); break;
                default: return;
            }
            e.preventDefault();
        });
        dlg.addEventListener("close", function () {
            document.documentElement.classList.remove("has-zoom-viewer");
            v.img.removeAttribute("src");
            if (v.opener) { v.opener.focus(); }
        });
        return v;
    }

    function openViewer(frame) {
        const source = frame.querySelector("img");
        if (!source || source.dataset.fallbackDone) { return; }
        viewer = viewer || buildViewer();
        if (typeof viewer.dlg.showModal !== "function") { window.open(source.currentSrc || source.src, "_blank"); return; }
        viewer.opener = frame;
        viewer.title.textContent = source.alt || "";
        viewer.img.alt = source.alt || "";
        const download = frame.dataset.zoomDownload;
        viewer.download.hidden = !download;
        if (download) { viewer.download.href = download; } else { viewer.download.removeAttribute("href"); }
        document.documentElement.classList.add("has-zoom-viewer");
        viewer.dlg.showModal();
        // Hide the previous painting's position while the original loads
        viewer.img.style.transform = "scale(0)";
        viewer.stage.classList.remove("is-failed");
        viewer.stage.classList.add("is-loading");
        viewer.img.src = frame.dataset.zoom || source.currentSrc || source.src;
        if (viewer.img.complete && viewer.img.naturalWidth) { viewer.stage.classList.remove("is-loading"); viewer.fitNow(); }
        viewer.dlg.querySelector('[data-zv="in"]').focus();
    }

    document.querySelectorAll(".artwork-frame[data-zoom]").forEach(function (frame) {
        frame.classList.add("is-zoomable");
        frame.setAttribute("role", "button");
        frame.setAttribute("tabindex", "0");
        frame.setAttribute("aria-label", "View the painting full size and zoom in");
        const badge = document.createElement("span");
        badge.className = "zoom-badge";
        badge.setAttribute("aria-hidden", "true");
        badge.innerHTML = '<i class="bi bi-arrows-fullscreen"></i> Zoom';
        frame.appendChild(badge);
        frame.addEventListener("click", function () { openViewer(frame); });
        frame.addEventListener("keydown", function (e) {
            if (e.key === "Enter" || e.key === " ") { e.preventDefault(); openViewer(frame); }
        });
    });

    // ---- 7. Active filters ----
    document.querySelectorAll("form.filters[method=get]").forEach(function (form) {
        const query = new URLSearchParams(window.location.search);
        const keys = Array.from(query.keys());
        const chips = [];
        form.querySelectorAll("select[name], input[name]").forEach(function (field) {
            if (field.type === "hidden" || field.required || "noChip" in field.dataset || !field.value) { return; }
            if (field.type === "checkbox" && !field.checked) { return; }
            // Only what the address asks for: a value the page fills in by itself is not a filter
            const key = keys.find(function (k) { return k.toLowerCase() === field.name.toLowerCase(); });
            if (!key || !query.get(key)) { return; }
            const label = field.id ? form.querySelector("label[for='" + field.id + "']") : null;
            const value = field.tagName === "SELECT" ? field.options[field.selectedIndex].text.trim() : field.value;
            const rest = new URLSearchParams(query);
            rest.delete(key);
            keys.filter(function (k) { return k.toLowerCase() === "page"; }).forEach(function (k) { rest.delete(k); });
            const name = label ? label.textContent.trim() : field.name;
            const chip = document.createElement("a");
            chip.className = "filter-chip";
            chip.href = window.location.pathname + (rest.toString() ? "?" + rest : "");
            chip.setAttribute("aria-label", "Remove filter " + name + ": " + value);
            const icon = document.createElement("i");
            icon.className = "bi bi-x-lg";
            icon.setAttribute("aria-hidden", "true");
            chip.append(name + ": " + value, icon);
            chips.push(chip);
        });
        if (chips.length === 0) { return; }
        const bar = document.createElement("div");
        bar.className = "filter-chips";
        const text = document.createElement("span");
        text.className = "chips-label";
        text.textContent = "Filtered by";
        bar.append(text, ...chips);
        form.after(bar);
    });

    // ---- 5. Back to top ----
    const backToTop = document.querySelector(".back-to-top-btn");
    if (backToTop) {
        const toggle = function () { backToTop.style.display = window.scrollY > 500 ? "flex" : "none"; };
        window.addEventListener("scroll", toggle, { passive: true });
        toggle();
        backToTop.addEventListener("click", function () {
            const smooth = !window.matchMedia("(prefers-reduced-motion: reduce)").matches;
            window.scrollTo({ top: 0, behavior: smooth ? "smooth" : "auto" });
        });
    }
})();

// ---- Pictures of an entry (Views/Shared/_EntryImages.cshtml): a thumbnail shows its picture in the large frame ----
(function () {
    "use strict";
    document.querySelectorAll("[data-entry-images]").forEach(function (box) {
        const main = box.querySelector("[data-entry-main]");
        const frame = main.closest(".artwork-frame");
        const download = box.querySelector("[data-entry-download]");
        box.querySelectorAll(".entry-thumb").forEach(function (thumb) {
            thumb.addEventListener("click", function () {
                main.src = thumb.dataset.src;
                if (frame && frame.dataset.zoomDownload !== undefined) { frame.dataset.zoomDownload = thumb.dataset.download; }
                if (download) { download.href = thumb.dataset.download; }
                box.querySelectorAll(".entry-thumb").forEach(function (t) {
                    t.classList.toggle("is-current", t === thumb);
                    t.setAttribute("aria-pressed", t === thumb ? "true" : "false");
                });
            });
        });
    });
})();

// ---- Gallery menu of the public header: the word "Gallery" opens /gallery/all ----
// The link carries data-bs-toggle="dropdown" so the mega menu also opens by tap and keyboard, which made Bootstrap cancel
// the click. With a mouse on a wide screen the menu already opens on hover (public-fe101.css), so a click goes to the
// page. On a touch screen or the folded phone menu the first tap opens the menu (it ends with "See All Artworks"), and
// a second tap on "Gallery" while the menu is open goes to the page. The arrow keys still open the menu.
(function () {
    "use strict";
    const pointerWide = window.matchMedia("(min-width: 992px) and (hover: hover) and (pointer: fine)");
    // On window, capture phase: runs before Bootstrap, which opens the menu while the click is still on its way down
    window.addEventListener("click", function (e) {
        const link = e.target.closest(".dropdown-mega > a.dropdown-toggle[href]");
        if (!link || e.button !== 0 || e.ctrlKey || e.metaKey || e.shiftKey) { return; }
        const open = link.getAttribute("aria-expanded") === "true";
        if (pointerWide.matches || open) {
            e.preventDefault();
            e.stopImmediatePropagation();
            window.location.href = link.href;
        }
    }, true);

    // ---- 8. File fields in English ----
    const fileFields = Array.from(document.querySelectorAll("input[type=file]")).map(function (input) {
        const box = document.createElement("div");
        box.className = "file-field form-control";
        input.replaceWith(box);
        input.classList.remove("form-control");
        input.title = "";
        const button = document.createElement("span");
        button.className = "file-field-button";
        button.textContent = input.multiple ? "Choose files" : "Choose file";
        const name = document.createElement("span");
        name.className = "file-field-name";
        box.append(button, name, input);
        const show = function () {
            const files = input.files;
            name.textContent = files.length === 0 ? (input.multiple ? "No files chosen" : "No file chosen")
                : files.length === 1 ? files[0].name : files.length + " files chosen";
        };
        show();
        input.addEventListener("change", show);
        return show;
    });
    // Other scripts can take a file out of the field ("Remove"): the text follows after the click
    if (fileFields.length > 0) {
        document.addEventListener("click", function () { setTimeout(function () { fileFields.forEach(function (show) { show(); }); }, 0); });
    }
})();

// ---- 8. Print buttons of the reports: <button data-print>. The page allows no script inside the HTML (CSP), so the
//    click is connected here
document.addEventListener("click", function (event) {
    if (event.target.closest("[data-print]")) window.print();
});
