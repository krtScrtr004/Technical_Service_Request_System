$(document).ready(function () {
    const $roleCards = $(".role-card");
    if ($roleCards.length !== 3) {
        console.error("Role cards not found or missing");
        return;
    }

    let $lastSelectedCard = null;
    $roleCards.on("click", function () {
        const $currentCard = $(this);

        if ($lastSelectedCard) {
            $lastSelectedCard.removeClass("selected");
            const $radioL = $lastSelectedCard.find(".associated-radio");
            $radioL.prop("checked", false);
        }

        $currentCard.addClass("selected");
        const $radioC = $currentCard.find(".associated-radio");
        $radioC.prop("checked", true);

        $lastSelectedCard = $currentCard;
    });
})