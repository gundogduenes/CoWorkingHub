// Venue panel: details, working hours and cancellation policy pages

// ----- Working hours -----
const workingHoursForm = document.querySelector("[data-working-hours]");

if (workingHoursForm) {
    const days = Array.from(workingHoursForm.querySelectorAll("[data-working-day]"));

    // Closed and Open 24 hours turn each other off; both hide the hour selects
    function updateDay(day) {
        const [closed, allDay] = day.querySelectorAll("[data-day-toggle]");
        const hours = day.querySelector("[data-day-hours]");
        const note = day.querySelector("[data-day-note]");
        const noHours = closed.checked || allDay.checked;
        const [open, close] = hours.querySelectorAll("select");

        // Closing hours before or at the opening hour can't be picked.
        // The Tom Select list is changed in place; rebuilding it would mix up the option order.
        const closeList = close.tomselect;
        Object.values(closeList.options).forEach(function (option) {
            closeList.updateOption(option.value, {
                value: option.value,
                text: option.text,
                disabled: Number(option.value) <= Number(open.value)
            });
        });
        if (Number(close.value) <= Number(open.value)) {
            closeList.setValue(String(Number(open.value) + 1), true);
        }

        hours.hidden = noHours;
        [open, close].forEach(function (select) {
            if (noHours) {
                select.tomselect.disable();
            } else {
                select.tomselect.enable();
            }
        });
        note.hidden = !noHours;
        note.textContent = closed.checked ? "Closed all day" : "Open all day";
    }

    days.forEach(function (day) {
        const toggles = day.querySelectorAll("[data-day-toggle]");

        toggles.forEach(function (toggle, i) {
            toggle.addEventListener("change", function () {
                if (toggle.checked) {
                    toggles[1 - i].checked = false;
                }
                updateDay(day);
            });
        });

        // A new opening hour updates the closing list
        day.querySelector("[data-day-hours] select").addEventListener("change", function () {
            updateDay(day);
        });

        updateDay(day);
    });

    // Week summary next to the form
    const summaryDays = document.querySelectorAll("[data-summary-day]");
    const summaryTotal = document.querySelector("[data-summary-total]");

    function updateSummary() {
        let openDays = 0;
        let totalHours = 0;

        days.forEach(function (day, i) {
            const [closed, allDay] = day.querySelectorAll("[data-day-toggle]");
            const [open, close] = day.querySelectorAll("select");

            if (closed.checked) {
                summaryDays[i].textContent = "Closed";
            } else if (allDay.checked) {
                summaryDays[i].textContent = "24 hours";
                openDays++;
                totalHours += 24;
            } else {
                summaryDays[i].textContent = open.selectedOptions[0].text + " - " + close.selectedOptions[0].text;
                openDays++;
                totalHours += Math.max(close.value - open.value, 0);
            }

            summaryDays[i].classList.toggle("text-secondary", closed.checked);
        });

        summaryTotal.textContent = openDays + " open days, " + totalHours + " hours a week";
    }

    workingHoursForm.addEventListener("change", updateSummary);
    updateSummary();
}

// ----- Cancellation policy -----
const policyForm = document.querySelector("[data-cancellation-policy]");

if (policyForm) {
    const hoursInput = policyForm.querySelector("[data-policy-hours]");
    const percentInput = policyForm.querySelector("[data-policy-percent]");

    function updatePreview() {
        const hours = Number(hoursInput.value) || 0;
        const percent = Number(percentInput.value) || 0;

        document.querySelector("[data-policy-free-when]").textContent = hours === 0 ? "Any time before the start" : "More than " + hours + " hours before the start";
        document.querySelector("[data-policy-late-when]").textContent = "Less than " + hours + " hours before the start";
        document.querySelector("[data-policy-late-row]").hidden = hours === 0;
        document.querySelector("[data-policy-late]").textContent = percent === 0 ? "No refund" : percent + "% refund";
    }

    hoursInput.addEventListener("input", updatePreview);
    percentInput.addEventListener("input", updatePreview);
    updatePreview();
}

// ----- Venue details and space form: drag the photos to change their order, the first one is the cover -----
const photoSort = document.querySelector("[data-photo-sort]");

if (photoSort && typeof Sortable !== "undefined") {
    Sortable.create(photoSort, {
        // The remove button inside a photo is not a drag handle
        filter: "label",
        preventOnFilter: false,
        delay: 200,
        delayOnTouchOnly: true,
        animation: 150,
        onEnd: function () {
            // The cover can't be removed; after the drop so the browser doesn't undo it
            setTimeout(function () {
                photoSort.querySelector("[data-remove-photo]").checked = false;
            }, 0);
        }
    });
}

