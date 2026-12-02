// Delete account / close company: summary -> email code -> enter code, all in one dialog without reloading.
// The page sets the texts with data-code-confirm-title and data-code-confirm-button.
const codeConfirm = document.querySelector("[data-code-confirm]");

if (codeConfirm) {
    const sendForm = codeConfirm.querySelector("[data-send-code-form]");
    const confirmForm = codeConfirm.querySelector("[data-confirm-code-form]");
    const cancelForm = codeConfirm.querySelector("[data-cancel-code-form]");
    const title = codeConfirm.dataset.codeConfirmTitle;
    const buttonText = codeConfirm.dataset.codeConfirmButton;
    const danger = getComputedStyle(document.documentElement).getPropertyValue("--bs-danger").trim();
    const buttons = {
        popup: "swal2-form",
        confirmButton: "btn btn-danger",
        cancelButton: "btn btn-light border"
    };

    // Posts a form with its antiforgery token and extra fields; the server answers { ok, error, redirectUrl }
    async function postForm(form, fields) {
        const body = new FormData(form);
        if (fields) {
            Object.keys(fields).forEach(function (name) {
                body.append(name, fields[name]);
            });
        }
        const response = await fetch(form.action, { method: "POST", body: body });
        return response.json();
    }

    function failed() {
        Swal.showValidationMessage("Something went wrong. Try again.");
        return false;
    }

    async function askCode(seconds) {
        let timer = null;

        const result = await dialog.fire({
            title: "Enter the code",
            html: codeConfirm.querySelector("[data-code-step]").innerHTML,
            confirmButtonText: buttonText,
            showLoaderOnConfirm: true,
            customClass: buttons,
            didOpen: function (popup) {
                const boxes = Array.from(popup.querySelectorAll("[data-code-box]"));
                const note = popup.querySelector("[data-resend-note]");
                const timerBox = popup.querySelector("[data-code-timer]");
                const timerText = popup.querySelector("[data-code-timer-text]");
                boxes[0].focus();

                function setBox(box, value) {
                    box.value = value;
                    box.classList.toggle("is-filled", value !== "");
                }

                function setDisabled(disabled) {
                    boxes.forEach(function (box) {
                        box.disabled = disabled;
                    });
                }

                // Fills the boxes from a pasted or autofilled code, starting at box "from"
                function fillFrom(from, digits) {
                    let index = from;
                    digits.split("").forEach(function (digit) {
                        if (index < boxes.length) {
                            setBox(boxes[index], digit);
                            index++;
                        }
                    });
                    boxes[Math.min(index, boxes.length - 1)].focus();
                }

                // Counts down to the code's expiry; at 0 the code can't be sent any more
                function startTimer(total) {
                    let left = total;
                    clearInterval(timer);
                    timerBox.classList.remove("is-expired");
                    Swal.getConfirmButton().disabled = false;
                    setDisabled(false);

                    function tick() {
                        if (left <= 0) {
                            clearInterval(timer);
                            Swal.resetValidationMessage();
                            timerBox.classList.add("is-expired");
                            timerText.textContent = "The code has expired. Ask for a new one.";
                            Swal.getConfirmButton().disabled = true;
                            setDisabled(true);
                            return;
                        }
                        const minutes = Math.floor(left / 60);
                        const rest = String(left % 60).padStart(2, "0");
                        timerText.innerHTML = "Expires in <strong>" + minutes + ":" + rest + "</strong>";
                        left--;
                    }

                    tick();
                    timer = setInterval(tick, 1000);
                }

                startTimer(seconds);

                boxes.forEach(function (box, index) {
                    // Only digits; typing moves to the next box
                    box.addEventListener("input", function () {
                        const digits = box.value.replace(/[^0-9]/g, "");
                        if (digits.length > 1) {
                            fillFrom(index, digits);
                            return;
                        }
                        setBox(box, digits);
                        if (digits !== "" && index < boxes.length - 1) {
                            boxes[index + 1].focus();
                        }
                    });

                    box.addEventListener("keydown", function (event) {
                        if (event.key === "Enter") {
                            event.preventDefault();
                            Swal.clickConfirm();
                        } else if (event.key === "Backspace" && box.value === "" && index > 0) {
                            event.preventDefault();
                            setBox(boxes[index - 1], "");
                            boxes[index - 1].focus();
                        } else if (event.key === "ArrowLeft" && index > 0) {
                            boxes[index - 1].focus();
                        } else if (event.key === "ArrowRight" && index < boxes.length - 1) {
                            boxes[index + 1].focus();
                        }
                    });

                    box.addEventListener("paste", function (event) {
                        event.preventDefault();
                        const digits = event.clipboardData.getData("text").replace(/[^0-9]/g, "");
                        fillFrom(index, digits);
                    });

                    box.addEventListener("focus", function () {
                        box.select();
                    });
                });

                // A new code (after the 60 s wait); the old one stops working
                popup.querySelector("[data-resend-code]").addEventListener("click", async function () {
                    Swal.resetValidationMessage();
                    try {
                        const sent = await postForm(sendForm);
                        if (!sent.ok) {
                            Swal.showValidationMessage(sent.error);
                            return;
                        }
                        note.textContent = "A new code is on its way.";
                        boxes.forEach(function (box) {
                            setBox(box, "");
                        });
                        startTimer(sent.expiresInSeconds);
                        boxes[0].focus();
                    } catch (error) {
                        failed();
                    }
                });
            },
            willClose: function () {
                clearInterval(timer);
            },
            preConfirm: async function () {
                const code = Array.from(Swal.getPopup().querySelectorAll("[data-code-box]")).map(function (box) {
                    return box.value;
                }).join("");
                if (!/^[0-9]{6}$/.test(code)) {
                    Swal.showValidationMessage("Enter the 6-digit code.");
                    return false;
                }

                try {
                    const checked = await postForm(confirmForm, { code: code });
                    if (!checked.ok) {
                        Swal.showValidationMessage(checked.error);
                        // Let the user retype right away
                        setTimeout(function () {
                            Swal.getPopup().querySelector("[data-code-box]").focus();
                        }, 0);
                        return false;
                    }
                    window.location.href = checked.redirectUrl;
                    return true;
                } catch (error) {
                    return failed();
                }
            }
        });

        // Closed without confirming: the emailed code is cancelled
        if (!result.isConfirmed) {
            try {
                await postForm(cancelForm);
            } catch (error) {
                // The code expires on its own
            }
        }
    }

    codeConfirm.querySelector("[data-code-confirm-open]").addEventListener("click", async function () {
        const result = await dialog.fire({
            title: title,
            html: codeConfirm.querySelector("[data-summary-step]").innerHTML,
            icon: "warning",
            iconColor: danger,
            confirmButtonText: "Send code",
            showLoaderOnConfirm: true,
            customClass: buttons,
            preConfirm: async function () {
                try {
                    const sent = await postForm(sendForm);
                    if (!sent.ok) {
                        Swal.showValidationMessage(sent.error);
                        return false;
                    }
                    return sent.expiresInSeconds;
                } catch (error) {
                    return failed();
                }
            }
        });

        if (result.isConfirmed) {
            askCode(result.value);
        }
    });
}
