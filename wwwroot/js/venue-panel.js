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

        hours.hidden = noHours;
        hours.querySelectorAll("select").forEach(function (select) {
            select.disabled = noHours;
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
    const hoursInput = document.getElementById("FreeCancellationHours");
    const percentInput = document.getElementById("LateCancellationRefundPercent");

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

// ----- Venue details: cover photo -----
const coverInput = document.querySelector("[data-cover-input]");

if (coverInput) {
    document.querySelectorAll("[data-cover-url]").forEach(function (button) {
        button.addEventListener("click", function () {
            const tile = button.closest("[data-photo-tile]");

            document.querySelectorAll("[data-photo-tile].is-cover").forEach(function (other) {
                other.classList.remove("is-cover");
            });

            // The cover can't be removed
            tile.classList.add("is-cover");
            tile.querySelector("[data-remove-photo]").checked = false;
            coverInput.value = button.dataset.coverUrl;
        });
    });
}

// ----- Zones and spaces: fill the modal with the clicked space or zone -----
const maintenanceModal = document.getElementById("maintenanceModal");

if (maintenanceModal) {
    maintenanceModal.addEventListener("show.bs.modal", function (event) {
        const button = event.relatedTarget;

        maintenanceModal.querySelector("[data-space-id]").value = button.dataset.spaceId;
        maintenanceModal.querySelector("[data-space-name]").textContent = button.dataset.spaceName;
        maintenanceModal.querySelector("textarea").value = "";
        // Upcoming bookings of the space stay valid
        const upcoming = Number(button.dataset.upcoming) || 0;
        const upcomingNote = maintenanceModal.querySelector("[data-upcoming-note]");

        upcomingNote.hidden = upcoming === 0;
        upcomingNote.textContent = upcoming === 1 ? "1 upcoming booking stays valid." : upcoming + " upcoming bookings stay valid.";
    });
}

const renameZoneModal = document.getElementById("renameZoneModal");

if (renameZoneModal) {
    renameZoneModal.addEventListener("show.bs.modal", function (event) {
        const button = event.relatedTarget;

        renameZoneModal.querySelector("[data-zone-id]").value = button.dataset.zoneId;
        renameZoneModal.querySelector("[data-zone-name]").value = button.dataset.zoneName;
    });
}

// ----- Space form: a desk is for one person -----
const spaceForm = document.querySelector("[data-space-form]");

if (spaceForm) {
    const capacity = spaceForm.querySelector("[data-space-capacity]");
    const deskNote = spaceForm.querySelector("[data-desk-note]");

    function updateCapacity() {
        const isDesk = spaceForm.querySelector("[data-space-type]:checked")?.value === "Desk";

        if (isDesk) {
            capacity.value = 1;
        }
        capacity.readOnly = isDesk;
        deskNote.hidden = !isDesk;
    }

    spaceForm.querySelectorAll("[data-space-type]").forEach(function (radio) {
        radio.addEventListener("change", updateCapacity);
    });
    updateCapacity();
}

// ----- Bookings: fill the cancel and move modals with the clicked booking -----
const cancelModal = document.getElementById("cancelModal");

if (cancelModal) {
    cancelModal.addEventListener("show.bs.modal", function (event) {
        const button = event.relatedTarget;

        cancelModal.querySelector("[data-booking-id]").value = button.dataset.bookingId;
        cancelModal.querySelector("[data-booking-text]").textContent = button.dataset.bookingText;
        cancelModal.querySelector("[data-amount]").textContent = button.dataset.amount;
        cancelModal.querySelector("textarea").value = "";
    });
}

const moveModal = document.getElementById("moveModal");

if (moveModal) {
    const select = moveModal.querySelector("[data-move-options]");
    const submit = moveModal.querySelector("[data-move-submit]");

    moveModal.addEventListener("show.bs.modal", async function (event) {
        const button = event.relatedTarget;

        moveModal.querySelector("[data-booking-id]").value = button.dataset.bookingId;
        moveModal.querySelector("[data-space-name]").textContent = button.dataset.spaceName;
        moveModal.querySelector("[data-booking-text]").textContent = button.dataset.bookingText;

        select.innerHTML = "";
        select.add(new Option("Loading...", ""));
        select.disabled = true;
        submit.disabled = true;

        // Free spaces of the same type, grouped by zone
        const response = await fetch(button.dataset.optionsUrl);
        const spaces = response.ok ? await response.json() : [];
        const groups = {};

        select.innerHTML = "";
        select.add(new Option(spaces.length > 0 ? "Choose a free space" : "No free space for this time", ""));

        spaces.forEach(function (space) {
            const zone = space.zoneName || "Other";

            if (!groups[zone]) {
                groups[zone] = document.createElement("optgroup");
                groups[zone].label = zone;
                select.append(groups[zone]);
            }
            groups[zone].append(new Option(space.name, space.id));
        });

        select.disabled = spaces.length === 0;
        submit.disabled = spaces.length === 0;
    });
}

// Change desk modal on the subscribers page
const deskModal = document.getElementById("deskModal");

if (deskModal) {
    const select = deskModal.querySelector("[data-desk-options]");
    const submit = deskModal.querySelector("[data-desk-submit]");

    deskModal.addEventListener("show.bs.modal", async function (event) {
        const button = event.relatedTarget;
        const zone = button.dataset.zoneName;

        deskModal.querySelector("[data-allocation-id]").value = button.dataset.allocationId;
        deskModal.querySelector("[data-desk-text]").textContent = zone ? button.dataset.deskName + " · " + zone : button.dataset.deskName;
        deskModal.querySelector("[data-desk-name]").textContent = button.dataset.deskName;
        deskModal.querySelector("[data-subscription-text]").textContent = button.dataset.subscriptionText;

        select.innerHTML = "";
        select.add(new Option("Loading...", ""));
        select.disabled = true;
        submit.disabled = true;

        // Desks free for the whole period, grouped by zone
        const response = await fetch(button.dataset.optionsUrl);
        const desks = response.ok ? await response.json() : [];
        const groups = {};

        select.innerHTML = "";
        select.add(new Option(desks.length > 0 ? "Choose a free desk" : "No free desk for this period", ""));

        desks.forEach(function (desk) {
            const zoneName = desk.zoneName || "Other";

            if (!groups[zoneName]) {
                groups[zoneName] = document.createElement("optgroup");
                groups[zoneName].label = zoneName;
                select.append(groups[zoneName]);
            }
            groups[zoneName].append(new Option(desk.name, desk.id));
        });

        select.disabled = desks.length === 0;
        submit.disabled = desks.length === 0;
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
            if (key === "months") {
                value = value === "1" ? "1 month" : value + " months";
            }
            if (key === "price") {
                value = Number(value || 0).toLocaleString("en-US", { maximumFractionDigits: 2 });
            }

            const target = packagePreview.querySelector('[data-preview="' + key + '"]');
            target.textContent = value;

            // Entitlement rows show only when above 0
            const row = packagePreview.querySelector('[data-preview-row="' + key + '"]');
            if (row) {
                row.classList.toggle("d-none", !(Number(value) > 0));
            }
        });
    }

    packageForm.addEventListener("input", updatePackagePreview);
    updatePackagePreview();
}
