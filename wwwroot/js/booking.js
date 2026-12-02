// Booking page: date picker, hour blocks, new card and the price summary
const bookingForm = document.querySelector("[data-booking-form=true]");
const dateInput = document.querySelector("[data-booking-date]");

// Shared by the hourly booking and the office rental summaries
function money(amount) {
    return "₺" + amount.toLocaleString("en-US", { maximumFractionDigits: 2 });
}

// Price summary next to the form; with company payment the personal payment fields hide
function showSummary(form, summary) {
    const submitButton = document.querySelector("[data-booking-submit]");
    const personalTotal = form.querySelector("[data-personal-total]");

    document.querySelectorAll("[data-personal-pay]").forEach(function (element) {
        element.hidden = summary.byCompany;
    });

    document.querySelector("[data-summary-time]").textContent = summary.time;
    document.querySelector("[data-subtotal-label]").textContent = summary.subtotalLabel;
    document.querySelector("[data-subtotal]").textContent = summary.subtotal;
    document.querySelector("[data-summary-total]").textContent = summary.total;
    document.querySelector("[data-total-label]").textContent = summary.byCompany ? form.dataset.companyName + " pays" : "Total";
    submitButton.textContent = summary.byCompany ? summary.companyButton : "Confirm and pay";
    submitButton.disabled = summary.personalAmount === null;
    if (personalTotal) {
        personalTotal.textContent = summary.personalAmount === null ? "Your saved cards" : "Pay " + money(summary.personalAmount);
    }
}

// Days the venue is closed can't be picked (moreDatesPicker comes from date-filter.js)
if (dateInput) {
    const closedDays = dateInput.dataset.closedDays
        ? dateInput.dataset.closedDays.split(",").map(Number)
        : [];

    moreDatesPicker(dateInput, document.querySelector("[data-date-more]"), [
        function (date) {
            return closedDays.includes(date.getDay());
        }
    ]);
}

