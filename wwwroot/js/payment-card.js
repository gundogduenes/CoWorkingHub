// Card fields: input masks (IMask), card brand and the card picker, also used by booking.js
// Supported brands by the first digits
function findCardBrand(digits) {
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

// Masks for the number, expiry and CVC inputs
function maskCardFields(numberInput, expiryInput, cvcInput) {
    IMask(cvcInput, { mask: "000" });

    return {
        number: IMask(numberInput, { mask: "0000 0000 0000 0000" }),
        expiry: IMask(expiryInput, {
            mask: "MM/YY",
            blocks: {
                MM: { mask: IMask.MaskedRange, from: 1, to: 12, maxLength: 2 },
                YY: { mask: IMask.MaskedRange, from: 0, to: 99, maxLength: 2 }
            }
        })
    };
}

// Card picker (booking, company package): the chosen row is copied into the button
document.querySelectorAll("[data-card-select]").forEach(function (picker) {
    const cardButton = picker.querySelector("[data-card-select-button]");
    const cardInput = picker.querySelector("[name=PaymentMethodId]");

    picker.querySelectorAll("[data-card-id]").forEach(function (item) {
        item.addEventListener("click", function () {
            cardInput.value = item.dataset.cardId;
            cardButton.innerHTML = item.innerHTML;
            picker.querySelectorAll("[data-card-id]").forEach(function (other) {
                other.classList.toggle("active", other === item);
            });
        });
    });
});

// Add card form: card brand and the card preview
const cardForm = document.querySelector("[data-card-form]");

if (cardForm) {
    const numberInput = cardForm.querySelector("[name=CardNumber]");
    const expiryInput = cardForm.querySelector("[name=Expiry]");
    const nameInput = cardForm.querySelector("[name=HolderName]");
    const brandLabel = cardForm.querySelector("[data-card-brand]");
    const preview = document.querySelector("[data-card-preview]");
    const masks = maskCardFields(numberInput, expiryInput, cardForm.querySelector("[name=Cvc]"));

    function update() {
        const brand = findCardBrand(masks.number.unmaskedValue);
        brandLabel.textContent = brand;
        brandLabel.hidden = brand === "";

        if (preview) {
            preview.querySelector("[data-preview-number]").textContent = masks.number.value || "•••• •••• •••• ••••";
            preview.querySelector("[data-preview-name]").textContent = nameInput.value.toUpperCase() || "NAME SURNAME";
            preview.querySelector("[data-preview-expiry]").textContent = masks.expiry.value || "MM/YY";
            preview.querySelector("[data-preview-brand]").textContent = brand;
        }
    }

    [numberInput, expiryInput, nameInput].forEach(function (input) {
        input.addEventListener("input", update);
    });
    update();
}
