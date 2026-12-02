// Company panel, spending: show the bookings and stats of one member
const memberFilter = document.querySelector("[data-member-filter]");

if (memberFilter) {
    const memberButton = memberFilter.querySelector("[data-member-button]");
    const memberLabel = memberFilter.querySelector("[data-member-label]");

    function showMember(userId) {
        const option = memberFilter.querySelector("input[value='" + userId + "']");
        if (!option) {
            return;
        }

        option.checked = true;
        memberLabel.textContent = option.dataset.name;
        memberButton.classList.toggle("is-set", userId !== "");

        let shown = 0;
        document.querySelectorAll("[data-member-row]").forEach(function (row) {
            row.hidden = userId !== "" && row.dataset.memberRow !== userId;
            if (!row.hidden) {
                shown++;
            }
        });

        // No rows left: show the empty message instead of the table
        document.querySelector("[data-member-table]").hidden = shown === 0;
        document.querySelector("[data-member-empty]").hidden = shown > 0;
        document.querySelector("[data-member-empty-name]").textContent = option.dataset.name;

        // The stat cards show the chosen member, or everyone
        document.querySelectorAll("[data-stat]").forEach(function (stat) {
            stat.textContent = option.dataset[stat.dataset.stat];
        });
    }

    memberFilter.querySelectorAll("input[type=radio]").forEach(function (radio) {
        radio.addEventListener("change", function () {
            showMember(radio.value);
            bootstrap.Dropdown.getOrCreateInstance(memberButton).hide();
        });
    });

    // A count in the By member tab opens the Bookings tab for that member
    document.querySelectorAll("[data-show-member]").forEach(function (button) {
        button.addEventListener("click", function () {
            showMember(button.dataset.showMember);
            bootstrap.Tab.getOrCreateInstance(document.querySelector("[data-bs-target='#spending-bookings']")).show();
        });
    });

    // Coming from the Members page with ?member=
    const member = new URLSearchParams(window.location.search).get("member");
    if (member && memberFilter.querySelector("input[value='" + member + "']")) {
        showMember(member);
        bootstrap.Tab.getOrCreateInstance(document.querySelector("[data-bs-target='#spending-bookings']")).show();
    }
}