// ----- Zones and spaces: zone tabs, bookable switch, edit panel -----
// The open zone goes into the address
document.querySelectorAll("[data-zone-tab]").forEach(function (tab) {
    tab.addEventListener("shown.bs.tab", function () {
        history.replaceState(null, "", tab.dataset.zoneUrl);
    });
});

// Drag the zone tabs to change their order, then save it
const zoneSort = document.querySelector("[data-zone-sort]");

if (zoneSort && typeof Sortable !== "undefined") {
    Sortable.create(zoneSort, {
        // "No zone" has no id and stays first
        draggable: "[data-zone-id]",
        delay: 200,
        delayOnTouchOnly: true,
        animation: 150,
        onEnd: function (event) {
            if (event.oldIndex === event.newIndex) {
                return;
            }

            const form = document.querySelector("[data-zone-order-form]");
            zoneSort.querySelectorAll("[data-zone-id]").forEach(function (item) {
                const input = document.createElement("input");
                input.type = "hidden";
                input.name = "Ids";
                input.value = item.dataset.zoneId;
                form.append(input);
            });

            // Keep the open tab after the reload, "No zone" has no id
            const activeItem = zoneSort.querySelector(".nav-link.active").closest("li");
            const isNoZone = !activeItem.hasAttribute("data-zone-id");
            form.querySelector("[data-return-zone]").value = isNoZone ? "" : activeItem.dataset.zoneId;
            form.querySelector("[data-return-no-zone]").value = isNoZone ? "true" : "false";
            form.submit();
        }
    });
}

// Bookable switch: off asks for a maintenance note, on ends maintenance
document.querySelectorAll("[data-bookable-switch]").forEach(function (box) {
    box.addEventListener("change", function () {
        if (box.checked) {
            box.form.submit();
            return;
        }

        // The switch stays on until the maintenance dialog is confirmed
        box.checked = true;
        box.form.requestSubmit();
    });
});

// ----- Space form: a desk is for one person -----
const spaceForm = document.querySelector("[data-space-form]");

if (spaceForm) {
    const capacity = spaceForm.querySelector("[data-space-capacity]");
    const deskNote = spaceForm.querySelector("[data-desk-note]");
    const hourlyFields = spaceForm.querySelectorAll("[data-hourly-field]");
    const officeFields = spaceForm.querySelectorAll("[data-office-field]");

    function updateCapacity() {
        const type = spaceForm.querySelector("[data-space-type]:checked")?.value;
        const isDesk = type === "Desk";

        if (isDesk) {
            capacity.value = 1;
        }
        capacity.readOnly = isDesk;
        deskNote.hidden = !isDesk;

        // Private offices are rented by the month, so they have a monthly price instead of the hourly fields
        hourlyFields.forEach(function (field) {
            field.hidden = type === "PrivateOffice";
        });
        officeFields.forEach(function (field) {
            field.hidden = type !== "PrivateOffice";
        });
    }

    spaceForm.querySelectorAll("[data-space-type]").forEach(function (radio) {
        radio.addEventListener("change", updateCapacity);
    });
    updateCapacity();

    // Add only: desks can be added in bulk; more than one shows the start number and the names
    const quantity = spaceForm.querySelector("[data-space-quantity]");

    if (quantity) {
        const quantityRow = spaceForm.querySelector("[data-quantity-row]");
        const name = spaceForm.querySelector("[data-space-name]");
        const startNumber = spaceForm.querySelector("[data-start-number]");
        const startInput = spaceForm.querySelector("[data-start-input]");
        const preview = spaceForm.querySelector("[data-name-preview]");

        function updateNumbers() {
            const count = Number(quantity.value) || 1;
            const start = Number(startInput.value) || 0;
            const text = name.value.trim();

            startNumber.hidden = count < 2;
            preview.hidden = count < 2 || text === "";
            preview.textContent = text + " " + start + " to " + text + " " + (start + count - 1);
        }

        // Meeting rooms and offices are added one by one
        function updateQuantityRow() {
            const isDesk = spaceForm.querySelector("[data-space-type]:checked")?.value === "Desk";

            if (!isDesk) {
                quantity.value = 1;
            }
            quantityRow.hidden = !isDesk;
            updateNumbers();
        }

        [quantity, startInput, name].forEach(function (input) {
            input.addEventListener("input", updateNumbers);
        });
        spaceForm.querySelectorAll("[data-space-type]").forEach(function (radio) {
            radio.addEventListener("change", updateQuantityRow);
        });
        updateQuantityRow();
    }
}

// Booking details drawer: loads the clicked booking
const bookingDrawer = document.querySelector("[data-booking-drawer]");

