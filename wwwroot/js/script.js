// Small helpers used across the pages. Pages also work without JS.

// Success and error messages from the server (_ToastMessages)
const toast = Swal.mixin({
    toast: true,
    position: "top-end",
    showConfirmButton: false,
    timerProgressBar: true,
    didOpen: function (popup) {
        popup.addEventListener("mouseenter", Swal.stopTimer);
        popup.addEventListener("mouseleave", Swal.resumeTimer);
    }
});

document.querySelectorAll("[data-toast]").forEach(function (message) {
    const success = message.dataset.toast === "success";
    toast.fire({
        icon: success ? "success" : "error",
        title: message.dataset.toastText,
        timer: success ? 4000 : 6000
    });
});

// Error toast for things that fail in the browser (loading a list, the camera)
function showError(text) {
    toast.fire({ icon: "error", title: text, timer: 6000 });
}

// Every dialog has the same buttons: Bootstrap styles, the main button on the right
const dialog = Swal.mixin({
    showCancelButton: true,
    cancelButtonText: "Go back",
    reverseButtons: true,
    buttonsStyling: false
});

// Every select uses Tom Select, so the open list looks the same on every page.
// Long lists (more than 10 options) can be searched by typing.
function makeSelect(select, dropdownParent) {
    if (select.tomselect) {
        return select.tomselect;
    }

    const settings = {
        allowEmptyOption: true,
        maxOptions: null,
        render: {
            no_results: function () {
                return '<div class="no-results">No matches</div>';
            }
        }
    };
    // Short lists and hour lists have no search field
    if (select.options.length <= 10 || select.hasAttribute("data-no-search")) {
        settings.controlInput = null;
    }
    // data-dropdown-body: the list opens over the page, so a box with hidden overflow can't cut it
    if (!dropdownParent && select.hasAttribute("data-dropdown-body")) {
        dropdownParent = "body";
    }
    if (dropdownParent) {
        settings.dropdownParent = dropdownParent;
    }

    return new TomSelect(select, settings);
}

// Code that changes a select's options, value or disabled state calls this afterwards
function refreshSelect(select) {
    const ts = select.tomselect;
    if (!ts) {
        return;
    }

    // Rebuild the list from the select's current options
    const value = select.value;
    const parent = ts.settings.dropdownParent;
    ts.revertSettings.innerHTML = select.innerHTML;
    ts.destroy();
    select.value = value;
    makeSelect(select, parent);
}

// SweetAlert2 keeps its own hidden select in the toast, so it is skipped
document.querySelectorAll("select:not(.swal2-select)").forEach(function (select) {
    makeSelect(select);
});

// Fills a select with options grouped by zone (move booking, change desk)
async function loadGroupedOptions(select, submit) {
    select.innerHTML = "";
    select.add(new Option("Loading...", ""));
    select.disabled = true;
    submit.disabled = true;
    refreshSelect(select);

    let options = [];
    try {
        const response = await fetch(select.dataset.optionsUrl);
        if (!response.ok) {
            throw new Error(response.statusText);
        }
        options = await response.json();
    } catch (error) {
        showError("The options could not be loaded.");
    }

    const groups = {};
    select.innerHTML = "";
    select.add(new Option(options.length > 0 ? select.dataset.chooseText : select.dataset.emptyText, ""));

    options.forEach(function (option) {
        const zone = option.zoneName || "Other";

        if (!groups[zone]) {
            groups[zone] = document.createElement("optgroup");
            groups[zone].label = zone;
            select.append(groups[zone]);
        }
        groups[zone].append(new Option(option.name, option.id));
    });

    select.disabled = options.length === 0;
    submit.disabled = options.length === 0;
    refreshSelect(select);
}

// Error text of a dialog field, or "" when it is valid
function fieldError(popup, field) {
    if (field.validity.valid) {
        return "";
    }

    const label = popup.querySelector("label[for='" + field.id + "']");
    const name = label ? label.textContent.trim() : "This field";

    if (field.validity.valueMissing) {
        return name + " is required.";
    }
    if (field.validity.typeMismatch) {
        return "Enter a valid email address.";
    }
    return "Check the " + name.toLowerCase() + " field.";
}

