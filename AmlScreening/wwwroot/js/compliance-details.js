(function () {

    "use strict";


    // =====================================================
    // INITIALIZE DETAILS PAGE
    // =====================================================

    function initializeComplianceDetails() {

        const historyButton =
            document.getElementById("viewHistoryButton");

        const historySection =
            document.getElementById("ruleHistory");

        const downloadButton =
            document.getElementById("downloadRulePdf");

        const dataElement =
            document.getElementById("compliancePdfData");

        const message =
            document.getElementById("pdfMessage");


        // =================================================
        // VIEW RULE HISTORY
        // =================================================

        if (historyButton && historySection) {

            historyButton.addEventListener(
                "click",
                function () {

                    historySection.open = true;

                    historySection.scrollIntoView({

                        behavior: "smooth",

                        block: "start"

                    });

                    const summary =
                        historySection.querySelector("summary");

                    summary?.focus({
                        preventScroll: true
                    });

                }
            );
        }


        // =================================================
        // DOWNLOAD PDF
        // =================================================

        if (!downloadButton || !dataElement) {
            return;
        }


        downloadButton.addEventListener(
            "click",
            async function () {

                const originalButton =
                    downloadButton.innerHTML;

                try {

                    downloadButton.disabled = true;

                    downloadButton.textContent =
                        "Generating PDF...";

                    if (message) {

                        message.classList.remove("error");

                        message.textContent =
                            "Preparing your compliance document...";

                    }


                    // Read Razor-generated document data

                    const data =
                        JSON.parse(dataElement.textContent);


                    // Wait for available browser fonts

                    await document.fonts.ready;


                    // Generate report pages

                    const pages =
                        generateReportPages(data);


                    // Convert pages into PDF

                    const pdfBlob =
                        createPdfDocument(pages);


                    // Generate safe filename

                    const ruleCode =
                        String(data.ruleCode || "RULE")
                            .replace(/[^a-zA-Z0-9_-]/g, "_");

                    const filename =
                        `Compliance_${ruleCode}_V${data.version}.pdf`;


                    // Download file

                    const url =
                        URL.createObjectURL(pdfBlob);

                    const link =
                        document.createElement("a");

                    link.href = url;

                    link.download = filename;

                    document.body.appendChild(link);

                    link.click();

                    link.remove();

                    window.setTimeout(function () {

                        URL.revokeObjectURL(url);

                    }, 60000);


                    if (message) {

                        message.textContent =
                            "PDF prepared. Check your downloads.";

                    }

                }
                catch (error) {

                    console.error(
                        "Compliance PDF generation failed.",
                        error
                    );

                    if (message) {

                        message.classList.add("error");

                        message.textContent =
                            "Unable to generate the PDF. " +
                            "Please try again.";

                    }

                }
                finally {

                    downloadButton.disabled = false;

                    downloadButton.innerHTML =
                        originalButton;
                }
            }
        );
    }


    // =====================================================
    // GENERATE A4 REPORT PAGES
    // =====================================================

    function generateReportPages(data) {

        const canvas =
            document.createElement("canvas");

        canvas.width = 1240;

        canvas.height = 1754;


        const ctx =
            canvas.getContext("2d");

        if (!ctx) {

            throw new Error(
                "Canvas is unavailable."
            );
        }


        const pages = [];

        const left = 85;

        const right = 1155;

        const contentWidth = right - left;

        const contentBottom = 1600;


        const colors = {

            navy: "#102846",

            teal: "#087F76",

            text: "#334155",

            muted: "#64748B",

            border: "#DCE5EE",

            background: "#F1F5F9",

            warning: "#92400E",

            white: "#FFFFFF"
        };


        let y = 0;


        const generatedDate =
            new Date().toLocaleString("en-GB", {

                day: "2-digit",

                month: "short",

                year: "numeric",

                hour: "2-digit",

                minute: "2-digit",

                timeZoneName: "short"

            });


        // =================================================
        // START A NEW PAGE
        // =================================================

        function startPage() {

            ctx.fillStyle = colors.white;

            ctx.fillRect(
                0,
                0,
                canvas.width,
                canvas.height
            );


            // Top accent

            ctx.fillStyle = colors.teal;

            ctx.fillRect(
                0,
                0,
                canvas.width,
                16
            );


            // Header

            ctx.fillStyle = colors.teal;

            ctx.font = "bold 24px Arial";

            ctx.textAlign = "left";

            ctx.fillText(
                "AML SCREENING",
                left,
                85
            );


            // Version and status

            ctx.textAlign = "right";

            ctx.fillText(
                `${data.status}  |  V${data.version}`,
                right,
                85,
                550
            );

            ctx.textAlign = "left";


            // Header line

            ctx.strokeStyle = colors.border;

            ctx.lineWidth = 2;

            ctx.beginPath();

            ctx.moveTo(left, 115);

            ctx.lineTo(right, 115);

            ctx.stroke();


            y = 175;
        }


        // =================================================
        // COMPLETE CURRENT PAGE
        // =================================================

        function finishPage() {

            ctx.strokeStyle = colors.border;

            ctx.beginPath();

            ctx.moveTo(left, 1640);

            ctx.lineTo(right, 1640);

            ctx.stroke();


            ctx.fillStyle = colors.muted;

            ctx.font = "22px Arial";

            ctx.textAlign = "left";

            ctx.fillText(
                "Internal Compliance Document",
                left,
                1690
            );

            ctx.textAlign = "right";

            ctx.fillText(
                `Page ${pages.length + 1}`,
                right,
                1690
            );

            ctx.textAlign = "left";


            const image =
                canvas.toDataURL("image/jpeg", 0.95);

            if (!image.startsWith("data:image/jpeg")) {

                throw new Error(
                    "Unable to create report image."
                );
            }

            const binary =
                atob(image.split(",")[1]);

            const bytes =
                Uint8Array.from(
                    binary,
                    character => character.charCodeAt(0)
                );

            pages.push(bytes);
        }


        // =================================================
        // AUTOMATIC PAGE BREAK
        // =================================================

        function ensureSpace(height) {

            if (y + height > contentBottom) {

                finishPage();

                startPage();
            }
        }


        // =================================================
        // WRITE WRAPPED TEXT
        // =================================================

        function writeText(
            value,
            size = 28,
            bold = false,
            color = colors.text
        ) {

            const font =
                `${bold ? "bold " : ""}${size}px Arial`;

            const lineHeight =
                Math.round(size * 1.5);

            ctx.font = font;

            let line = "";


            function drawLine() {

                ensureSpace(lineHeight);

                ctx.font = font;

                ctx.fillStyle = color;

                ctx.textAlign = "left";

                ctx.fillText(
                    line.trim(),
                    left,
                    y
                );

                y += lineHeight;

                line = "";
            }


            const words =
                String(value ?? "Not Recorded")
                    .split(/\s+/);


            for (const word of words) {

                const candidate =
                    line + word + " ";

                if (
                    line &&
                    ctx.measureText(candidate).width >
                    contentWidth
                ) {

                    drawLine();
                }


                // Support unusually long words

                for (const character of word) {

                    if (
                        ctx.measureText(
                            line + character
                        ).width > contentWidth
                    ) {

                        drawLine();
                    }

                    line += character;
                }

                line += " ";
            }


            if (line.trim()) {

                drawLine();
            }

            y += 10;
        }


        // =================================================
        // SECTION HEADING
        // =================================================

        function writeHeading(title) {

            ensureSpace(140);

            y += 22;

            writeText(
                title,
                31,
                true,
                colors.teal
            );
        }


        // =================================================
        // INFORMATION ROW
        // =================================================

        function writeField(label, value) {

            ensureSpace(75);

            const text =
                `${label}   •   ${value ?? "Not Recorded"}`;

            writeText(
                text,
                26,
                false,
                colors.text
            );
        }


        // =================================================
        // START REPORT
        // =================================================

        startPage();


        writeText(
            "Compliance Rule Report",
            43,
            true,
            colors.navy
        );


        writeText(
            data.ruleName,
            35,
            true,
            colors.navy
        );


        writeText(
            `Generated on ${generatedDate}`,
            22,
            false,
            colors.muted
        );


        // =================================================
        // PENDING RULE WARNING
        // =================================================

        if (data.isPending) {

            writeText(
                "PROPOSED RULE - AWAITING APPROVAL",
                27,
                true,
                colors.warning
            );

            writeText(
                "This proposed rule has not yet been approved " +
                "for transaction screening.",
                25,
                false,
                colors.warning
            );
        }


        // =================================================
        // RULE DESCRIPTION
        // =================================================

        writeHeading(
            "What does this rule check?"
        );

        writeText(
            data.description,
            29,
            false,
            colors.navy
        );


        // =================================================
        // RULE CONFIGURATION
        // =================================================

        writeHeading(
            "Rule configuration"
        );

        writeField(
            "Rule Type",
            data.ruleType
        );

        writeField(
            data.limitLabel,
            data.limitValue
        );

        writeField(
            "Monitoring Period",
            data.monitoringPeriod
        );

        writeField(
            "Recommended Action",
            data.action
        );


        // =================================================
        // PRACTICAL EXAMPLE
        // =================================================

        if (data.example) {

            writeHeading(
                "Practical example"
            );

            writeText(
                data.example,
                27
            );
        }


        if (data.isDailyRule) {

            writeText(
                "Preliminary daily screening groups payments " +
                "by name using Nepal local time. " +
                "Different people can share the same name.",
                23,
                false,
                colors.muted
            );
        }


        // =================================================
        // NEXT ACTION
        // =================================================

        writeHeading(
            "What happens next?"
        );

        writeText(
            data.nextStep,
            27
        );


        // =================================================
        // APPROVAL INFORMATION
        // =================================================

        writeHeading(
            "Approval information"
        );

        writeField(
            "Approval Status",
            data.status
        );

        writeField(
            "Enabled",
            data.enabled
        );

        writeField(
            "Approved By",
            data.approvedBy
        );

        writeField(
            "Approval Date",
            data.approvalDate
        );

        writeField(
            "Effective From",
            data.effectiveFrom
        );

        writeField(
            "Effective Until",
            data.effectiveTo
        );


        // =================================================
        // ADDITIONAL INFORMATION
        // =================================================

        writeHeading(
            "Additional rule information"
        );

        writeField(
            "Rule Code",
            data.ruleCode
        );

        writeField(
            "Version",
            `V${data.version}`
        );

        writeField(
            "Risk Score",
            `${data.riskScore} / 100`
        );

        writeField(
            "Priority",
            data.priority
        );


        // =================================================
        // RULE HISTORY
        // =================================================

        if (
            Array.isArray(data.history) &&
            data.history.length > 0
        ) {

            writeHeading(
                "Rule version history"
            );


            writeText(
                "Saved versions are shown from newest to oldest.",
                23,
                false,
                colors.muted
            );


            for (const item of data.history) {

                ensureSpace(240);

                y += 15;


                writeText(
                    `Version ${item.version}  |  ${item.status}`,
                    28,
                    true,
                    colors.navy
                );


                writeText(
                    item.description,
                    25
                );


                writeField(
                    "Action",
                    item.action
                );


                writeField(
                    "Approved By",
                    item.approvedBy
                );


                writeField(
                    "Approval Date",
                    item.approvalDate
                );
            }
        }


        // =================================================
        // DOCUMENT FOOTNOTE
        // =================================================

        writeHeading(
            "Important information"
        );

        writeText(
            "This report summarizes the selected rule and " +
            "its recorded approval information. Other screening " +
            "checks may affect the final transaction decision. " +
            "A rule match alone does not establish wrongdoing.",
            23,
            false,
            colors.muted
        );


        finishPage();

        return pages;
    }


    // =====================================================
    // CREATE PDF FROM A4 PAGES
    // =====================================================

    function createPdfDocument(images) {

        const parts = [];

        const offsets = [0];

        const encoder = new TextEncoder();

        let byteCount = 0;


        function append(value) {

            const bytes =
                typeof value === "string"
                    ? encoder.encode(value)
                    : value;

            parts.push(bytes);

            byteCount += bytes.length;
        }


        function writeObject(id, content) {

            offsets[id] = byteCount;

            append(
                `${id} 0 obj\n` +
                `${content}\n` +
                "endobj\n"
            );
        }


        // PDF header

        append("%PDF-1.4\n");


        // Document catalog

        writeObject(
            1,
            "<< /Type /Catalog /Pages 2 0 R >>"
        );


        // Page references

        const pageReferences =
            images.map(function (_, index) {

                return `${3 + index * 3} 0 R`;

            }).join(" ");


        writeObject(
            2,
            `<< /Type /Pages /Count ${images.length} ` +
            `/Kids [${pageReferences}] >>`
        );


        // Create individual pages

        images.forEach(function (image, index) {

            const pageId = 3 + index * 3;

            const contentId = pageId + 1;

            const imageId = pageId + 2;


            writeObject(
                pageId,

                "<< /Type /Page " +
                "/Parent 2 0 R " +
                "/MediaBox [0 0 595 842] " +
                "/Resources << " +
                `/XObject << /Img ${imageId} 0 R >> ` +
                ">> " +
                `/Contents ${contentId} 0 R >>`
            );


            const drawing =
                "q 595 0 0 842 0 0 cm /Img Do Q\n";


            writeObject(
                contentId,

                `<< /Length ${drawing.length} >>\n` +
                "stream\n" +
                drawing +
                "endstream"
            );


            offsets[imageId] = byteCount;


            append(

                `${imageId} 0 obj\n` +

                "<< /Type /XObject " +

                "/Subtype /Image " +

                "/Width 1240 " +

                "/Height 1754 " +

                "/ColorSpace /DeviceRGB " +

                "/BitsPerComponent 8 " +

                "/Filter /DCTDecode " +

                `/Length ${image.length} >>\n` +

                "stream\n"

            );


            append(image);

            append("\nendstream\nendobj\n");

        });


        // PDF cross reference table

        const xrefPosition = byteCount;

        append(
            `xref\n0 ${offsets.length}\n`
        );

        append("0000000000 65535 f \n");


        for (let i = 1; i < offsets.length; i++) {

            append(
                String(offsets[i])
                    .padStart(10, "0") +
                " 00000 n \n"
            );
        }


        // PDF trailer

        append(

            "trailer\n" +

            `<< /Size ${offsets.length} /Root 1 0 R >>\n` +

            "startxref\n" +

            `${xrefPosition}\n` +

            "%%EOF"

        );


        return new Blob(
            parts,
            {
                type: "application/pdf"
            }
        );
    }


    // =====================================================
    // DOCUMENT READY
    // =====================================================

    if (document.readyState === "loading") {

        document.addEventListener(
            "DOMContentLoaded",
            initializeComplianceDetails
        );

    }
    else {

        initializeComplianceDetails();
    }

})();