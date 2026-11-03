// Booking page: date picker, check-in and check-out hours, new card and the price summary
const bookingForm = document.querySelector("[data-booking-form]");
const dateInput = document.querySelector("[data-booking-date]");

if (dateInput) {
    const closedDays = dateInput.dataset.closedDays
        ? dateInput.dataset.closedDays.split(",").map(Number)
        : [];

    flatpickr(dateInput, {
        dateFormat: "Y-m-d",
        altInput: true,
        altFormat: "D, j M Y",
        minDate: dateInput.dataset.minDate,
        maxDate: dateInput.dataset.maxDate,
        disableMobile: true,
        locale: { firstDayOfWeek: 1 },
        disable: [
            function (date) {
                return closedDays.includes(date.getDay());
            }
        ],
        onChange: function () {
            dateInput.form.submit();
        }
    });
}

if (bookingForm) {
    const price = Number(bookingForm.dataset.price);
    const minHours = Number(bookingForm.dataset.minHours);
    const maxHours = Number(bookingForm.dataset.maxHours) || 24;
    const buttons = Array.from(bookingForm.querySelectorAll("[data-hour]"));
    const startInput = bookingForm.querySelector("[name=StartHour]");
    const hoursInput = bookingForm.querySelector("[name=Hours]");
    const startBox = bookingForm.querySelector("[data-start-box]");
    const endBox = bookingForm.querySelector("[data-end-box]");
    const summaryTime = document.querySelector("[data-summary-time]");
    const summaryHours = document.querySelector("[data-summary-hours]");
    const summaryTotal = document.querySelector("[data-summary-total]");
    const submitButton = document.querySelector("[data-booking-submit]");
    const companyChoice = bookingForm.querySelector("[name=PayWithCompany][value=true]");
    const packageHours = Number(bookingForm.dataset.packageHours || 0);
    const companyFree = bookingForm.dataset.companyFree === "true";
    const packageSummary = document.querySelector("[data-package-summary]");
    const totalLabel = document.querySelector("[data-total-label]");

    // Indexes of the chosen check-in and check-out buttons
    let start = null;
    let end = null;

    function label(index) {
        return buttons[index].textContent.trim();
    }

    // Free hours in a row from this button
    function freeRun(index) {
        let count = 0;
        for (let i = index; i < buttons.length && buttons[i].dataset.free === "true"; i++) {
            count++;
        }
        return count;
    }

    function canStart(index) {
        return buttons[index].dataset.free === "true" && freeRun(index) >= minHours;
    }

    function canEnd(index) {
        if (start === null || end !== null) {
            return false;
        }
        const hours = index - start;
        return hours >= minHours && hours <= maxHours && hours <= freeRun(start);
    }

    function money(amount) {
        return "₺" + amount.toLocaleString("en-US", { maximumFractionDigits: 2 });
    }

    function render() {
        buttons.forEach(function (button, i) {
            button.disabled = !canStart(i) && !canEnd(i) && i !== start && i !== end;
            button.classList.toggle("is-start", i === start);
            button.classList.toggle("is-end", i === end);
            button.classList.toggle("in-range", end !== null && i > start && i < end);
        });

        const hours = end === null ? 0 : end - start;
        startInput.value = start === null ? "" : buttons[start].dataset.hour;
        hoursInput.value = hours || "";

        startBox.querySelector("strong").textContent = start === null ? "--:--" : label(start);
        endBox.querySelector("strong").textContent = end === null ? "--:--" : label(end);
        startBox.classList.toggle("is-active", start === null || end !== null);
        endBox.classList.toggle("is-active", start !== null && end === null);

        // Company payment: package hours first, a company desk is free
        const byCompany = companyChoice !== null && companyChoice.checked;
        const covered = byCompany && !companyFree ? Math.min(hours, packageHours) : 0;
        const total = byCompany && companyFree ? 0 : price * (hours - covered);

        document.querySelectorAll("[data-personal-pay]").forEach(function (element) {
            element.hidden = byCompany;
        });
        bookingForm.querySelectorAll("[name=PaymentMethodId]").forEach(function (radio) {
            radio.disabled = byCompany;
        });

        packageSummary.hidden = covered === 0;
        packageSummary.querySelector("[data-subtotal-label]").textContent = money(price) + " × " + (hours === 1 ? "1 hour" : hours + " hours");
        packageSummary.querySelector("[data-subtotal]").textContent = money(price * hours);
        packageSummary.querySelector("[data-covered-label]").textContent = covered + " h from package";
        packageSummary.querySelector("[data-covered]").textContent = "-" + money(price * covered);
        totalLabel.textContent = byCompany ? bookingForm.dataset.companyName + " pays" : "Total";
        submitButton.textContent = byCompany ? "Confirm booking" : "Confirm and pay";

        submitButton.disabled = hours === 0;
        summaryTime.textContent = hours ? label(start) + " - " + label(end) : "-";
        summaryHours.textContent = hours ? (hours === 1 ? "1 hour" : hours + " hours") : "-";
        summaryTotal.textContent = hours ? (total === 0 && byCompany ? "Free" : money(total)) : "-";
    }

    bookingForm.querySelectorAll("[name=PayWithCompany]").forEach(function (radio) {
        radio.addEventListener("change", render);
    });

    buttons.forEach(function (button, i) {
        button.addEventListener("click", function () {
            if (canEnd(i)) {
                end = i;
            } else if (canStart(i)) {
                start = i;
                end = null;
            }
            render();
        });
    });

    // After a failed post the server sends the old choice back
    if (startInput.value && hoursInput.value) {
        start = buttons.findIndex(function (button) {
            return button.dataset.hour === startInput.value;
        });
        end = start + Number(hoursInput.value);
        if (start === -1 || end >= buttons.length) {
            start = null;
            end = null;
        }
    }
    render();
}

