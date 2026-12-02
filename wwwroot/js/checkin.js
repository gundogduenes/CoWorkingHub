// Check-in page: reads the kiosk QR code with the camera and posts the chosen action
const checkInForm = document.querySelector("[data-check-in-form]");

if (checkInForm) {
    const startButton = checkInForm.querySelector("[data-scan-start]");
    const stopButton = checkInForm.querySelector("[data-scan-stop]");
    let scanner = null;
    let sent = false;

    async function stop() {
        if (scanner && scanner.isScanning) {
            await scanner.stop();
        }
        startButton.hidden = false;
        stopButton.hidden = true;
    }

    // The QR holds a link like /CheckIn/Scan?kiosk=...&code=...
    function onScan(text) {
        if (sent) {
            return;
        }

        let url;
        try {
            url = new URL(text, location.origin);
        } catch (error) {
            url = null;
        }
        const kiosk = url ? url.searchParams.get("kiosk") : null;
        const code = url ? url.searchParams.get("code") : null;
        if (!kiosk || !code) {
            // The camera reads the same QR many times a second
            if (!Swal.isVisible()) {
                showError("This is not a kiosk QR code.");
            }
            return;
        }

        // The code changes every 15 seconds, so post right away
        sent = true;
        checkInForm.elements["Kiosk"].value = kiosk;
        checkInForm.elements["Code"].value = code;
        stop().finally(function () {
            checkInForm.submit();
        });
    }

    startButton.addEventListener("click", async function () {
        startButton.hidden = true;
        stopButton.hidden = false;
        scanner = scanner || new Html5Qrcode("scanReader");
        try {
            await scanner.start({ facingMode: "environment" }, { fps: 10, qrbox: 200 }, onScan);
        } catch (error) {
            await stop();
            showError("The camera could not be opened. Please enter the code instead.");
        }
    });

    stopButton.addEventListener("click", stop);
}
