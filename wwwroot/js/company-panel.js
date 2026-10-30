// Company panel: fill the spending limit modal with the clicked member
const limitModal = document.getElementById("limitModal");

if (limitModal) {
    limitModal.addEventListener("show.bs.modal", function (event) {
        const button = event.relatedTarget;

        limitModal.querySelector("[data-member-id]").value = button.dataset.memberId;
        limitModal.querySelector("[data-member-name]").textContent = button.dataset.memberName;
        limitModal.querySelector("input[name=MonthlySpendingLimit]").value = button.dataset.limit || "";
    });
}
