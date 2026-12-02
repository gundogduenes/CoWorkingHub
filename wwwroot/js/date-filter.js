// Flatpickr dates: the list filters and the "More" calendar next to the day chips
document.querySelectorAll("[data-date-filter]").forEach(function (input) {
    flatpickr(input, {
        dateFormat: "Y-m-d",
        altInput: true,
        altFormat: "j M Y",
        altInputClass: input.className,
        disableMobile: true,
        // The calendar lines up with the whole field (icon included) so it fits on phones
        positionElement: input.closest(".input-group") || undefined,
        minDate: input.dataset.minDate || null,
        maxDate: input.dataset.maxDate || null,
        locale: { firstDayOfWeek: 1 }
    });
});

// Day chips (venue page, booking page): the calendar opens under the "More" chip and a chosen day reloads the page
function moreDatesPicker(input, moreButton, disable) {
    const picker = flatpickr(input, {
        dateFormat: "Y-m-d",
        minDate: input.dataset.minDate,
        maxDate: input.dataset.maxDate,
        clickOpens: false,
        positionElement: moreButton,
        position: "below right",
        disableMobile: true,
        locale: { firstDayOfWeek: 1 },
        disable: disable,
        onChange: function () {
            input.form.submit();
        }
    });

    moreButton.addEventListener("click", function () {
        picker.open();
    });
}
