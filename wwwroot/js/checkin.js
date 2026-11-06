// Check-in page: reads the kiosk QR code with the camera and posts the chosen action
(function () {
    const form = document.getElementById("checkInForm");
    if (!form) {
        return;
    }

    const startButton = form.querySelector("[data-scan-start]");
    const stopButton = form.querySelector("[data-scan-stop]");
    const error = form.querySelector("[data-scan-error]");
    let scanner = null;
    let sent = false;

    function showError(text) {
        error.textContent = text;
        error.classList.toggle("d-none", !text);
    }

    async function stop() {
        if (scanner && scanner.isScanning) {
            await scanner.stop();
        }
        startButton.classList.remove("d-none");
        stopButton.classList.add("d-none");
    }

    // The QR holds a link like /CheckIn/Scan?kiosk=...&code=...
    function onScan(text) {
        if (sent) {
            return;
        }

        let url;
        try {
            url = new URL(text, location.origin);
        } catch {
            url = null;
        }
        const kiosk = url ? url.searchParams.get("kiosk") : null;
        const code = url ? url.searchParams.get("code") : null;
        if (!kiosk || !code) {
            showError("This is not a kiosk QR code.");
            return;
        }

        // The code changes every 15 seconds, so post right away
        sent = true;
        form.elements["Kiosk"].value = kiosk;
        form.elements["Code"].value = code;
        stop().finally(function () {
            form.submit();
        });
    }

    startButton.addEventListener("click", async function () {
        showError("");
        startButton.classList.add("d-none");
        stopButton.classList.remove("d-none");
        scanner = scanner || new Html5Qrcode("scanReader");
        try {
            await scanner.start({ facingMode: "environment" }, { fps: 10, qrbox: 200 }, onScan);
        } catch {
            await stop();
            showError("The camera could not be opened. Please enter the code instead.");
        }
    });

    stopButton.addEventListener("click", stop);
})();