// Dialogs (form[data-confirm-title]): every confirm and every small form opens in SweetAlert2.
// A <template data-confirm-fields> inside the form holds the fields to fill in; the values are posted with the form.
// The listener is on the document, so forms loaded later (ajax tabs) work too.
const themeColors = getComputedStyle(document.documentElement);

document.addEventListener("submit", async function (event) {
    const form = event.target;

    if (!form.matches("[data-confirm-title]") || form.dataset.confirmed === "true") {
        return;
    }

    event.preventDefault();

    const submitter = event.submitter;
    const template = form.querySelector("template[data-confirm-fields]");
    // A template without inputs is only a summary, so the dialog still asks with an icon
    const hasFields = template !== null && template.content.querySelector("input, select, textarea") !== null;
    // Red button for actions that remove or end something
    const danger = form.hasAttribute("data-confirm-danger");
    // Info dialog: explains why the action can't be done and offers a link instead
    const info = form.hasAttribute("data-confirm-info");
    const title = form.dataset.confirmTitle;
    const text = form.dataset.confirm || "";

    const html = document.createElement("div");
    if (text !== "") {
        const paragraph = document.createElement("p");
        paragraph.className = template ? "small text-secondary mb-3" : "text-secondary mb-0";
        paragraph.textContent = text;
        html.append(paragraph);
    }
    if (template) {
        html.append(template.content.cloneNode(true));
    }

    const result = await dialog.fire({
        title: hasFields || info ? title : title + "?",
        html: html,
        icon: hasFields ? undefined : danger || info ? "warning" : "question",
        iconColor: themeColors.getPropertyValue(danger ? "--bs-danger" : info ? "--bs-warning" : "--ch-accent").trim(),
        confirmButtonText: form.dataset.confirmButton || form.dataset.confirmTitle || "Yes, continue",
        cancelButtonText: info ? "Close" : "Go back",
        customClass: {
            popup: template ? "swal2-form" : "",
            confirmButton: danger ? "btn btn-danger" : "btn btn-primary",
            cancelButton: "btn btn-light border"
        },
        didOpen: function (popup) {
            const fields = popup.querySelectorAll("input, select, textarea");
            const confirmButton = Swal.getConfirmButton();

            // Selects in the dialog; their list opens over the dialog
            popup.querySelectorAll("select:not(.swal2-select)").forEach(function (select) {
                makeSelect(select, "body");
            });

            // Options that come from the server (move booking, change desk)
            popup.querySelectorAll("select[data-options-url]").forEach(function (select) {
                loadGroupedOptions(select, confirmButton);
            });

            // Enter in a one-line field confirms the dialog
            fields.forEach(function (field) {
                field.addEventListener("keydown", function (keyEvent) {
                    if (keyEvent.key === "Enter" && field.tagName === "INPUT") {
                        keyEvent.preventDefault();
                        Swal.clickConfirm();
                    }
                });
            });

            if (fields.length > 0) {
                fields[0].focus();
            }
        },
        willClose: function (popup) {
            // The open lists live under body, so they are removed with the dialog
            popup.querySelectorAll("select:not(.swal2-select)").forEach(function (select) {
                if (select.tomselect) {
                    select.tomselect.destroy();
                }
            });
        },
        preConfirm: function () {
            const popup = Swal.getPopup();
            const fields = Array.from(popup.querySelectorAll("[name]"));

            for (const field of fields) {
                const error = fieldError(popup, field);
                if (error !== "") {
                    Swal.showValidationMessage(error);
                    field.focus();
                    return false;
                }
            }

            return fields.map(function (field) {
                return { name: field.name, value: field.value };
            });
        }
    });

    if (!result.isConfirmed) {
        return;
    }

    // The filled fields go into the form as hidden inputs
    form.querySelectorAll("[data-dialog-value]").forEach(function (input) {
        input.remove();
    });
    if (Array.isArray(result.value)) {
        result.value.forEach(function (field) {
            const input = document.createElement("input");
            input.type = "hidden";
            input.name = field.name;
            input.value = field.value;
            input.setAttribute("data-dialog-value", "");
            form.append(input);
        });
    }

    form.dataset.confirmed = "true";
    form.requestSubmit(submitter && submitter.form === form ? submitter : null);
});

