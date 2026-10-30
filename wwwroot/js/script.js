// Small helpers used across the pages. Pages also work without JS.

// Date fields: with data-min-today, past dates cannot be picked
document.querySelectorAll("input[type=date][data-min-today]").forEach(function (input) {
    const now = new Date();
    const today = now.getFullYear() + "-" + String(now.getMonth() + 1).padStart(2, "0") + "-" + String(now.getDate()).padStart(2, "0");
    input.min = today;

    if (input.value === "") {
        input.value = today;
    }
});

// Contact form check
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

// Confirm dialog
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
            confirmModal.querySelector("[data-confirm-title]").textContent = (form.dataset.confirmTitle || "Are you sure") + "?";
            confirmModal.querySelector("[data-confirm-text]").textContent = form.dataset.confirm;

            // Red icon and button for actions that remove or end something
            const danger = form.hasAttribute("data-confirm-danger");
            const icon = confirmModal.querySelector("[data-confirm-icon]");
            const ok = confirmModal.querySelector("[data-confirm-ok]");

            icon.classList.toggle("bg-danger-subtle", danger);
            icon.classList.toggle("text-danger", danger);
            icon.querySelector("i").className = danger ? "bi bi-exclamation-lg" : "bi bi-question-lg";
            ok.className = danger ? "btn btn-danger" : "btn btn-dark";
            ok.textContent = form.dataset.confirmTitle || "Yes, continue";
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

// Password strength (length, uppercase, digit, symbol)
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

// City -> district list (data-district-for, data-source)
document.querySelectorAll("select[data-district-for]").forEach(function (districtSelect) {
    const citySelect = document.getElementById(districtSelect.dataset.districtFor);
    let districtsByCode = null;

    if (!citySelect) {
        return;
    }

    citySelect.addEventListener("change", async function () {
        const code = citySelect.selectedOptions[0]?.dataset.code;

        // Loaded once
        if (code && !districtsByCode) {
            const response = await fetch(districtSelect.dataset.source);
            districtsByCode = await response.json();
        }

        // Another city may have been picked meanwhile
        if (code !== citySelect.selectedOptions[0]?.dataset.code) {
            return;
        }

        // Keep only the first "Choose a district" option
        districtSelect.length = 1;
        districtSelect.disabled = !code;

        (districtsByCode?.[code] || []).forEach(function (name) {
            districtSelect.add(new Option(name, name));
        });
    });
});

// Select that submits its form on change (venue picker)
document.querySelectorAll("[data-submit-on-change]").forEach(function (select) {
    select.addEventListener("change", function () {
        select.form.submit();
    });
});

// Amenity dropdown on venue search: the button shows the ticked items
document.querySelectorAll("[data-amenity-text]").forEach(function (button) {
    const boxes = button.parentElement.querySelectorAll("input[type=checkbox]");

    boxes.forEach(function (box) {
        box.addEventListener("change", function () {
            const names = Array.from(boxes).filter(b => b.checked).map(b => b.value);
            button.textContent = names.length > 0 ? names.join(", ") : "Any";
        });
    });
});

// Bell menu: marks everything read when it opens, dims the page on mobile
document.querySelectorAll("[data-notif-dropdown]").forEach(function (dropdown) {
    dropdown.addEventListener("shown.bs.dropdown", function () {
        document.body.classList.add("notif-open");

        if (document.querySelector("[data-notif-badge]") === null) {
            return;
        }

        const form = dropdown.querySelector("[data-notif-read]");
        fetch(form.action, {
            method: "POST",
            headers: { RequestVerificationToken: form.querySelector("[name=__RequestVerificationToken]").value }
        }).then(function (response) {
            if (response.ok) {
                document.querySelectorAll("[data-notif-badge]").forEach(function (badge) {
                    badge.remove();
                });
            }
        });
    });

    dropdown.addEventListener("hidden.bs.dropdown", function () {
        document.body.classList.remove("notif-open");
    });
});
