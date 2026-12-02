// [Required] does not work for a checkbox, so data-val-mustaccept checks it here
$.validator.addMethod("mustaccept", function (value, element) {
    return element.checked;
});
$.validator.unobtrusive.adapters.addBool("mustaccept");

// Tom Select hides the real select, so hidden selects with Tom Select are still checked
$.validator.setDefaults({
    ignore: ":hidden:not(.tomselected)"
});

// Check the select again when a new option is chosen
$(document).on("change", "select.tomselected", function () {
    if ($(this.form).data("validator")) {
        $(this).valid();
    }
});
