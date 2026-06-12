$(document).ready(function () {
    const hub = $.connection.requestHub;

    function isSameRequest(technicalServiceRequestId) {
        return parseInt(technicalServiceRequestId, 10) === parseInt(currentTechnicalServiceRequestId, 10);
    } 

    function getRequestSeverityChipClass(severity) {
        const normalizedSeverity = (severity || "").toString().trim().toUpperCase();
        let chipClass = "chip-muted"

        switch (normalizedSeverity) {
            case "LOW":
                chipClass = "chip-success";
                break;
            case "MEDIUM":
                chipClass = "chip-warning";
                break;
            case "HIGH":
            case "CRITICAL":
                chipClass = "chip-danger";
                break;
        }

        return chipClass;
    }

    function getRequestStatusChipClass(status) {
        const normalizedStatus = (status || "").toString().trim().toUpperCase();
        let chipClass = "chip-muted";

        switch (normalizedStatus) {
            case "OPEN":
            case "ONGOING":
            case "ON GOING":
                chipClass = "chip-info";
                break;
            case "RESOLVED":
                chipClass = "chip-success";
                break;
            case "CANCELLED":
                chipClass = "chip-danger";
                break;
            case "PENDING":
            case "CLOSED":
                chipClass = "chip-default";
                break;
        }

        if (normalizedStatus === "CANCELLED" || normalizedStatus === "CLOSED") {
            recalibrateUi();
        }

        return chipClass;
    }

    function recalibrateUi() {
        // Remove the update severity button and modal once cancelled
        const updateSeverityButton = $("#update_severity_button");
        if (updateSeverityButton.length > 0) {
            updateSeverityButton.remove();
        }
        const updateSeverityModal = $("#update_severity_modal");
        if (updateSeverityModal.length > 0) {
            updateSeverityModal.remove();
        }

        // Remove the action history button and modal once cancelled
        const addActionHistoryButton = $("#add_action_history_button");
        if (addActionHistoryButton.length > 0) {
            addActionHistoryButton.remove();
        }
        const addActionHistoryModal = $("#add_action_history_modal");
        if (addActionHistoryModal.length > 0) {
            addActionHistoryModal.remove();
        }
    }

    function updateParentChipClass(element, newClass) {
        const parent = element.parent(".chip");
        if (parent.length !== 0) {
            parent[0].className = parent[0].className.replace(/chip-\w+\b/gi, newClass);
        }
    }

    // Start the SignalR connection
    $.connection.hub.start().done(function () {
        console.log('SignalR connected');
    }).fail(function (error) {
        console.error('SignalR connection failed:', error);
    });

    // Listen for changes in request's severity
    const severityContainers = $(".severity-container")
    if (severityContainers.length === 0) {
        console.warn('Severity container not found');
    } else {
        hub.client.refreshRequestSeverity = function (id, severity) {
            if (isSameRequest(id)) {
                const newClass = getRequestSeverityChipClass(severity);

                severityContainers.each(function (index, element) {
                    $(element).text(severity);
                    updateParentChipClass($(element), newClass);
                });
            }
        };
    }

    // Listen for changes in request's status
    const statusContainer = $("#status_container");
    if (statusContainer.length === 0) {
        console.warn('Status container not found');
    } else {
        // Update the status text when a request is cancelled
        hub.client.refreshRequestStatus = function (id, status) {
            if (isSameRequest(id)) {
                statusContainer.text(status);

                const newClass = getRequestStatusChipClass(status);
                updateParentChipClass(statusContainer, newClass);

                const addActionHistoryButton = $("#add_action_history_button");
                if ((status === "CANCELLED" || status === "CLOSED") && addActionHistoryButton.length > 0) {
                    // Remove add action history button, if exists -> for ADMIN & IT only
                    addActionHistoryButton.remove();
                }
            }
        };
    }

    // Listen for changes in request's description
    const descriptionContainer = $("#description_container");
    if (descriptionContainer.length === 0) {
        console.warn('Description container not found');
    } else {
        hub.client.refreshRequestDescription = function (id, description) {
            if (isSameRequest(id)) {
                const normalizedDescription = (description || "").toString().trim();
                descriptionContainer.text(normalizedDescription || "N/A");
            }
        };
    }

})