// Password strength (length, uppercase, digit, symbol)
document.querySelectorAll("[data-strength-for]").forEach(function (bar) {
    const input = document.getElementById(bar.dataset.strengthFor);

    if (!input) {
        return;
    }

    input.addEventListener("input", function () {
        const value = input.value;
        let level = 0;

        if (value.length >= 8) level++;
        if (/[A-ZÇĞİÖŞÜ]/.test(value)) level++;
        if (/[0-9]/.test(value)) level++;
        if (/[^A-Za-z0-9]/.test(value)) level++;

        bar.dataset.level = value === "" ? 0 : level;
    });
});

// City -> district list. data-district-for is the id of the city select.
// With data-source the districts of the city are loaded from a JSON file (venue forms).
// Without it every district is already in the list with its city in data-city (venue search).
function filterDistricts(citySelect, districtSelect) {
    // All options are kept once, the list is rebuilt from them
    if (!districtSelect.allOptions) {
        districtSelect.allOptions = Array.from(districtSelect.options);
    }

    const chosen = districtSelect.value;
    const options = districtSelect.allOptions.filter(function (option) {
        return option.value === "" || option.dataset.city === citySelect.value;
    });
    districtSelect.replaceChildren(...options);

    // A district of another city can't stay selected
    districtSelect.value = options.some(function (option) { return option.value === chosen; }) ? chosen : "";
    districtSelect.disabled = citySelect.value === "";
    refreshSelect(districtSelect);
}

document.querySelectorAll("select[data-district-for]").forEach(function (districtSelect) {
    const citySelect = document.getElementById(districtSelect.dataset.districtFor);
    let districtsByCode = null;

    if (!citySelect) {
        return;
    }

    if (!districtSelect.dataset.source) {
        filterDistricts(citySelect, districtSelect);
        citySelect.addEventListener("change", function () {
            districtSelect.value = "";
            filterDistricts(citySelect, districtSelect);
        });
        return;
    }

    citySelect.addEventListener("change", async function () {
        const code = citySelect.selectedOptions[0]?.dataset.code;

        // Loaded once
        if (code && !districtsByCode) {
            try {
                const response = await fetch(districtSelect.dataset.source);
                if (!response.ok) {
                    throw new Error(response.statusText);
                }
                districtsByCode = await response.json();
            } catch (error) {
                showError("The district list could not be loaded.");
                return;
            }
        }

        // Another city may have been picked meanwhile
        if (code !== citySelect.selectedOptions[0]?.dataset.code) {
            return;
        }

        // Keep only the first "Choose a district" option
        districtSelect.length = 1;
        districtSelect.disabled = !code;

        (districtsByCode?.[code] || []).forEach(function (name) {
            districtSelect.add(new Option(name, name));
        });
        refreshSelect(districtSelect);
    });
});

// Search box with a search already in use: typing a new text replaces it
document.querySelectorAll("[data-current-query]").forEach(function (current) {
    const box = current.form.querySelector("input[type=search]");

    box.addEventListener("input", function () {
        current.disabled = box.value.trim() !== "";
    });
});

// Select or radio that submits its form on change (venue picker, venue filters)
document.querySelectorAll("[data-submit-on-change]").forEach(function (input) {
    input.addEventListener("change", function () {
        input.form.submit();
    });
});

// Bell menu: marks everything read when it opens, dims the page on mobile
document.querySelectorAll("[data-notif-dropdown]").forEach(function (dropdown) {
    dropdown.addEventListener("shown.bs.dropdown", async function () {
        document.body.classList.add("notif-open");

        if (document.querySelector("[data-notif-badge]") === null) {
            return;
        }

        const form = dropdown.querySelector("[data-notif-read]");
        try {
            const response = await fetch(form.action, {
                method: "POST",
                headers: { RequestVerificationToken: form.querySelector("[name=__RequestVerificationToken]").value }
            });
            if (response.ok) {
                document.querySelectorAll("[data-notif-badge]").forEach(function (badge) {
                    badge.remove();
                });
            }
        } catch (error) {
            // The badge stays; the next page load tries again
        }
    });

    dropdown.addEventListener("hidden.bs.dropdown", function () {
        document.body.classList.remove("notif-open");
    });
});

// Card pages: a group shows two rows of cards (data-page-rows-phone on phones); the arrows move between pages (Zones & Spaces, venue dashboard)
const pageGroups = document.querySelectorAll("[data-page-group]");

