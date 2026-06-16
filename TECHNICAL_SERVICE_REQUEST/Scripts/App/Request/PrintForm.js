$(document).ready(function () {
    function isMobile() {
        return /Android|iPhone|iPad/i.test(navigator.userAgent);
    }

    if (isMobile()) {
        $(".print-button-container").remove();
    }

    $("#print_form_button").on("click", function () {
        window.print();
    });
})