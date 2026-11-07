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

        if (!valid) {
            toast.fire({ icon: "error", title: "Please fix the highlighted fields.", timer: 6000 });
            return;
        }

        toast.fire({ icon: "success", title: "Thanks, " + fullName.value.trim() + "! We received your message and will get back to you soon.", timer: 4000 });
        contactForm.reset();
        document.getElementById("typeIndividual").checked = true;
    });
}

// Confirm dialog (form[data-confirm])
document.querySelectorAll("form[data-confirm]").forEach(function (form) {
    form.addEventListener("submit", function (event) {
        if (form.dataset.confirmed === "true") {
            return;
        }

        event.preventDefault();

        // Red button for actions that remove or end something
        const danger = form.hasAttribute("data-confirm-danger");
        Swal.fire({
            title: (form.dataset.confirmTitle || "Are you sure") + "?",
            text: form.dataset.confirm,
            icon: danger ? "warning" : "question",
            iconColor: danger ? "#dc3545" : "#d95f00",
            showCancelButton: true,
            confirmButtonText: form.dataset.confirmTitle || "Yes, continue",
            cancelButtonText: "Cancel",
            reverseButtons: true,
            buttonsStyling: false,
            customClass: {
                confirmButton: danger ? "btn btn-danger" : "btn btn-dark",
                cancelButton: "btn btn-light border"
            }
        }).then(function (result) {
            if (result.isConfirmed) {
                form.dataset.confirmed = "true";
                form.requestSubmit();
            }
        });
    });
});

// Success and error messages from the server (_ToastMessages)
const toast = Swal.mixin({
    toast: true,
    position: "top-end",
    showConfirmButton: false,
    timerProgressBar: true,
    didOpen: function (popup) {
        popup.addEventListener("mouseenter", Swal.stopTimer);
        popup.addEventListener("mouseleave", Swal.resumeTimer);
    }
});

document.querySelectorAll("[data-toast]").forEach(function (message) {
    const success = message.dataset.toast === "success";
    toast.fire({
        icon: success ? "success" : "error",
        title: message.dataset.toastText,
        timer: success ? 4000 : 6000
    });
});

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

// Mobile filter panel stays open after the page reloads
document.querySelectorAll("[data-remember-open]").forEach(function (panel) {
    const key = "open-" + panel.id;

    try {
        if (sessionStorage.getItem(key) === "1") {
            panel.classList.add("show");
            document.querySelector('[data-bs-target="#' + panel.id + '"]')?.setAttribute("aria-expanded", "true");
        }
    } catch (e) { }

    panel.addEventListener("shown.bs.collapse", function () {
        try { sessionStorage.setItem(key, "1"); } catch (e) { }
    });

    panel.addEventListener("hidden.bs.collapse", function () {
        try { sessionStorage.removeItem(key); } catch (e) { }
    });
});

// Select or radio that submits its form on change (venue picker, venue filters)
document.querySelectorAll("[data-submit-on-change]").forEach(function (input) {
    input.addEventListener("change", function () {
        input.form.submit();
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
