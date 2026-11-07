// Kiosk screen: clock, QR code refresh and a full-screen message after each scan
(function () {
    const qr = document.querySelector("[data-kiosk-qr]");
    if (!qr) {
        return;
    }

    const code = document.querySelector("[data-kiosk-code]");
    const count = document.querySelector("[data-kiosk-count]");
    const timer = document.querySelector("[data-kiosk-timer]");
    const time = document.querySelector("[data-kiosk-time]");
    const date = document.querySelector("[data-kiosk-date]");
    const message = document.querySelector("[data-kiosk-message]");
    const messageIcon = document.querySelector("[data-kiosk-message-icon]");
    const messageTitle = document.querySelector("[data-kiosk-message-title]");
    const messageText = document.querySelector("[data-kiosk-message-text]");
    const period = 15;
    let secondsLeft = parseInt(qr.dataset.seconds, 10);
    let tickTimer = null;
    let messageTimer = null;

    // Clock in Türkiye time
    function showClock() {
        const now = new Date();
        time.textContent = now.toLocaleTimeString("en-GB", { hour: "2-digit", minute: "2-digit", timeZone: "Europe/Istanbul" });
        date.textContent = now.toLocaleDateString("en-GB", { weekday: "long", day: "numeric", month: "long", timeZone: "Europe/Istanbul" });
    }

    function tick() {
        timer.style.width = (secondsLeft / period * 100) + "%";
        if (secondsLeft <= 0) {
            refresh();
            return;
        }
        secondsLeft--;
        tickTimer = setTimeout(tick, 1000);
    }

    async function refresh() {
        clearTimeout(tickTimer);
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

    const texts = {
        In: ["bi-check-circle", "Welcome, {name}!"],
        Back: ["bi-check-circle", "Welcome back, {name}!"],
        Break: ["bi-cup-hot", "Enjoy your break, {name}!"],
        Out: ["bi-box-arrow-right", "See you soon, {name}!"]
    };

    // Sent by the server for every scan at this kiosk
    function showMessage(scan) {
        count.textContent = scan.insideCount;

        if (scan.success) {
            messageIcon.className = "bi " + texts[scan.action][0];
            messageTitle.textContent = texts[scan.action][1].replace("{name}", scan.firstName);
            messageText.textContent = "";
        } else {
            messageIcon.className = "bi bi-x-circle";
            messageTitle.textContent = scan.firstName ? "Sorry, " + scan.firstName : "Sorry";
            messageText.textContent = scan.error || "";
        }
        messageText.hidden = messageText.textContent === "";
        message.classList.toggle("kiosk-message-error", !scan.success);
        message.classList.add("show");

        // The code changed with the scan, so the new QR is ready when the message closes
        refresh();

        clearTimeout(messageTimer);
        messageTimer = setTimeout(function () {
            message.classList.remove("show");
        }, scan.success ? 3000 : 4000);
    }

    const connection = new signalR.HubConnectionBuilder()
        .withUrl(qr.dataset.hubUrl)
        .withAutomaticReconnect()
        .build();

    connection.on("scan", showMessage);

    // Reload when the connection is lost for good
    connection.onclose(function () {
        setTimeout(function () {
            location.reload();
        }, 10000);
    });

    connection.start().catch(function () {
        setTimeout(function () {
            location.reload();
        }, 10000);
    });

    showClock();
    setInterval(showClock, 1000);
    tick();
})();
