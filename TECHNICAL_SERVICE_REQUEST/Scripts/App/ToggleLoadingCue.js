$(document).ready(function () {
    const overlay = $("#overlay");
    if (overlay.length === 0) {
        console.error("Overlay cannot be found");
        return;
    }

    // Hide overlay when page fully loads
    overlay[0].style.display = "none";


    window.addEventListener("beforeunload", () => {
        overlay[0].style.display = "flex";
    });

    // Check current state on script run
    if (document.readyState === "complete") {
        overlay[0].style.display = "none";
    }
})