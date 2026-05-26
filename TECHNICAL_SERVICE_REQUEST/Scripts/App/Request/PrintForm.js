$(document).ready(function () {
    function isMobile() {
        return /Android|iPhone|iPad/i.test(navigator.userAgent);
    }

    function exportToPDF() {
        if (!window.jspdf || !window.jspdf.jsPDF) {
            console.error("jsPDF library not loaded");
            alert("PDF library is not loaded. Please refresh the page.");
            return;
        }

        const { jsPDF } = window.jspdf;
        const element = document.getElementById("printable_form");
        const fileName = referenceCode ? `Technical_Service_Request_Form_${referenceCode}.pdf` : "Technical_Service_Request_Form.pdf";

        if (!element) {
            console.error("Printable form element not found");
            alert("Form element not found");
            return;
        }

        try {
            const doc = new jsPDF({
                orientation: 'portrait',
                unit: 'mm',
                format: 'a4'
            });

            doc.html(element, {
                callback: function (pdf) {
                    pdf.save(fileName);
                },
                margin: [10, 10, 10, 10],
                windowHeight: element.scrollHeight,
                useCORS: true
            });
        } catch (error) {
            console.error("PDF generation error:", error);
            alert("An error occurred while generating the PDF: " + error.message);
        }
    }

    $("#print_form_button").on("click", function () {
        if (isMobile()) {
            exportToPDF();
        } else {
            window.print();
        }
    });
})