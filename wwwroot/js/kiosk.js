// Kiosk screen: gets the new QR code every time the current one runs out
(function () {
    const qr = document.querySelector("[data-kiosk-qr]");
    if (!qr) {
        return;
    }

    const code = document.querySelector("[data-kiosk-code]");
    const count = document.querySelector("[data-kiosk-count]");
    const timer = document.querySelector("[data-kiosk-timer]");
    const period = 15;
    let secondsLeft = parseInt(qr.dataset.seconds, 10);

    function tick() {
        timer.style.width = (secondsLeft / period * 100) + "%";
        if (secondsLeft <= 0) {
            refresh();
            return;
        }
        secondsLeft--;
        setTimeout(tick, 1000);
    }

    async function refresh() {
        try {
            const response = await fetch(qr.dataset.codeUrl, { cache: "no-store" });
            if (response.status === 401) {
                // The kiosk was revoked or got a new pairing code
                location.reload();
                return;
            }
            const data = await response.json();
            qr.innerHTML = data.qrSvg;
            code.textContent = data.manualCode;
            count.textContent = data.insideCount;
            secondsLeft = Math.max(data.secondsLeft, 1);
        } catch {
            // No connection, try again soon
            secondsLeft = 3;
        }
        tick();
    }

    tick();
})();