function showCardPage(group) {
    const grid = group.querySelector("[data-page-grid]");

    // A group in a hidden tab has no size yet
    if (grid.offsetParent === null) {
        return;
    }

    const cards = Array.from(grid.children);
    const shownCard = cards.find(function (card) { return card.offsetWidth > 0; });
    const columns = getComputedStyle(grid).display === "grid"
        ? getComputedStyle(grid).gridTemplateColumns.split(" ").length
        : Math.round(grid.clientWidth / shownCard.offsetWidth);
    const isPhone = window.innerWidth < 576;
    const rows = isPhone && group.dataset.pageRowsPhone ? Number(group.dataset.pageRowsPhone) : 2;
    const perPage = columns * rows;
    const pageCount = Math.ceil(cards.length / perPage);
    const page = Math.min(Number(group.dataset.page || 0), pageCount - 1);
    group.dataset.page = page;

    cards.forEach(function (card, index) {
        card.hidden = Math.floor(index / perPage) !== page;
    });

    group.querySelector("[data-page-arrows]").hidden = pageCount <= 1;
    group.querySelector("[data-page-text]").textContent = (page + 1) + " / " + pageCount;
    group.querySelector("[data-page-prev]").disabled = page === 0;
    group.querySelector("[data-page-next]").disabled = page === pageCount - 1;
}

pageGroups.forEach(function (group) {
    group.querySelector("[data-page-prev]").addEventListener("click", function () {
        group.dataset.page = Number(group.dataset.page) - 1;
        showCardPage(group);
    });
    group.querySelector("[data-page-next]").addEventListener("click", function () {
        group.dataset.page = Number(group.dataset.page) + 1;
        showCardPage(group);
    });
    showCardPage(group);
});

window.addEventListener("resize", function () {
    pageGroups.forEach(showCardPage);
});

// Groups in a tab get their size when the tab opens
document.addEventListener("shown.bs.tab", function () {
    pageGroups.forEach(showCardPage);
});

// Side-scrolling menus on phones: the active item moves to the middle (account menu, tabs, zone switch)
function centerActive(list, smooth) {
    const active = list.querySelector(".active");
    if (!active || list.scrollWidth <= list.clientWidth) {
        return;
    }

    const listBox = list.getBoundingClientRect();
    const activeBox = active.getBoundingClientRect();
    const offset = activeBox.left + activeBox.width / 2 - (listBox.left + listBox.width / 2);
    list.scrollBy({ left: offset, behavior: smooth ? "smooth" : "auto" });
}

document.querySelectorAll("[data-scroll-active]").forEach(function (list) {
    centerActive(list, false);

    // Bootstrap sets the new active item after the click
    list.addEventListener("click", function () {
        setTimeout(function () {
            centerActive(list, true);
        }, 0);
    });
});

// List tabs and pages load without reloading the page, so it doesn't jump to the top.
// Every [data-ajax-part] on the page is swapped with the same part of the new page.
function fixTableMenus() {
    // Menus inside scrolling tables open over the page, not inside the table
    document.querySelectorAll(".table-responsive [data-bs-toggle='dropdown']").forEach(function (button) {
        bootstrap.Dropdown.getOrCreateInstance(button, { popperConfig: { strategy: "fixed" } });
    });
}

if (document.querySelector("[data-ajax-part]")) {
    async function loadTab(url, addToHistory) {
        const parts = document.querySelectorAll("[data-ajax-part]");
        parts.forEach(function (part) {
            part.classList.add("is-loading");
        });

        try {
            const response = await fetch(url);
            if (!response.ok) {
                throw new Error(response.statusText);
            }

            const page = new DOMParser().parseFromString(await response.text(), "text/html");
            const newParts = page.querySelectorAll("[data-ajax-part]");
            if (newParts.length !== parts.length) {
                window.location.href = url;
                return;
            }

            parts.forEach(function (part, index) {
                part.replaceWith(newParts[index]);
            });
            if (addToHistory) {
                history.pushState(null, "", url);
            }
            document.querySelectorAll("[data-ajax-part] [data-scroll-active]").forEach(function (list) {
                centerActive(list, false);
            });
            fixTableMenus();
        } catch (error) {
            window.location.href = url;
        }
    }

    document.addEventListener("click", function (event) {
        const link = event.target.closest("[data-ajax-tab]");
        if (!link || event.ctrlKey || event.metaKey) {
            return;
        }

        event.preventDefault();
        loadTab(link.href, true);
    });

    // Back and forward buttons load that tab again
    window.addEventListener("popstate", function () {
        loadTab(window.location.href, false);
    });
}