if (bookingForm) {
    const price = Number(bookingForm.dataset.price);
    const minHours = Number(bookingForm.dataset.minHours) || 1;
    const maxHours = Number(bookingForm.dataset.maxHours) || 24;
    const buttons = Array.from(bookingForm.querySelectorAll("[data-hour]"));
    const startInput = bookingForm.querySelector("[name=StartHour]");
    const hoursInput = bookingForm.querySelector("[name=Hours]");
    const companyChoice = bookingForm.querySelector("[name=PayWithCompany][value=true]");
    const packageHours = Number(bookingForm.dataset.packageHours || 0);
    const companyFree = bookingForm.dataset.companyFree === "true";
    const packageSummary = document.querySelector("[data-package-summary]");
    const cancelNote = document.querySelector("[data-cancel-note]");
    const priceText = document.querySelector("[data-subtotal-label]").textContent;

    // Indexes of the first and the last chosen hour block
    let start = null;
    let end = null;
    // true after a start click: the next later click sets the end.
    // false when the time is complete: the next click starts a new time.
    let pickingEnd = false;

    function hourText(hour) {
        return String(hour % 24).padStart(2, "0") + ":00";
    }

    function hourOf(index) {
        return Number(buttons[index].dataset.hour);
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

    // A later block makes the chosen time longer
    function canExtend(index) {
        if (!pickingEnd || start === null || index < start) {
            return false;
        }
        const hours = index - start + 1;
        return hours >= minHours && hours <= maxHours && hours <= freeRun(start);
    }

    function render() {
        buttons.forEach(function (button, i) {
            button.disabled = !canStart(i) && !canExtend(i);
            button.classList.toggle("is-selected", start !== null && i >= start && i <= end);
        });

        const hours = start === null ? 0 : end - start + 1;
        startInput.value = start === null ? "" : buttons[start].dataset.hour;
        hoursInput.value = hours || "";

        // Company payment: package hours first, a company desk is free
        const byCompany = companyChoice !== null && companyChoice.checked;
        const covered = byCompany && !companyFree ? Math.min(hours, packageHours) : 0;
        const total = byCompany && companyFree ? 0 : price * (hours - covered);

        showSummary(bookingForm, {
            byCompany: byCompany,
            time: hours ? hourText(hourOf(start)) + " - " + hourText(hourOf(end) + 1) : "-",
            subtotalLabel: hours ? money(price) + " × " + (hours === 1 ? "1 hour" : hours + " hours") : priceText,
            subtotal: hours ? money(price * hours) : "-",
            total: hours ? (total === 0 && byCompany ? "Free" : money(total)) : "-",
            companyButton: "Confirm booking",
            personalAmount: hours ? price * hours : null
        });

        packageSummary.hidden = covered === 0;
        packageSummary.querySelector("[data-covered-label]").textContent = covered + " h from package";
        packageSummary.querySelector("[data-covered]").textContent = "-" + money(price * covered);

        // Free cancellation deadline: start time minus the free hours
        if (hours) {
            const deadline = new Date(cancelNote.dataset.date + "T00:00:00");
            deadline.setHours(hourOf(start) - Number(cancelNote.dataset.freeHours));
            const day = deadline.toLocaleDateString("en-GB", { day: "numeric", month: "short" });
            cancelNote.textContent = deadline > new Date()
                ? "Free cancellation until " + day + ", " + hourText(deadline.getHours()) + ". " + cancelNote.dataset.refund
                : "No free cancellation for this time. " + cancelNote.dataset.refund;
        }
    }

    bookingForm.querySelectorAll("[name=PayWithCompany]").forEach(function (radio) {
        radio.addEventListener("change", render);
    });

    buttons.forEach(function (button, i) {
        button.addEventListener("click", function () {
            if (canExtend(i) && i !== start) {
                end = i;
                pickingEnd = false;
            } else if (canStart(i)) {
                start = i;
                end = i + minHours - 1;
                pickingEnd = true;
            }
            render();
        });
    });

    // After a failed post the server sends the old choice back
    if (startInput.value && hoursInput.value) {
        start = buttons.findIndex(function (button) {
            return button.dataset.hour === startInput.value;
        });
        end = start + Number(hoursInput.value) - 1;
        if (start === -1 || end >= buttons.length) {
            start = null;
            end = null;
        }
    }
    render();
}

// Private office rental: the chosen months set the end date and the total
const rentForm = document.querySelector("[data-rent-form=true]");

if (rentForm) {
    const monthlyPrice = Number(rentForm.dataset.monthlyPrice);
    const monthInputs = rentForm.querySelectorAll("[name=Months]");
    const companyChoice = rentForm.querySelector("[name=PayWithCompany][value=true]");

    function render() {
        const checked = rentForm.querySelector("[name=Months]:checked");
        const months = checked ? Number(checked.value) : 0;
        const total = monthlyPrice * months;

        showSummary(rentForm, {
            byCompany: companyChoice !== null && companyChoice.checked,
            time: checked ? checked.dataset.endDate : "-",
            subtotalLabel: money(monthlyPrice) + " × " + (months === 1 ? "1 month" : months + " months"),
            subtotal: months ? money(total) : "-",
            total: months ? money(total) : "-",
            companyButton: "Confirm rental",
            personalAmount: months ? total : null
        });
    }

    monthInputs.forEach(function (input) {
        input.addEventListener("change", render);
    });
    rentForm.querySelectorAll("[name=PayWithCompany]").forEach(function (radio) {
        radio.addEventListener("change", render);
    });
    render();
}

// Payment: saved card (select) or new card (fields), only the chosen one is posted
const newCard = document.querySelector("[data-new-card]");

if (newCard) {
    const savedCard = document.querySelector("[data-saved-card]");
    const cardChoices = document.querySelectorAll("[data-card-choice]");
    const companyRadio = document.querySelector("[name=PayWithCompany][value=true]");
    const brandText = newCard.querySelector("[data-card-brand]");
    // Masks and brand come from payment-card.js
    const masks = maskCardFields(
        newCard.querySelector("[name='NewCard.CardNumber']"),
        newCard.querySelector("[name='NewCard.Expiry']"),
        newCard.querySelector("[name='NewCard.Cvc']")
    );

    function updateCardFields() {
        const byCompany = companyRadio !== null && companyRadio.checked;
        const useNew = savedCard === null || document.querySelector("[data-card-choice][value=new]").checked;

        if (savedCard) {
            savedCard.hidden = useNew;
            savedCard.querySelector("[name=PaymentMethodId]").disabled = useNew || byCompany;
            savedCard.querySelector("[data-card-select-button]").disabled = useNew || byCompany;
        }
        newCard.hidden = !useNew;
        newCard.querySelectorAll("input").forEach(function (input) {
            input.disabled = !useNew || byCompany;
        });
    }

    // Brand shows next to the card number while typing
    function showBrand() {
        const brand = findCardBrand(masks.number.unmaskedValue);
        brandText.innerHTML = brand || "<i class=\"bi bi-credit-card\" aria-hidden=\"true\"></i>";
    }
    masks.number.on("accept", showBrand);
    showBrand();

    cardChoices.forEach(function (choice) {
        choice.addEventListener("change", updateCardFields);
    });
    document.querySelectorAll("[name=PayWithCompany]").forEach(function (radio) {
        radio.addEventListener("change", updateCardFields);
    });
    updateCardFields();
}