if (bookingDrawer) {
    const drawerBody = bookingDrawer.querySelector("[data-booking-drawer-body]");

    bookingDrawer.addEventListener("show.bs.offcanvas", async function (event) {
        drawerBody.innerHTML = '<div class="text-center py-5"><span class="spinner-border text-secondary" role="status"></span></div>';

        try {
            const response = await fetch(event.relatedTarget.dataset.detailsUrl);
            if (!response.ok) {
                throw new Error(response.statusText);
            }
            drawerBody.innerHTML = await response.text();
        } catch (error) {
            drawerBody.innerHTML = '<p class="text-secondary text-center py-5 mb-0">The booking could not be loaded.</p>';
        }
    });
}

// Package form: live preview card
const packageForm = document.querySelector("[data-package-form]");
const packagePreview = document.querySelector("[data-package-preview]");

if (packageForm && packagePreview) {
    function updatePackagePreview() {
        packageForm.querySelectorAll("[data-preview-input]").forEach(function (input) {
            const key = input.dataset.previewInput;
            let value = input.value;

            if (key === "color") {
                packagePreview.style.setProperty("--package-color", value);
                return;
            }
            const target = packagePreview.querySelector('[data-preview="' + key + '"]');
            target.textContent = value;

            // Entitlement rows show only when above 0
            const row = packagePreview.querySelector('[data-preview-row="' + key + '"]');
            if (row) {
                row.hidden = !(Number(value) > 0);
            }
        });

        updatePriceOptions();
    }

    // Month options: the saving is against the monthly price of the shortest option
    const priceRows = packageForm.querySelector("[data-price-rows]");

    function updatePriceOptions() {
        const money = { maximumFractionDigits: 2 };
        const options = [];

        priceRows.querySelectorAll("[data-price-row]").forEach(function (row) {
            const months = Number(row.querySelector("[data-price-months]").value);
            const price = Number(row.querySelector("[data-price-amount]").value);
            options.push({ row: row, months: months, price: price });
        });

        const valid = options.filter(function (o) { return o.months >= 1 && o.months <= 12 && o.price > 0; });
        valid.sort(function (a, b) { return a.months - b.months; });
        const baseMonthly = valid.length > 0 ? valid[0].price / valid[0].months : 0;

        options.forEach(function (o) {
            const pill = o.row.querySelector("[data-price-save]");
            const percent = valid.includes(o) && baseMonthly > 0 ? Math.round((1 - (o.price / o.months) / baseMonthly) * 100) : 0;
            o.percent = percent;
            pill.hidden = percent <= 0;
            pill.textContent = "Save " + percent + "%";
        });

        // Preview: one row per option, shortest first
        const list = packagePreview.querySelector("[data-preview-options]");
        list.replaceChildren();
        valid.forEach(function (o) {
            const item = document.createElement("div");
            item.className = "package-option-row";
            const label = document.createElement("strong");
            label.className = "me-auto";
            label.textContent = o.months === 1 ? "1 month" : o.months + " months";
            item.append(label);
            if (o.percent > 0) {
                const pill = document.createElement("span");
                pill.className = "save-pill";
                pill.textContent = "Save " + o.percent + "%";
                item.append(pill);
            }
            const price = document.createElement("span");
            price.className = "text-nowrap";
            price.textContent = "₺" + (o.price / o.months).toLocaleString("en-US", money) + " / mo";
            item.append(price);
            list.append(item);
        });
    }

    // Names must stay Prices[0..n] after adding or removing a row
    function renumberPriceRows() {
        const rows = priceRows.querySelectorAll("[data-price-row]");
        rows.forEach(function (row, index) {
            row.querySelector("[data-price-months]").name = "Prices[" + index + "].Months";
            row.querySelector("[data-price-amount]").name = "Prices[" + index + "].Price";
            row.querySelector('input[name="__Invariant"]').value = "Prices[" + index + "].Price";
            row.querySelector("[data-remove-price]").hidden = rows.length === 1;
        });
        packageForm.querySelector("[data-add-price]").disabled = rows.length >= 12;
    }

    packageForm.querySelector("[data-add-price]").addEventListener("click", function () {
        const rows = priceRows.querySelectorAll("[data-price-row]");
        const copy = rows[rows.length - 1].cloneNode(true);
        const lastMonths = Number(rows[rows.length - 1].querySelector("[data-price-months]").value) || 0;
        copy.querySelector("[data-price-months]").value = Math.min(lastMonths + 1, 12);
        copy.querySelector("[data-price-amount]").value = "";
        priceRows.append(copy);
        renumberPriceRows();
        updatePriceOptions();
        copy.querySelector("[data-price-amount]").focus();
    });

    priceRows.addEventListener("click", function (event) {
        const button = event.target.closest("[data-remove-price]");
        if (!button) {
            return;
        }
        button.closest("[data-price-row]").remove();
        renumberPriceRows();
        updatePriceOptions();
    });

    packageForm.addEventListener("input", updatePackagePreview);
    renumberPriceRows();
    updatePackagePreview();
}