fixTableMenus();

// "Try again" button of the error page
document.querySelectorAll("[data-reload]").forEach(function (button) {
    button.addEventListener("click", function () {
        location.reload();
    });
});

// Bootstrap tooltips (hover on desktop, tap on phones), also for content loaded later
new bootstrap.Tooltip(document.body, { selector: "[data-bs-toggle='tooltip']" });

// Home "who it's for" cards: a card gets a little darker while the next one slides over it
const stack = document.querySelector("[data-stack]");
if (stack) {
    const stackCards = stack.querySelectorAll("[data-stack-card]");

    // The section title sticks above the cards. Once the last card stops sticking,
    // the title moves up with the cards, so they leave the screen together.
    const stackHead = document.querySelector("[data-stack-head]");

    function moveStackHead() {
        if (!stackHead) {
            return;
        }
        if (getComputedStyle(stackHead).position !== "sticky") {
            stackHead.style.transform = "";
            return;
        }
        const last = stack.lastElementChild;
        const shift = last.getBoundingClientRect().top - parseFloat(getComputedStyle(last).top);
        stackHead.style.transform = shift < 0 ? "translateY(" + shift + "px)" : "";
    }

    function updateStack() {
        moveStackHead();
        stackCards.forEach(function (card, i) {
            const next = stackCards[i + 1];
            if (!next) {
                return;
            }
            const gap = next.getBoundingClientRect().top - card.getBoundingClientRect().top;
            const progress = Math.min(Math.max(1 - gap / card.offsetHeight, 0), 1);
            card.style.filter = "brightness(" + (1 - progress * 0.08) + ")";
        });
    }

    // Every card must end where the last one ends, so all of them stop sticking at the same time
    // and the last card can't slide over the tabs of the others
    const stackItems = Array.from(stack.children);

    function alignStackEnds() {
        stackItems.forEach(function (item) {
            item.style.paddingBottom = "";
        });
        const ends = stackItems.map(function (item) {
            return parseFloat(getComputedStyle(item).top) + item.offsetHeight;
        });
        const lastEnd = ends[ends.length - 1];
        stackItems.slice(0, -1).forEach(function (item, i) {
            item.style.paddingBottom = Math.max(lastEnd - ends[i], 0) + "px";
        });
    }

    window.addEventListener("scroll", updateStack, { passive: true });

    // Phones fire resize when the address bar hides or shows (height only).
    // Realigning then shrinks the page for a moment and it jumps up at the bottom, so only a width change realigns.
    let stackWidth = window.innerWidth;
    window.addEventListener("resize", function () {
        if (window.innerWidth !== stackWidth) {
            stackWidth = window.innerWidth;
            alignStackEnds();
        }
        updateStack();
    });
    window.addEventListener("load", alignStackEnds);
    alignStackEnds();
    updateStack();
}


// Admin reviews: the eye button shows the row's full review; Delete uses the row's delete form.
// The listener is on the document, so rows loaded later (ajax pages) work too.
document.addEventListener("click", async function (event) {
    const button = event.target.closest("[data-review-open]");
    if (!button) {
        return;
    }

    const row = button.closest("tr");
    const html = document.createElement("div");
    html.append(row.querySelector("template[data-review-details]").content.cloneNode(true));

    const result = await dialog.fire({
        title: "Review",
        html: html,
        confirmButtonText: "Delete",
        cancelButtonText: "Close",
        customClass: {
            popup: "swal2-form",
            confirmButton: "btn btn-outline-danger",
            cancelButton: "btn btn-light border"
        }
    });

    if (result.isConfirmed) {
        row.querySelector("[data-review-delete]").requestSubmit();
    }
});

// Form drawer (spaces, packages, amenities): opens with the page and gives the page address back when closed
const formDrawer = document.querySelector("[data-form-drawer]");

if (formDrawer) {
    formDrawer.addEventListener("hidden.bs.offcanvas", function () {
        history.replaceState(null, "", formDrawer.dataset.closeUrl);
    });
    bootstrap.Offcanvas.getOrCreateInstance(formDrawer).show();
}
