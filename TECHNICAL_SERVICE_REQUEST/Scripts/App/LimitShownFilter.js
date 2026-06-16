$(document).ready(function () {
    const $seeMoreFilterButton = $(".see-more-filter-button");
    if ($seeMoreFilterButton.length < 1) {
        return;
    }

    let hiddenFiltersCount = 0;

    $seeMoreFilterButton.on("click", function () {
        $button = $(this);

        const $hiddenFilters = $button.siblings(".filter-checkbox-entry.no-display");

        hiddenFiltersCount = $hiddenFilters.length; // Update global counter
        if (hiddenFiltersCount > 0) {
            seeMoreFilters($hiddenFilters)
        } else {
            const $showFilters = $button.siblings(".filter-checkbox-entry:not(.no-display)")
            const shownFiltersCount = $showFilters.length;
            if (shownFiltersCount > 10) {
                seeLessFilters($showFilters)
            }
        }

    });

    function seeMoreFilters($hiddenFilters) {
        const $toShow = $hiddenFilters.filter(function (index) {
            return index <= 10;
        });

        hiddenFiltersCount -= $toShow.length;

        $toShow.hide().removeClass("no-display").fadeIn (100);

        if (hiddenFiltersCount === 0) {
            $button.children(".text").text("See Less");
            $button.children(".glyphicon").attr("class", "glyphicon glyphicon-arrow-up");
        }
    }

    function seeLessFilters($showFilters) {
        const $reversedObjects = $($showFilters.get().reverse());

        const $toHide = $reversedObjects.filter(function (index, el) {
            return index < $reversedObjects.length - 10;
        });

        $toHide.fadeOut(100, function () {
            $toHide.addClass("no-display");
        });

        if ($reversedObjects.length - $toHide.length <= 10) {
            $button.children(".text").text("See More");
            $button.children(".glyphicon").attr("class", "glyphicon glyphicon-arrow-down");
        }
    }
})