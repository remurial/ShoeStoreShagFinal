document.addEventListener("submit", event => {
    const form = event.target;
    if (!form.dataset.confirm) return;
    event.preventDefault();
    const dialog = document.getElementById("confirm");
    dialog.querySelector("p").textContent = form.dataset.confirm;
    dialog.onclose = () => {
        if (dialog.returnValue === "yes") form.submit();
    };
    dialog.returnValue = "";
    dialog.showModal();
});
