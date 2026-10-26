// Add card form: input masks (IMask), card brand and the card preview
const cardForm = document.querySelector("[data-card-form]");

if (cardForm) {
    const numberInput = cardForm.querySelector("[name=CardNumber]");
    const expiryInput = cardForm.querySelector("[name=Expiry]");
    const cvcInput = cardForm.querySelector("[name=Cvc]");
    const nameInput = cardForm.querySelector("[name=HolderName]");
    const brandLabel = cardForm.querySelector("[data-card-brand]");
    const preview = document.querySelector("[data-card-preview]");

    // Supported brands by the first digits
    function findBrand(digits) {
        if (/^4/.test(digits)) {
            return "Visa";
        }
        if (/^(5[1-5]|2(2[2-9]|[3-6]|7[0-2]))/.test(digits)) {
            return "Mastercard";
        }
        if (/^(9792|65)/.test(digits)) {
            return "Troy";
        }
        return "";
    }

    const numberMask = IMask(numberInput, { mask: "0000 0000 0000 0000" });
    const cvcMask = IMask(cvcInput, { mask: "000" });
    const expiryMask = IMask(expiryInput, {
        mask: "MM/YY",
        blocks: {
            MM: { mask: IMask.MaskedRange, from: 1, to: 12, maxLength: 2 },
            YY: { mask: IMask.MaskedRange, from: 0, to: 99, maxLength: 2 }
        }
    });

    function update() {
        const digits = numberMask.unmaskedValue;
        const brand = findBrand(digits);
        brandLabel.textContent = brand;
        brandLabel.hidden = brand === "";

        if (preview) {
            preview.querySelector("[data-preview-number]").textContent = numberMask.value || "•••• •••• •••• ••••";
            preview.querySelector("[data-preview-name]").textContent = nameInput.value.toUpperCase() || "NAME SURNAME";
            preview.querySelector("[data-preview-expiry]").textContent = expiryMask.value || "MM/YY";
            preview.querySelector("[data-preview-brand]").textContent = brand;
        }
    }

    [numberInput, expiryInput, nameInput].forEach(function (input) {
        input.addEventListener("input", update);
    });
    update();
}
