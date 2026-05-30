$(document).ready(function () {
    const $filterAside = $(".filter-checkbox-aside");
    const $hamburgerBtn = $(".filter-hamburger-btn");
    const $backdrop = $(".filter-backdrop");
    const BREAKPOINT = 768; // Bootstrap md breakpoint

    function toggleFilterPanel() {
        $filterAside.toggleClass("active");
        $backdrop.toggleClass("active");
        document.body.style.overflow = $filterAside.hasClass("active") ? "hidden" : "auto";
    }

    function closeFilterPanel() {
        $filterAside.removeClass("active");
        $backdrop.removeClass("active");
        document.body.style.overflow = "auto";
    }

    $hamburgerBtn.on("click", function (e) {
        e.stopPropagation();
        toggleFilterPanel();
    });

    $backdrop.on("click", function () {
        closeFilterPanel();
    });

    $(document).on("keydown", function (e) {
        if (e.key === "Escape" && $filterAside.hasClass("active")) {
            closeFilterPanel();
        }
    });

    $filterAside.on("click", function (e) {
        e.stopPropagation();
    });

    $(".filter-checkbox-entry").on("change", function () {
        if ($(window).width() < BREAKPOINT) {
            closeFilterPanel();
        }
    });

    $(window).on("resize", function () {
        if ($(window).width() >= BREAKPOINT) {
            closeFilterPanel();
        }
    });

    $filterAside.on("touchmove", function (e) {
        if ($filterAside.hasClass("active")) {
            e.preventDefault();
        }
    });
});