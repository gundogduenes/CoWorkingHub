// CoWorkingHub: small helpers used across the pages.
// Menu, dropdowns, carousels and the FAQ accordion come from Bootstrap (bootstrap.bundle.js), so they need no code here.
// Rule: JS is only for polish and convenience; pages also work without JS.

// Date fields: with data-min-today, past dates cannot be picked
document.querySelectorAll("input[type=date][data-min-today]").forEach(function (input) {
    const now = new Date();
    const today = now.getFullYear() + "-" + String(now.getMonth() + 1).padStart(2, "0") + "-" + String(now.getDate()).padStart(2, "0");
    input.min = today;

    if (input.value === "") {
        input.value = today;
    }
});

// Contact form: checks the fields, shows an error or success message (not sent to the server)
const contactForm = document.getElementById("contactForm");

if (contactForm) {
    function setError(input, text) {
        const error = input.parentElement.querySelector(".invalid-feedback");
        error.textContent = text;
        input.classList.toggle("is-invalid", text !== "");
        return text === "";
    }

    contactForm.addEventListener("submit", function (event) {
        event.preventDefault();

        const fullName = document.getElementById("fullName");
        const email = document.getElementById("email");
        const phone = document.getElementById("phone");
        const subject = document.getElementById("subject");
        const message = document.getElementById("message");
        const consent = document.getElementById("consent");
        const result = document.getElementById("contactMessage");

        const emailPattern = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
        const phoneDigits = phone.value.replace(/\D/g, "");
        let valid = true;

        valid = setError(fullName, fullName.value.trim().length < 3 ? "Full name must be at least 3 characters." : "") && valid;
        valid = setError(email, !emailPattern.test(email.value.trim()) ? "Enter a valid email address." : "") && valid;
        valid = setError(phone, phoneDigits !== "" && (phoneDigits.length !== 11 || phoneDigits[0] !== "0") ? "Phone number must be 11 digits and start with 0." : "") && valid;
        valid = setError(subject, subject.value === "" ? "Please choose a subject." : "") && valid;
        valid = setError(message, message.value.trim().length < 10 ? "Your message must be at least 10 characters." : "") && valid;

        consent.classList.toggle("is-invalid", !consent.checked);
        valid = consent.checked && valid;

        result.hidden = false;

        if (!valid) {
            result.textContent = "Please fix the highlighted fields.";
            result.className = "alert alert-danger mt-3 mb-0";
            return;
        }

        result.textContent = "Thanks, " + fullName.value.trim() + "! We received your message and will get back to you soon.";
        result.className = "alert alert-success mt-3 mb-0";
        contactForm.reset();
        document.getElementById("typeIndividual").checked = true;
    });
}

// Confirm dialog: a form with data-confirm="Message" asks in the Bootstrap modal (#confirmModal) before submitting
const confirmModal = document.getElementById("confirmModal");

if (confirmModal) {
    const modal = bootstrap.Modal.getOrCreateInstance(confirmModal);
    let pendingForm = null;

    document.querySelectorAll("form[data-confirm]").forEach(function (form) {
        form.addEventListener("submit", function (event) {
            if (form.dataset.confirmed === "true") {
                return;
            }

            event.preventDefault();
            pendingForm = form;
            confirmModal.querySelector("[data-confirm-title]").textContent = form.dataset.confirmTitle || "Are you sure?";
            confirmModal.querySelector("[data-confirm-text]").textContent = form.dataset.confirm;
            modal.show();
        });
    });

    confirmModal.querySelector("[data-confirm-ok]").addEventListener("click", function () {
        if (pendingForm) {
            pendingForm.dataset.confirmed = "true";
            pendingForm.requestSubmit();
        }

        modal.hide();
    });

    confirmModal.addEventListener("hidden.bs.modal", function () {
        pendingForm = null;
    });
}

// Password strength: 4 rules (length, uppercase letter, digit, symbol)
document.querySelectorAll("[data-strength-for]").forEach(function (bar) {
    const input = document.getElementById(bar.dataset.strengthFor);

    if (!input) {
        return;
    }

    input.addEventListener("input", function () {
        const value = input.value;
        let level = 0;

        if (value.length >= 8) level++;
        if (/[A-ZÇĞİÖŞÜ]/.test(value)) level++;
        if (/[0-9]/.test(value)) level++;
        if (/[^A-Za-z0-9]/.test(value)) level++;

        bar.dataset.level = value === "" ? 0 : level;
    });
});
