// Cookie notice: the choice is kept for a year in the cookie_consent cookie ("all" or "necessary")
const cookieBar = document.querySelector("[data-cookie-banner]");
const cookieSettings = document.querySelector("template[data-cookie-settings]");

// Browser storage keys that are only kept with "all" (preferences)
const preferenceKeys = ["venues-view"];

function getCookieConsent() {
    const match = document.cookie.match(/(?:^|; )cookie_consent=([^;]*)/);
    return match ? match[1] : null;
}

// Other scripts ask this before they remember a preference
function preferencesAllowed() {
    return getCookieConsent() === "all";
}

function saveCookieConsent(value) {
    const secure = location.protocol === "https:" ? "; Secure" : "";
    document.cookie = "cookie_consent=" + value + "; max-age=" + (60 * 60 * 24 * 365) + "; path=/; SameSite=Lax" + secure;

    // Without consent, forget saved preferences
    if (value !== "all") {
        preferenceKeys.forEach(function (key) {
            try {
                localStorage.removeItem(key);
            } catch (error) { }
        });
    }

    if (cookieBar) {
        cookieBar.remove();
    }
    toast.fire({ icon: "success", title: "Your cookie choice has been saved.", timer: 4000 });
}

// Settings dialog with the saved choice: Reject all, Save choices or Accept all
async function openCookieSettings() {
    const html = document.createElement("div");
    html.append(cookieSettings.content.cloneNode(true));
    const preferences = html.querySelector("[data-cookie-preferences]");
    preferences.checked = preferencesAllowed();

    const result = await dialog.fire({
        title: "Cookie settings",
        html: html,
        showDenyButton: true,
        showCloseButton: true,
        confirmButtonText: "Accept all",
        denyButtonText: "Save choices",
        cancelButtonText: "Reject all",
        customClass: {
            popup: "swal2-form",
            actions: "cookie-dialog-actions",
            confirmButton: "btn btn-primary",
            denyButton: "btn btn-light border",
            cancelButton: "btn btn-outline-primary"
        }
    });

    if (result.isConfirmed) {
        saveCookieConsent("all");
    } else if (result.isDenied) {
        saveCookieConsent(preferences.checked ? "all" : "necessary");
    } else if (result.dismiss === Swal.DismissReason.cancel) {
        saveCookieConsent("necessary");
    }
}

if (cookieSettings) {
    // Accept / Reject in the bar save at once
    document.querySelectorAll("[data-cookie-choice]").forEach(function (button) {
        button.addEventListener("click", function () {
            saveCookieConsent(button.dataset.cookieChoice);
        });
    });

    // Manage in the bar and "Cookie settings" links open the settings
    document.querySelectorAll("[data-cookie-manage]").forEach(function (button) {
        button.addEventListener("click", openCookieSettings);
    });
}
