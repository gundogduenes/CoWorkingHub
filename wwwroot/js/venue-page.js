// Venue page: Show more / Show less for amenities
const amenityList = document.querySelector("[data-amenity-list]");
const amenityToggle = document.querySelector("[data-amenity-toggle]");

if (amenityList && amenityToggle) {
    amenityToggle.addEventListener("click", function () {
        const collapsed = amenityList.classList.toggle("is-collapsed");
        amenityToggle.setAttribute("aria-expanded", collapsed ? "false" : "true");
    });
}

// Venue page: show only the spaces of the chosen zone
const zoneSwitch = document.querySelector("[data-zone-switch]");

if (zoneSwitch) {
    zoneSwitch.querySelectorAll("[data-zone]").forEach(function (button) {
        button.addEventListener("click", function () {
            zoneSwitch.querySelectorAll("[data-zone]").forEach(function (other) {
                other.classList.toggle("active", other === button);
            });
            document.querySelectorAll("[data-zone-item]").forEach(function (item) {
                // "No free spaces" of a zone shows only on that zone's tab
                const isEmptyText = item.dataset.zoneEmpty !== undefined;
                item.hidden = button.dataset.zone === "all" ? isEmptyText : item.dataset.zoneItem !== button.dataset.zone;
            });
        });
    });
}

// Venue page: day chips of the spaces; only the chips that fit in one row stay, "More" opens the calendar
const dateChips = document.querySelector("[data-date-chips]");

if (dateChips) {
    const dateInput = dateChips.querySelector("[data-venue-date]");
    const moreButton = dateChips.querySelector("[data-date-more]");
    const dayChips = Array.from(dateChips.querySelectorAll("[data-day-chip]"));

    function fitChips() {
        dayChips.forEach(function (chip) {
            chip.hidden = false;
        });
        for (let i = dayChips.length - 1; i >= 0 && dateChips.scrollWidth > dateChips.clientWidth; i--) {
            dayChips[i].hidden = true;
        }

        // The chosen day may be one of the hidden chips; then "More" shows as chosen
        const activeHidden = dayChips.some(function (chip) {
            return chip.hidden && chip.classList.contains("is-active");
        });
        const activeShown = dayChips.some(function (chip) {
            return !chip.hidden && chip.classList.contains("is-active");
        });
        moreButton.classList.toggle("is-active", activeHidden || !activeShown);
    }

    // Closed days and days with no free space can't be picked (moreDatesPicker comes from date-filter.js)
    moreDatesPicker(dateInput, moreButton, dateInput.dataset.fullDays ? dateInput.dataset.fullDays.split(",") : []);

    window.addEventListener("resize", fitChips);
    fitChips();
}
