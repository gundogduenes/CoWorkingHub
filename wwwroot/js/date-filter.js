// Date inputs of the list filters (Flatpickr)
document.querySelectorAll("[data-date-filter]").forEach(function (input) {
    flatpickr(input, {
        dateFormat: "Y-m-d",
        altInput: true,
        altFormat: "j M Y",
        disableMobile: true,
        locale: { firstDayOfWeek: 1 }
    });
});
