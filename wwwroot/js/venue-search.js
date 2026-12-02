// Venue search: the "All filters" drawer and the space types (district lists are in script.js)
// Copies one filter field to the other (search bar <-> drawer)
function copyFilter(source, target) {
    // Space type boxes (drawer cards and search bar menu)
    if (target.type === "checkbox") {
        target.checked = source.checked;
        return;
    }

    if (target._flatpickr) {
        target._flatpickr.setDate(source.value, false);
        return;
    }

    if (target.dataset.districtFor) {
        filterDistricts(document.getElementById(target.dataset.districtFor), target);

        // Only the chosen city's districts are in the list
        const option = Array.from(target.options).find(function (o) {
            return o.value === source.value;
        });
        target.value = option ? option.value : "";
        refreshSelect(target);
        return;
    }

    target.value = source.value;
    refreshSelect(target);
}

const filterDrawer = document.querySelector("[data-filter-drawer]");

if (filterDrawer) {
    const drawerFields = filterDrawer.querySelectorAll("[data-copy-to]");

    // The drawer opens with the values of the search bar
    filterDrawer.addEventListener("show.bs.offcanvas", function () {
        drawerFields.forEach(function (field) {
            copyFilter(document.getElementById(field.dataset.copyTo), field);
        });
    });

    // "Apply filters" puts the drawer values into the search bar before sending
    filterDrawer.closest("form").addEventListener("submit", function (event) {
        if (event.submitter && event.submitter.hasAttribute("data-apply-filter-drawer")) {
            drawerFields.forEach(function (field) {
                copyFilter(field, document.getElementById(field.dataset.copyTo));
            });
        }
    });
}

// Space types: more than one can be chosen; "Any type" clears the others, no choice = "Any type"
document.querySelectorAll("[data-type-group]").forEach(function (group) {
    const anyBox = group.querySelector("[data-any-type]");
    const typeBoxes = Array.from(group.querySelectorAll("input[type=checkbox]:not([data-any-type])"));
    const summary = group.querySelector("[data-type-summary]");

    function updateSummary() {
        if (!summary) {
            return;
        }
        const checked = typeBoxes.filter(function (box) {
            return box.checked;
        });
        if (checked.length === 0) {
            summary.textContent = "Any type";
        } else if (checked.length === 1) {
            summary.textContent = checked[0].dataset.typeText;
        } else {
            summary.textContent = checked.length + " types";
        }
    }

    anyBox.addEventListener("change", function () {
        if (anyBox.checked) {
            typeBoxes.forEach(function (box) {
                box.checked = false;
            });
        } else if (!typeBoxes.some(function (box) { return box.checked; })) {
            anyBox.checked = true;
        }
        updateSummary();
    });

    typeBoxes.forEach(function (box) {
        box.addEventListener("change", function () {
            anyBox.checked = !typeBoxes.some(function (other) {
                return other.checked;
            });
            updateSummary();
        });
    });
});