// Pay with a new card: the fields post with the booking form
const newCard = document.querySelector("[data-new-card]");

if (newCard) {
    const holderInput = newCard.querySelector("[name='NewCard.HolderName']");
    const numberMask = IMask(newCard.querySelector("[name='NewCard.CardNumber']"), { mask: "0000 0000 0000 0000" });
    const cvcMask = IMask(newCard.querySelector("[name='NewCard.Cvc']"), { mask: "000" });
    const expiryMask = IMask(newCard.querySelector("[name='NewCard.Expiry']"), {
        mask: "MM/YY",
        blocks: {
            MM: { mask: IMask.MaskedRange, from: 1, to: 12, maxLength: 2 },
            YY: { mask: IMask.MaskedRange, from: 0, to: 99, maxLength: 2 }
        }
    });
    const error = newCard.querySelector("[data-new-card-error]");
    const cardList = document.querySelector("[data-card-list]");
    const noCards = document.querySelector("[data-no-cards]");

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
        return "Card";
    }

    newCard.querySelector("[data-new-card-use]").addEventListener("click", function () {
        const digits = numberMask.unmaskedValue;
        const ok = holderInput.value.trim() !== "" && digits.length === 16
            && expiryMask.unmaskedValue.length === 4 && cvcMask.unmaskedValue.length === 3;

        error.hidden = ok;
        if (!ok) {
            return;
        }

        let row = cardList.querySelector("[data-new-card-row]");
        if (!row) {
            row = document.createElement("label");
            row.className = "list-group-item d-flex align-items-center gap-3 px-4 py-3";
            row.dataset.newCardRow = "";
            row.innerHTML =
                "<input class=\"form-check-input mt-0 flex-shrink-0\" type=\"radio\" name=\"PaymentMethodId\" value=\"\" form=\"bookingForm\">" +
                "<span class=\"card-chip bg-dark text-white rounded-2 d-flex align-items-center justify-content-center flex-shrink-0\"></span>" +
                "<span class=\"me-auto\"><strong class=\"d-block\"></strong><span class=\"small text-secondary\"></span></span>" +
                "<span class=\"badge rounded-pill bg-secondary-subtle text-secondary-emphasis\">New</span>";
            cardList.append(row);
        }

        const brand = findBrand(digits);
        row.querySelector(".card-chip").textContent = brand;
        row.querySelector("strong").textContent = brand + " •••• " + digits.slice(-4);
        row.querySelector(".text-secondary").textContent = newCard.querySelector("#SaveCard").checked
            ? "Will be saved"
            : "This booking only";
        row.querySelector("input").checked = true;

        if (noCards) {
            noCards.hidden = true;
        }
        bootstrap.Modal.getInstance(newCard.closest(".modal")).hide();
    });
}
