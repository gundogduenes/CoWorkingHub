// Venue application form: the steps and the review
const applicationForm = document.querySelector("[data-application-form]");

if (applicationForm) {
    // Photos are set up by photo-upload.js
    const pondRoot = applicationForm.querySelector(".filepond--root");
    const pond = pondRoot ? FilePond.find(pondRoot) : null;

    // ----- Steps -----
    const steps = Array.from(applicationForm.querySelectorAll("[data-wizard-step]"));
    const stepLinks = document.querySelectorAll("[data-step-link]");
    const backButton = applicationForm.querySelector("[data-wizard-back]");
    const nextButton = applicationForm.querySelector("[data-wizard-next]");
    const submitButton = applicationForm.querySelector("[data-wizard-submit]");
    const progress = applicationForm.querySelector("[data-wizard-progress]");
    const lastStep = steps.length - 1;

    // Editing, or sent back with errors: all steps are reachable
    const hasErrors = applicationForm.querySelector(".input-validation-error, .validation-summary-errors") !== null;
    let current = 0;
    let reached = applicationForm.dataset.editing === "true" || hasErrors ? lastStep : 0;

    // ----- Workspaces -----
    const spaceCards = Array.from(applicationForm.querySelectorAll("[data-space-label]"));
    const spaceError = applicationForm.querySelector("[data-space-error]");

    spaceCards.forEach(function (card) {
        const toggle = card.querySelector("[data-space-toggle]");
        const countBox = card.querySelector("[data-space-count]");
        const count = countBox.querySelector("input");

        function update() {
            countBox.hidden = !toggle.checked;

            if (!toggle.checked) {
                count.value = 0;
            } else if (Number(count.value) < 1) {
                count.value = 1;
            }
        }

        toggle.addEventListener("change", function () {
            update();
            spaceError.hidden = true;

            if (toggle.checked) {
                count.select();
            }
        });

        update();
    });

    function spaceCounts() {
        return spaceCards
            .map(function (card) {
                return { label: card.dataset.spaceLabel, count: Number(card.querySelector("[data-space-count] input").value) };
            })
            .filter(function (space) {
                return space.count > 0;
            });
    }

    // ----- Photos -----
    const photoStep = applicationForm.querySelector("[data-photo-step]");
    const photoError = applicationForm.querySelector("[data-photo-error]");

    // Saved photos that are not marked to remove, plus the new ones
    function photoCount() {
        const saved = applicationForm.querySelectorAll("input[name=RemovePhotoUrls]:not(:checked)").length;
        return saved + (pond ? pond.getFiles().length : 0);
    }

    if (pond) {
        pond.on("addfile", function () {
            photoError.hidden = true;
        });
    }

    // Checks one step with the jQuery validation rules
    function stepIsValid(index) {
        // Minimum photo count (checked on the server too)
        if (steps[index] === photoStep && photoCount() < Number(photoStep.dataset.minPhotos)) {
            photoError.hidden = false;
            return false;
        }

        // At least one space type (checked on the server too)
        if (steps[index].hasAttribute("data-space-step") && spaceCounts().length === 0) {
            spaceError.hidden = false;
            return false;
        }

        if (!window.jQuery || !jQuery.validator) {
            return true;
        }

        const validator = jQuery(applicationForm).validate();
        let valid = true;

        steps[index].querySelectorAll("[data-val=true]").forEach(function (field) {
            if (!field.disabled) {
                valid = validator.element(field) !== false && valid;
            }
        });

        return valid;
    }

    function showStep(index) {
        current = index;
        reached = Math.max(reached, index);

        steps.forEach(function (step, i) {
            step.hidden = i !== index;
        });

        stepLinks.forEach(function (link) {
            const i = Number(link.dataset.stepLink);
            link.classList.toggle("is-active", i === index);
            link.classList.toggle("is-done", i !== index && i <= reached);
            link.disabled = i > reached;
        });

        backButton.hidden = index === 0;
        nextButton.hidden = index === lastStep;
        submitButton.hidden = index !== lastStep;

        progress.hidden = false;
        progress.querySelector("[data-wizard-title]").textContent = steps[index].dataset.title;
        progress.querySelector("[data-wizard-count]").textContent = "Step " + (index + 1) + " of " + steps.length;
        progress.querySelector("[data-wizard-bar]").style.width = ((index + 1) / steps.length * 100) + "%";

        if (index === lastStep) {
            fillReview();
        }
    }

    // Forward checks the current step; back only to reached steps
    function goTo(index, scroll) {
        if (index > current && !stepIsValid(current)) {
            return;
        }

        if (index > reached + 1) {
            return;
        }

        showStep(index);

        if (scroll) {
            applicationForm.scrollIntoView({ behavior: "smooth", block: "start" });
        }
    }

    backButton.addEventListener("click", function () {
        goTo(current - 1, true);
    });

    nextButton.addEventListener("click", function () {
        goTo(current + 1, true);
    });

    stepLinks.forEach(function (link) {
        link.addEventListener("click", function () {
            goTo(Number(link.dataset.stepLink), true);
        });
    });

    applicationForm.querySelectorAll("[data-goto]").forEach(function (button) {
        button.addEventListener("click", function () {
            goTo(Number(button.dataset.goto), true);
        });
    });

    // Enter in a text field goes to the next step instead of saving the form
    applicationForm.addEventListener("keydown", function (event) {
        if (event.key === "Enter" && event.target.tagName === "INPUT" && current < lastStep) {
            event.preventDefault();
            goTo(current + 1, true);
        }
    });

    // ----- Review step -----
    let previewUrls = [];

    // Chosen spaces and amenities show as chips
    function showChips(list, texts, emptyText) {
        list.replaceChildren();
        texts.forEach(function (text) {
            const chip = document.createElement("span");
            chip.className = "badge rounded-pill bg-soft fw-medium px-3 py-2";
            chip.textContent = text;
            list.append(chip);
        });
        if (texts.length === 0) {
            list.textContent = emptyText;
        }
    }

    function fillReview() {
        applicationForm.querySelectorAll("[data-review]").forEach(function (element) {
            const field = applicationForm.elements[element.dataset.review];
            element.textContent = field && field.value.trim() !== "" ? field.value.trim() : "-";
        });

        const spaces = spaceCounts().map(function (space) {
            return space.label + ": " + space.count;
        });
        showChips(applicationForm.querySelector("[data-review-spaces]"), spaces, "No spaces chosen.");

        const amenities = Array.from(applicationForm.querySelectorAll("input[name=AmenityIds]:checked")).map(function (checkbox) {
            return checkbox.labels[0].textContent;
        });
        showChips(applicationForm.querySelector("[data-review-amenities]"), amenities, "No amenities chosen.");

        // Photos: kept saved ones, then new ones; cover + up to 4 small
        previewUrls.forEach(URL.revokeObjectURL);
        previewUrls = pond ? pond.getFiles().map(function (item) { return URL.createObjectURL(item.file); }) : [];

        const saved = Array.from(applicationForm.querySelectorAll("input[name=RemovePhotoUrls]"))
            .filter(function (checkbox) { return !checkbox.checked; })
            .map(function (checkbox) { return checkbox.value; });

        const photos = saved.concat(previewUrls);
        const gallery = applicationForm.querySelector("[data-review-photos]");
        gallery.replaceChildren();

        if (photos.length === 0) {
            gallery.innerHTML = '<div class="col-12"><div class="bg-alt text-secondary small text-center p-4">No photos yet. <button type="button" class="btn btn-link btn-sm p-0 link-accent align-baseline">Add photos</button></div></div>';
            gallery.querySelector("button").addEventListener("click", function () {
                goTo(steps.findIndex(function (step) { return step.hasAttribute("data-photo-step"); }), true);
            });
            return;
        }

        photos.slice(0, 5).forEach(function (url, i) {
            const column = document.createElement("div");
            column.className = i === 0 ? "col-12" : "col-3";
            column.innerHTML = '<div class="ratio ' + (i === 0 ? "ratio-21x9" : "ratio-4x3") + '"><img class="object-fit-cover" alt=""></div>';
            column.querySelector("img").src = url;
            gallery.append(column);
        });
    }

    // Start at the first step with a server error
    const errorStep = steps.findIndex(function (step) {
        return step.querySelector(".input-validation-error") !== null;
    });

    showStep(errorStep === -1 ? 0 : errorStep);
}
