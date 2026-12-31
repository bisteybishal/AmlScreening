(function () {
    "use strict";

    const root = document.getElementById("sdDashboard");

    if (!root || root.dataset.ready === "true") {
        return;
    }

    root.dataset.ready = "true";

    const $ = id => document.getElementById(id);

    const number = value =>
        new Intl.NumberFormat("en-US")
            .format(Number(value ?? 0));


    // =====================================================
    // DASHBOARD FILTER
    // =====================================================

    const filterForm = $("sdFilterForm");
    const period = $("sdPeriod");
    const from = $("sdFromDate");
    const to = $("sdToDate");
    const customDates = $("sdCustomDates");
    const apply = $("sdApply");


    function updateFilter() {

        if (!period || !from || !to || !customDates) {
            return;
        }

        const custom = period.value === "CUSTOM";

        customDates.hidden = !custom;

        from.disabled = !custom;

        to.disabled = !custom;

        from.required = custom;

        to.required = custom;

        if (apply) {
            apply.hidden = !custom;
        }

        from.setCustomValidity("");

        to.setCustomValidity("");
    }


    function validateDates() {

        if (!from || !to || !period) {
            return;
        }

        to.setCustomValidity("");

        if (period.value !== "CUSTOM") {
            return;
        }

        if (!from.value || !to.value) {
            return;
        }

        if (from.value > to.value) {

            to.setCustomValidity(
                "To Date must be on or after From Date."
            );

            return;
        }

        const days =
            (to.valueAsNumber - from.valueAsNumber)
            / 86400000 + 1;

        if (days > 366) {

            to.setCustomValidity(
                "Please select a maximum of 366 days."
            );
        }
    }


    if (period && filterForm) {

        updateFilter();

        period.addEventListener("change", function () {

            updateFilter();

            if (period.value !== "CUSTOM") {
                filterForm.requestSubmit();
            }
        });

        from.addEventListener("input", validateDates);

        to.addEventListener("input", validateDates);

        filterForm.addEventListener("submit", function (event) {

            validateDates();

            if (!filterForm.checkValidity()) {

                event.preventDefault();

                filterForm.reportValidity();
            }
        });
    }


    $("sdRefresh")?.addEventListener("click", function () {
        window.location.reload();
    });


    // =====================================================
    // READ PERMITTED DASHBOARD DATA
    // =====================================================

    const dataElement = $("sdData");

    if (!dataElement) {
        return;
    }

    let data;

    try {
        data = JSON.parse(dataElement.textContent);
    }
    catch {

        const chart = $("sdActivityChart");

        if (chart) {
            chart.textContent =
                "Dashboard chart information is unavailable.";
        }

        if ($("sdLauncher")) {
            $("sdLauncher").hidden = true;
        }

        return;
    }


    // =====================================================
    // SVG CHART HELPERS
    // =====================================================

    const SVG = "http://www.w3.org/2000/svg";


    function svgElement(tag, attributes = {}) {

        const element = document.createElementNS(SVG, tag);

        Object.entries(attributes).forEach(([key, value]) => {
            element.setAttribute(key, String(value));
        });

        return element;
    }


    function svgText(
        svg,
        text,
        x,
        y,
        anchor = "middle"
    ) {

        const element = svgElement("text", {
            x,
            y,
            fill: "#64748b",
            "font-size": 11,
            "font-family": "Segoe UI, Arial, sans-serif",
            "text-anchor": anchor
        });

        element.textContent = text;

        svg.appendChild(element);
    }


    // =====================================================
    // BUILD CHART SERIES
    // =====================================================

    function getSeries(metric) {

        const result = [];

        const tx = data.transactionTrend;

        const kyc = data.kycTrend;


        if (tx && (metric === "all" ||
            metric === "transactions")) {

            result.push({
                name: "Transactions",
                color: "#009c95",
                rows: tx,
                field: "total"
            });
        }


        if (kyc && (metric === "all" ||
            metric === "kyc")) {

            result.push({
                name: "KYC Screenings",
                color: "#3978d5",
                rows: kyc,
                field: "total"
            });
        }


        if (tx && metric === "review") {

            result.push({
                name: "Review Required",
                color: "#e99a27",
                rows: tx,
                field: "review"
            });
        }


        if (tx && metric === "ttr") {

            result.push({
                name: "TTR Matches",
                color: "#3978d5",
                rows: tx,
                field: "ttr"
            });
        }


        if (tx && metric === "ofac") {

            result.push({
                name: "OFAC Matches",
                color: "#dc5252",
                rows: tx,
                field: "ofac"
            });
        }


        if (kyc && metric === "pending") {

            result.push({
                name: "KYC Pending Review",
                color: "#7956c8",
                rows: kyc,
                field: "pending"
            });
        }

        return result;
    }


    // =====================================================
    // INTERACTIVE COMBINED CHART
    // =====================================================

    function renderActivityChart() {

        const container = $("sdActivityChart");

        const select = $("sdChartMetric");

        const legend = $("sdChartLegend");

        const caption = $("sdChartCaption");


        if (!container || !select || !legend || !caption) {
            return;
        }


        container.replaceChildren();

        legend.replaceChildren();

        caption.textContent = "";


        const series = getSeries(select.value);

        if (!series.length || !series[0].rows.length) {
            container.textContent = "No chart data available.";
            return;
        }


        series.forEach(item => {

            const label = document.createElement("span");

            const dot = document.createElement("span");

            dot.className = "sd-dot";

            dot.style.background = item.color;

            label.append(
                dot,
                document.createTextNode(item.name)
            );

            legend.appendChild(label);
        });


        const values = series.flatMap(item =>
            item.rows.map(row =>
                Number(row[item.field] ?? 0)
            )
        );


        const max = Math.max(...values, 0);


        if (max === 0) {

            const empty = document.createElement("div");

            empty.className = "sd-empty";

            empty.textContent =
                "No activity for the selected metric.";

            container.appendChild(empty);

            caption.textContent = "Total · 0";

            return;
        }


        const width = Math.max(
            300,
            Math.floor(container.clientWidth || 600)
        );

        const height = 245;

        const left = 50;

        const right = 29;

        const top = 18;

        const bottom = 35;

        const chartWidth = width - left - right;

        const chartHeight = height - top - bottom;

        const steps = 4;

        const step = Math.max(1, Math.ceil(max / steps));

        const yMaximum = step * steps;


        const svg = svgElement("svg", {
            viewBox: `0 0 ${width} ${height}`,
            role: "group",
            "aria-label": "Daily screening activity"
        });


        // HORIZONTAL GRID

        for (let index = 0; index <= steps; index++) {

            const value = index * step;

            const y =
                top + chartHeight -
                value / yMaximum * chartHeight;


            svg.appendChild(
                svgElement("line", {
                    x1: left,
                    x2: width - right,
                    y1: y,
                    y2: y,
                    stroke: "#e2eaf1",
                    "stroke-width": 1,
                    "stroke-dasharray": "4 4"
                })
            );


            svgText(
                svg,
                new Intl.NumberFormat("en", {
                    notation: "compact"
                }).format(value),
                left - 9,
                y + 4,
                "end"
            );
        }


        const dates = series[0].rows;

        const count = dates.length;


        function xPosition(index) {

            return count === 1
                ? left + chartWidth / 2
                : left + index * chartWidth / (count - 1);
        }


        const labelInterval = Math.max(
            1,
            Math.ceil(
                count /
                Math.max(2, Math.floor(chartWidth / 75))
            )
        );


        dates.forEach((row, index) => {

            if (index % labelInterval === 0) {

                svgText(
                    svg,
                    row.label,
                    xPosition(index),
                    height - 10
                );
            }
        });


        // DRAW SERIES

        series.forEach((item, seriesIndex) => {

            const points = item.rows.map((row, index) => {

                const value =
                    Number(row[item.field] ?? 0);

                const x = xPosition(index);

                const y =
                    top + chartHeight -
                    value / yMaximum * chartHeight;

                return {
                    x,
                    y,
                    value,
                    row
                };
            });


            if (count > 1) {

                const coordinates = points
                    .map(point =>
                        `${point.x},${point.y}`
                    )
                    .join(" ");


                if (series.length === 1) {

                    const first = points[0];

                    const last = points[points.length - 1];

                    const base = top + chartHeight;


                    svg.appendChild(
                        svgElement("polygon", {
                            points:
                                `${first.x},${base} ` +
                                coordinates +
                                ` ${last.x},${base}`,
                            fill: item.color,
                            opacity: 0.09
                        })
                    );
                }


                svg.appendChild(
                    svgElement("polyline", {
                        points: coordinates,
                        fill: "none",
                        stroke: item.color,
                        "stroke-width": 3,
                        "stroke-linecap": "round",
                        "stroke-linejoin": "round",
                        "stroke-dasharray":
                            seriesIndex === 1
                                ? "6 3"
                                : "none"
                    })
                );
            }


            points.forEach(point => {

                let mark;


                if (count === 1) {

                    const barWidth = Math.min(
                        48,
                        chartWidth / (series.length + 2)
                    );

                    const offset =
                        (seriesIndex -
                            (series.length - 1) / 2)
                        * (barWidth + 10);


                    mark = svgElement("rect", {
                        x: point.x + offset - barWidth / 2,
                        y: point.y,
                        width: barWidth,
                        height:
                            top + chartHeight - point.y,
                        rx: 6,
                        fill: item.color
                    });
                }
                else {

                    mark = svgElement("circle", {
                        cx: point.x,
                        cy: point.y,
                        r: count > 60 ? 2 : 4,
                        fill: item.color,
                        stroke: "white",
                        "stroke-width": 1.5
                    });
                }


                const description =
                    `${point.row.fullLabel} · ` +
                    `${item.name} · ` +
                    `${number(point.value)}`;


                mark.setAttribute(
                    "class",
                    "sd-chart-point"
                );

                mark.setAttribute(
                    "aria-label",
                    description
                );


                if (count <= 31) {
                    mark.setAttribute("tabindex", "0");
                }


                const title = svgElement("title");

                title.textContent = description;

                mark.appendChild(title);


                const display = function () {
                    caption.textContent = description;
                };


                mark.addEventListener("mouseenter", display);

                mark.addEventListener("focus", display);

                mark.addEventListener("click", display);


                svg.appendChild(mark);
            });
        });


        container.appendChild(svg);


        caption.textContent = series.map(item => {

            const total = item.rows.reduce(
                (sum, row) =>
                    sum + Number(row[item.field] ?? 0),
                0
            );

            return `${item.name} · ${number(total)}`;

        }).join("     |     ");
    }


    // =====================================================
    // DOUGHNUT CHART
    // =====================================================

    function renderDonut() {

        const donut = $("sdDonut");

        const legend = $("sdDonutLegend");

        const value = $("sdDonutValue");

        const label = $("sdDonutLabel");

        const tx = data.transactions;


        if (!donut || !legend || !tx || !value || !label) {
            return;
        }


        legend.replaceChildren();


        if (tx.total <= 0) {

            donut.style.background = "#e7edf3";

            value.textContent = "0";

            label.textContent = "No activity";

            return;
        }


        const segments = [
            {
                name: "Preliminary Complete",
                shortName: "Complete",
                count: tx.complete,
                color: "#009c95"
            },
            {
                name: "Review Required",
                shortName: "Review",
                count: tx.review,
                color: "#e99a27"
            },
            {
                name: "Other Outcomes",
                shortName: "Other",
                count: tx.other,
                color: "#94a3b8"
            }
        ];


        let start = 0;

        const stops = [];


        segments.forEach(segment => {

            const percentage =
                segment.count / tx.total * 100;

            const end = start + percentage;


            if (segment.count > 0) {

                stops.push(
                    `${segment.color} ${start}% ${end}%`
                );
            }


            start = end;


            const button = document.createElement("button");

            button.type = "button";

            button.className = "sd-donut-option";

            button.setAttribute("aria-pressed", "false");


            const text = document.createElement("span");

            const dot = document.createElement("span");

            dot.className = "sd-dot";

            dot.style.background = segment.color;


            text.append(
                dot,
                document.createTextNode(segment.name)
            );


            const total = document.createElement("strong");

            total.textContent =
                `${number(segment.count)} ` +
                `(${percentage.toFixed(1)}%)`;


            button.append(text, total);


            button.addEventListener("click", function () {

                const selected =
                    button.getAttribute("aria-pressed") === "true";


                legend.querySelectorAll("button")
                    .forEach(item =>
                        item.setAttribute("aria-pressed", "false")
                    );


                if (selected) {

                    value.textContent = number(tx.total);

                    label.textContent = "Transactions";
                }
                else {

                    button.setAttribute(
                        "aria-pressed",
                        "true"
                    );

                    value.textContent = number(segment.count);

                    label.textContent = segment.shortName;
                }
            });


            legend.appendChild(button);
        });


        donut.style.background =
            `conic-gradient(${stops.join(", ")})`;
    }


    // =====================================================
    // CHART EVENTS
    // =====================================================

    $("sdChartMetric")?.addEventListener(
        "change",
        renderActivityChart
    );


    renderActivityChart();

    renderDonut();


    let resizeTimer;

    window.addEventListener("resize", function () {

        clearTimeout(resizeTimer);

        resizeTimer = setTimeout(
            renderActivityChart,
            180
        );
    });


    // =====================================================
    // SMART ASSISTANT
    // =====================================================

    const launcher = $("sdLauncher");

    const chat = $("sdChat");

    const close = $("sdClose");

    const messages = $("sdMessages");

    const chatForm = $("sdChatForm");

    const input = $("sdChatInput");

    const clear = $("sdClear");


    if (!launcher || !chat || !messages || !input) {
        return;
    }


    let language = "en";

    let initialized = false;

    let previousFocus = launcher;


    // =====================================================
    // LANGUAGE DICTIONARY
    // =====================================================

    const dictionary = {

        en: {
            title: "Smart Assistant",
            subtitle: "Dashboard assistance",
            launcher: "Ask Assistant",
            placeholder: "Ask about your dashboard...",
            clear: "Clear chat",
            close: "Close assistant",
            send: "Send question",
            notice: "Based on your permitted dashboard data.",

            summary: "My Summary",
            pending: "My Pending Work",
            transactions: "Transactions",
            matches: "Screening Matches",
            kyc: "KYC Results",
            compare: "Compare Periods",
            help: "Help",

            reviewLink: "Review KYC →",
            transactionLink: "View Transactions →",

            today: "Today",
            yesterday: "Yesterday",
            last7: "Last 7 Days",
            last30: "Last 30 Days",

            unavailable:
                "This information is unavailable under your current permissions.",

            unknown:
                "I can help with your screening summary, " +
                "transactions, KYC, pending reviews and " +
                "period comparisons. Please choose a suggested question."
        },


        ne: {
            title: "स्मार्ट सहायक",
            subtitle: "ड्यासबोर्ड सहायता",
            launcher: "सहायकलाई सोध्नुहोस्",
            placeholder: "ड्यासबोर्डबारे सोध्नुहोस्...",
            clear: "कुराकानी हटाउनुहोस्",
            close: "सहायक बन्द गर्नुहोस्",
            send: "प्रश्न पठाउनुहोस्",
            notice: "तपाईंलाई अनुमति दिइएको विवरणमा आधारित।",

            summary: "मेरो सारांश",
            pending: "बाँकी काम",
            transactions: "कारोबार",
            matches: "स्क्रिनिङ नतिजा",
            kyc: "KYC विवरण",
            compare: "अवधि तुलना",
            help: "सहयोग",

            reviewLink: "KYC समीक्षा गर्नुहोस् →",
            transactionLink: "कारोबार हेर्नुहोस् →",

            today: "आज",
            yesterday: "हिजो",
            last7: "पछिल्लो ७ दिन",
            last30: "पछिल्लो ३० दिन",

            unavailable:
                "तपाईंको हालको अनुमति अनुसार यो जानकारी उपलब्ध छैन।",

            unknown:
                "म कारोबार, KYC, बाँकी समीक्षा, स्क्रिनिङ नतिजा " +
                "र अवधिको तुलना गर्न सहयोग गर्न सक्छु। " +
                "कृपया उपलब्ध प्रश्नमध्ये एउटा छान्नुहोस्।"
        }
    };


    function t(key) {
        return dictionary[language][key] ?? key;
    }


    function n(value) {

        return new Intl.NumberFormat(
            language === "ne"
                ? "ne-NP"
                : "en-US"
        ).format(Number(value ?? 0));
    }


    function percent(value) {

        return new Intl.NumberFormat(
            language === "ne" ? "ne-NP" : "en-US",
            {
                minimumFractionDigits: 2,
                maximumFractionDigits: 2
            }
        ).format(Number(value ?? 0)) + "%";
    }


    function localDate(value) {

        if (!value) {
            return "";
        }

        const date = new Date(value + "T00:00:00Z");

        return new Intl.DateTimeFormat(
            language === "ne" ? "ne-NP" : "en-GB",
            {
                day: "numeric",
                month: "short",
                year: "numeric",
                timeZone: "UTC",
                calendar: "gregory"
            }
        ).format(date);
    }


    function reportingPeriod() {

        if (data.fromDate === data.toDate) {
            return localDate(data.fromDate);
        }

        return localDate(data.fromDate) +
            " – " +
            localDate(data.toDate);
    }


    // =====================================================
    // LANGUAGE SWITCHING
    // =====================================================

    function changeLanguage(selected) {

        language = selected === "ne" ? "ne" : "en";

        chat.lang = language;

        $("sdChatTitle").textContent = t("title");

        $("sdChatSubtitle").textContent = t("subtitle");

        $("sdLauncherText").textContent = t("launcher");

        $("sdChatNotice").textContent = t("notice");

        $("sdClear").textContent = t("clear");

        $("sdClose").setAttribute("aria-label", t("close"));

        $("sdSend").setAttribute("aria-label", t("send"));

        input.placeholder = t("placeholder");

        input.setAttribute("aria-label", t("placeholder"));


        document.querySelectorAll("[data-sd-language]")
            .forEach(button => {

                const active =
                    button.dataset.sdLanguage === language;

                button.classList.toggle("active", active);

                button.setAttribute(
                    "aria-pressed",
                    String(active)
                );
            });


        chat.querySelectorAll("[data-sd-question]")
            .forEach(button => {

                button.textContent =
                    t(button.dataset.sdQuestion);
            });
    }


    // =====================================================
    // CHAT MESSAGE CREATION
    // =====================================================

    function addMessage(text, sender, actions = []) {

        const wrapper = document.createElement("div");

        wrapper.className =
            "sd-chat-message " +
            (sender === "user" ? "sd-user" : "sd-bot");


        const bubble = document.createElement("div");

        bubble.className = "sd-chat-bubble";

        bubble.lang = language;

        bubble.textContent = text;


        wrapper.appendChild(bubble);


        actions.forEach(action => {

            if (!action.url || !action.text) {
                return;
            }

            const url = new URL(
                action.url,
                window.location.origin
            );

            if (url.origin !== window.location.origin) {
                return;
            }

            const link = document.createElement("a");

            link.className = "sd-chat-action";

            link.href = url.href;

            link.textContent = action.text;

            wrapper.appendChild(link);
        });


        messages.appendChild(wrapper);


        // Keep temporary conversation history manageable.

        while (messages.children.length > 60) {
            messages.firstElementChild.remove();
        }


        messages.scrollTop = messages.scrollHeight;
    }


    // =====================================================
    // DASHBOARD NAVIGATION
    // =====================================================

    function dashboardLink(selectedPeriod) {

        const url = new URL(
            data.links.dashboard,
            window.location.origin
        );

        url.searchParams.set("period", selectedPeriod);

        return url.href;
    }


    function kycAction() {

        if (!data.pendingWork || !data.links.kycReview) {
            return [];
        }

        return [{
            text: t("reviewLink"),
            url: data.links.kycReview
        }];
    }


    function transactionAction() {

        if (!data.transactions || !data.links.transactions) {
            return [];
        }

        return [{
            text: t("transactionLink"),
            url: data.links.transactions
        }];
    }


    // =====================================================
    // DAILY GREETING
    // =====================================================

    function welcome() {

        const ne = language === "ne";

        const pending = data.pendingWork?.kyc ?? 0;


        let text = ne
            ? "नमस्ते! म तपाईंको ड्यासबोर्ड सहायक हुँ।"
            : "Hello! I can help you understand your dashboard.";


        if (data.pendingWork && pending > 0) {

            text += ne

                ? `\n\nतपाईंले ${n(pending)} वटा KYC ` +
                "स्क्रिनिङ समीक्षा गर्न बाँकी छ।"

                : `\n\nYou have ${n(pending)} KYC screenings ` +
                "waiting for your review.";


            addMessage(text, "bot", kycAction());

            return;
        }


        if (data.pendingWork && pending === 0) {

            text += ne

                ? "\n\nतपाईंको KYC समीक्षा सूचीमा अहिले कुनै काम बाँकी छैन।"

                : "\n\nYour KYC review queue is currently clear.";
        }


        text += ne

            ? "\n\nम तपाईंलाई कसरी सहयोग गर्न सक्छु?"

            : "\n\nHow can I help you?";


        addMessage(text, "bot");
    }


    // =====================================================
    // OPEN AND CLOSE CHAT
    // =====================================================

    function openChat() {

        if (!chat.hidden) {
            input.focus();
            return;
        }


        previousFocus =
            document.activeElement || launcher;


        chat.hidden = false;

        launcher.hidden = true;

        launcher.setAttribute("aria-expanded", "true");


        if (!initialized) {
            welcome();
            initialized = true;
        }


        input.focus();
    }


    function closeChat() {

        chat.hidden = true;

        launcher.hidden = false;

        launcher.setAttribute("aria-expanded", "false");


        if (previousFocus &&
            typeof previousFocus.focus === "function") {

            previousFocus.focus();
        }
    }


    launcher.addEventListener("click", openChat);

    close.addEventListener("click", closeChat);


    document.addEventListener("keydown", function (event) {

        if (event.key === "Escape" && !chat.hidden) {

            closeChat();
        }
    });


    // =====================================================
    // GROWTH DESCRIPTION
    // =====================================================

    function growthText(growth) {

        const ne = language === "ne";


        if (growth === null || growth === undefined) {

            return ne

                ? "प्रतिशत तुलना गर्न अघिल्लो अवधिको पर्याप्त तथ्याङ्क छैन।"

                : "No previous volume is available for percentage comparison.";
        }


        if (growth > 0) {

            return ne

                ? `${percent(growth)} ले वृद्धि भएको छ।`

                : `Activity increased by ${percent(growth)}.`;
        }


        if (growth < 0) {

            return ne

                ? `${percent(Math.abs(growth))} ले घटेको छ।`

                : `Activity decreased by ${percent(Math.abs(growth))}.`;
        }


        return ne

            ? "गतिविधिमा परिवर्तन भएको छैन।"

            : "Activity remained unchanged.";
    }


    // =====================================================
    // GENERATE ASSISTANT ANSWERS
    // =====================================================

    function answer(intent) {

        const ne = language === "ne";

        const tx = data.transactions;

        const kyc = data.kyc;

        const pending = data.pendingWork;

        const lines = [];

        const periodText = reportingPeriod();


        switch (intent) {

            // ---------------------------------------------
            // SUMMARY
            // ---------------------------------------------

            case "summary":

                lines.push(
                    ne
                        ? `अवधि · ${periodText}`
                        : `Reporting period · ${periodText}`
                );


                if (tx) {

                    lines.push(
                        ne
                            ? `जम्मा कारोबार · ${n(tx.total)}`
                            : `Transactions · ${n(tx.total)}`
                    );

                    lines.push(
                        ne
                            ? `समीक्षा आवश्यक · ${n(tx.review)}`
                            : `Review required · ${n(tx.review)}`
                    );
                }


                if (kyc) {

                    lines.push(
                        ne
                            ? `KYC स्क्रिनिङ · ${n(kyc.total)}`
                            : `KYC screenings · ${n(kyc.total)}`
                    );
                }


                if (pending) {

                    lines.push(
                        ne
                            ? `सबै मितिका बाँकी KYC समीक्षा · ${n(pending.kyc)}`
                            : `My outstanding KYC reviews · ${n(pending.kyc)}`
                    );
                }


                addMessage(
                    lines.join("\n"),
                    "bot",
                    pending?.kyc > 0 ? kycAction() : []
                );

                return;


            // ---------------------------------------------
            // MY PENDING WORK
            // ---------------------------------------------

            case "pending":

                if (!pending) {

                    addMessage(t("unavailable"), "bot");

                    return;
                }


                if (pending.kyc === 0) {

                    addMessage(
                        ne
                            ? "अहिले तपाईंले समीक्षा गर्नुपर्ने KYC स्क्रिनिङ बाँकी छैन।"
                            : "You have no outstanding KYC reviews.",
                        "bot"
                    );

                    return;
                }


                addMessage(
                    ne

                        ? `तपाईंले ${n(pending.kyc)} वटा KYC ` +
                        "स्क्रिनिङ समीक्षा गर्न बाँकी छ।\n\n" +
                        "यसमा सबै मितिका बाँकी समीक्षाहरू समावेश छन्।"

                        : `You have ${n(pending.kyc)} KYC screenings ` +
                        "waiting for your review.\n\n" +
                        "This includes outstanding reviews across all dates.",

                    "bot",

                    kycAction()
                );

                return;


            // ---------------------------------------------
            // TRANSACTIONS
            // ---------------------------------------------

            case "transactions":

                if (!tx) {

                    addMessage(t("unavailable"), "bot");

                    return;
                }


                lines.push(periodText);


                if (tx.total === 0) {

                    lines.push(
                        ne
                            ? "यो अवधिमा कुनै कारोबार प्राप्त भएको छैन।"
                            : "No transactions were recorded during this period."
                    );


                    addMessage(
                        lines.join("\n"),
                        "bot",
                        [{
                            text: t("last7"),
                            url: dashboardLink("LAST_7_DAYS")
                        }]
                    );

                    return;
                }


                lines.push(
                    ne
                        ? `कुल कारोबार · ${n(tx.total)}`
                        : `Total transactions · ${n(tx.total)}`
                );


                lines.push(
                    ne
                        ? `प्रारम्भिक स्क्रिनिङ पूरा · ${n(tx.complete)}`
                        : `Preliminary screening complete · ${n(tx.complete)}`
                );


                lines.push(
                    ne
                        ? `समीक्षा आवश्यक · ${n(tx.review)}`
                        : `Review required · ${n(tx.review)}`
                );


                lines.push(
                    ne
                        ? `समीक्षा दर · ${percent(tx.reviewRate)}`
                        : `Review rate · ${percent(tx.reviewRate)}`
                );


                if (tx.other > 0) {

                    lines.push(
                        ne
                            ? `अन्य नतिजा · ${n(tx.other)}`
                            : `Other outcomes · ${n(tx.other)}`
                    );
                }


                addMessage(
                    lines.join("\n"),
                    "bot",
                    transactionAction()
                );

                return;


            // ---------------------------------------------
            // TRANSACTION REVIEW
            // ---------------------------------------------

            case "transactionReview":

                if (!tx) {

                    addMessage(t("unavailable"), "bot");

                    return;
                }


                addMessage(
                    ne

                        ? `${periodText}\n\n${n(tx.review)} वटा कारोबारमा ` +
                        "थप समीक्षा आवश्यक भएको नतिजा छ।"

                        : `${periodText}\n\n${n(tx.review)} transactions ` +
                        "have a review-required screening result.",

                    "bot",

                    transactionAction()
                );

                return;


            // ---------------------------------------------
            // KYC
            // ---------------------------------------------

            case "kyc":

                if (!kyc) {

                    addMessage(t("unavailable"), "bot");

                    return;
                }


                lines.push(periodText);


                lines.push(
                    ne
                        ? `जम्मा KYC स्क्रिनिङ · ${n(kyc.total)}`
                        : `Total KYC screenings · ${n(kyc.total)}`
                );


                lines.push(
                    ne
                        ? `मिलान नभएको · ${n(kyc.noMatch)}`
                        : `No match · ${n(kyc.noMatch)}`
                );


                lines.push(
                    ne
                        ? `सम्पन्न · ${n(kyc.completed)}`
                        : `Completed · ${n(kyc.completed)}`
                );


                lines.push(
                    ne
                        ? `समीक्षा बाँकी · ${n(kyc.pending)}`
                        : `Pending review · ${n(kyc.pending)}`
                );


                lines.push(
                    ne
                        ? `प्रक्रियामा · ${n(kyc.processing)}`
                        : `Processing · ${n(kyc.processing)}`
                );


                if (kyc.other > 0) {

                    lines.push(
                        ne
                            ? `अन्य नतिजा · ${n(kyc.other)}`
                            : `Other outcomes · ${n(kyc.other)}`
                    );
                }


                lines.push(
                    ne
                        ? "\nएउटै ग्राहकको एकभन्दा बढी स्क्रिनिङ हुन सक्छ।"
                        : "\nA customer can have multiple screening attempts."
                );


                addMessage(
                    lines.join("\n"),
                    "bot",
                    kycAction()
                );

                return;


            // ---------------------------------------------
            // MATCHES
            // ---------------------------------------------

            case "matches":

                if (!tx) {

                    addMessage(t("unavailable"), "bot");

                    return;
                }


                lines.push(periodText);

                lines.push(
                    ne
                        ? `TTR मिलान · ${n(tx.ttr)}`
                        : `TTR matches · ${n(tx.ttr)}`
                );

                lines.push(
                    ne
                        ? `सम्भावित OFAC मिलान · ${n(tx.ofac)}`
                        : `Potential OFAC matches · ${n(tx.ofac)}`
                );

                lines.push(
                    ne
                        ? `दुवै सर्त मिलेको · ${n(tx.both)}`
                        : `Matched both conditions · ${n(tx.both)}`
                );

                lines.push(
                    ne
                        ? `दोहोरिएको नजोडी जम्मा · ${n(tx.uniqueMatches)}`
                        : `Unique matched transactions · ${n(tx.uniqueMatches)}`
                );


                addMessage(
                    lines.join("\n"),
                    "bot",
                    transactionAction()
                );

                return;


            // ---------------------------------------------
            // TTR EXPLANATION
            // ---------------------------------------------

            case "ttr":

                if (!tx) {

                    addMessage(t("unavailable"), "bot");

                    return;
                }


                addMessage(
                    ne

                        ? "TTR ले तोकिएको रकमको सीमासम्बन्धी " +
                        "कारोबार पहिचान गर्न सहयोग गर्छ।\n\n" +
                        `${periodText}\n` +
                        `${n(tx.ttr)} वटा कारोबारले ` +
                        "तोकिएको सर्त पूरा गरेका छन्।"

                        : "TTR refers to threshold transaction reporting. " +
                        "It identifies transactions meeting configured " +
                        "threshold conditions.\n\n" +
                        `${periodText}\n` +
                        `${n(tx.ttr)} transactions matched these conditions.`,

                    "bot",

                    transactionAction()
                );

                return;


            // ---------------------------------------------
            // OFAC EXPLANATION
            // ---------------------------------------------

            case "ofac":

                if (!tx) {

                    addMessage(t("unavailable"), "bot");

                    return;
                }


                addMessage(
                    ne

                        ? "OFAC स्क्रिनिङले प्रतिबन्धसम्बन्धी सूचीमा " +
                        "सम्भावित मिलान खोज्छ।\n\n" +
                        `${periodText}\n` +
                        `${n(tx.ofac)} वटा सम्भावित मिलान भेटिएका छन्।\n\n` +
                        "अन्तिम निष्कर्षअघि सम्बन्धित विवरण जाँच गर्नुहोस्।"

                        : "OFAC screening identifies potential matches " +
                        "against configured sanctions information.\n\n" +
                        `${periodText}\n` +
                        `${n(tx.ofac)} potential matches were recorded.\n\n` +
                        "Review the matching information before reaching a conclusion.",

                    "bot",

                    transactionAction()
                );

                return;


            // ---------------------------------------------
            // PERIOD COMPARISON
            // ---------------------------------------------

            case "compare":

                lines.push(periodText);


                if (tx) {

                    lines.push(
                        ne
                            ? "\nकारोबार तुलना"
                            : "\nTransaction comparison"
                    );

                    lines.push(
                        ne
                            ? `हालको अवधि · ${n(tx.total)}`
                            : `Current period · ${n(tx.total)}`
                    );

                    lines.push(
                        ne
                            ? `अघिल्लो अवधि · ${n(tx.previous)}`
                            : `Previous period · ${n(tx.previous)}`
                    );

                    lines.push(growthText(tx.growth));
                }


                if (kyc) {

                    lines.push(
                        ne
                            ? "\nKYC तुलना"
                            : "\nKYC comparison"
                    );

                    lines.push(
                        ne
                            ? `हालको अवधि · ${n(kyc.total)}`
                            : `Current period · ${n(kyc.total)}`
                    );

                    lines.push(
                        ne
                            ? `अघिल्लो अवधि · ${n(kyc.previous)}`
                            : `Previous period · ${n(kyc.previous)}`
                    );

                    lines.push(growthText(kyc.growth));
                }


                addMessage(
                    lines.join("\n"),
                    "bot"
                );

                return;


            // ---------------------------------------------
            // HELP
            // ---------------------------------------------

            case "help":

                lines.push(
                    ne
                        ? "तपाईं यी प्रश्नहरू सोध्न सक्नुहुन्छ।"
                        : "You can ask these questions."
                );


                if (tx) {

                    lines.push(
                        ne
                            ? "• कति कारोबार भयो?"
                            : "• How many transactions were received?"
                    );

                    lines.push(
                        ne
                            ? "• OFAC भनेको के हो?"
                            : "• What does OFAC mean?"
                    );
                }


                if (kyc) {

                    lines.push(
                        ne
                            ? "• KYC को नतिजा देखाउनुहोस्।"
                            : "• Explain my KYC results."
                    );
                }


                if (pending) {

                    lines.push(
                        ne
                            ? "• मेरो काम के बाँकी छ?"
                            : "• What is my pending work?"
                    );
                }


                lines.push(
                    ne
                        ? "• अघिल्लो अवधिसँग तुलना गर्नुहोस्।"
                        : "• Compare with the previous period."
                );


                addMessage(lines.join("\n"), "bot");

                return;


            default:

                addMessage(t("unknown"), "bot");

                return;
        }
    }


    // =====================================================
    // QUESTION IDENTIFICATION
    // =====================================================

    function identifyQuestion(question) {

        const text = question
            .toLowerCase()
            .trim();


        if (/help|सहयोग|मद्दत/.test(text)) {
            return "help";
        }


        if (/compare|growth|difference|increase|decrease|तुलना|वृद्धि|घट्यो|बढ्यो/.test(text)) {
            return "compare";
        }


        if (/ofac|ओफ्याक/.test(text)) {
            return "ofac";
        }


        if (/ttr|threshold|टीटीआर/.test(text)) {
            return "ttr";
        }


        if (/transaction|transaction screening|कारोबार|लेनदेन/.test(text) &&
            /review|pending|समीक्षा|बाँकी/.test(text)) {

            return "transactionReview";
        }


        if (/my pending|my tasks|my work|workload|मेरो काम|मेरो बाँकी|काम बाँकी/.test(text)) {
            return "pending";
        }


        if (/kyc|customer screening|केवाईसी|ग्राहक/.test(text)) {
            return "kyc";
        }


        if (/pending|tasks|बाँकी/.test(text)) {
            return "pending";
        }


        if (/matches|matching|sanctions|मिलान|म्याच/.test(text)) {
            return "matches";
        }


        if (/transaction|transfer|कारोबार|लेनदेन/.test(text)) {
            return "transactions";
        }


        if (/summary|dashboard|explain|overview|result|सारांश|विवरण|नतिजा/.test(text)) {
            return "summary";
        }


        return "unknown";
    }


    // =====================================================
    // DATE REQUEST IDENTIFICATION
    // =====================================================

    function requestedPeriod(question) {

        const text = question.toLowerCase();


        if (/last 30 days|पछिल्लो ३० दिन|पछिल्लो 30 दिन/.test(text)) {
            return "LAST_30_DAYS";
        }


        if (/last 7 days|पछिल्लो ७ दिन|पछिल्लो 7 दिन/.test(text)) {
            return "LAST_7_DAYS";
        }


        if (/\byesterday\b|हिजो/.test(text)) {
            return "YESTERDAY";
        }


        if (/\btoday\b|आज/.test(text)) {
            return "TODAY";
        }


        return null;
    }


    function periodName(value) {

        const names = {
            TODAY: t("today"),
            YESTERDAY: t("yesterday"),
            LAST_7_DAYS: t("last7"),
            LAST_30_DAYS: t("last30")
        };

        return names[value] ?? value;
    }


    // =====================================================
    // PROCESS TYPED QUESTION
    // =====================================================

    function ask(question) {

        const text = question.trim();

        if (!text) {
            return;
        }


        // Automatic Nepali recognition.

        if (/[\u0900-\u097F]/.test(text)) {
            changeLanguage("ne");
        }


        addMessage(text, "user");


        const intent = identifyQuestion(text);

        const requested = requestedPeriod(text);


        if (requested &&
            requested !== data.period &&
            intent !== "pending" &&
            intent !== "help") {

            const response =
                language === "ne"

                    ? `अहिले देखाइएको अवधि ${reportingPeriod()} हो।\n\n` +
                    `${periodName(requested)} को विवरण हेर्न तलको बटन थिच्नुहोस्।`

                    : `The dashboard currently shows ${reportingPeriod()}.\n\n` +
                    `Open ${periodName(requested)} to view that period's results.`;


            addMessage(
                response,
                "bot",
                [{
                    text: periodName(requested) + " →",
                    url: dashboardLink(requested)
                }]
            );

            return;
        }


        answer(intent);
    }


    // =====================================================
    // QUICK QUESTIONS
    // =====================================================

    chat.querySelectorAll("[data-sd-question]")
        .forEach(button => {

            button.addEventListener("click", function () {

                const intent = button.dataset.sdQuestion;

                addMessage(t(intent), "user");

                answer(intent);
            });
        });


    // =====================================================
    // CHANGE LANGUAGE
    // =====================================================

    chat.querySelectorAll("[data-sd-language]")
        .forEach(button => {

            button.addEventListener("click", function () {

                const selected =
                    button.dataset.sdLanguage;


                if (selected === language) {
                    return;
                }


                changeLanguage(selected);


                addMessage(
                    selected === "ne"
                        ? "अब म नेपालीमा उत्तर दिनेछु।"
                        : "I will now answer in English.",
                    "bot"
                );
            });
        });


    // =====================================================
    // CLEAR CONVERSATION
    // =====================================================

    clear.addEventListener("click", function () {

        messages.replaceChildren();

        input.value = "";

        welcome();

        input.focus();
    });


    // =====================================================
    // SUBMIT QUESTION
    // =====================================================

    chatForm.addEventListener("submit", function (event) {

        event.preventDefault();

        const question = input.value.trim();

        if (!question) {
            input.focus();
            return;
        }


        input.value = "";

        ask(question);

        input.focus();
    });


    // =====================================================
    // DASHBOARD SHORTCUTS
    // =====================================================

    document.querySelectorAll("[data-sd-open]")
        .forEach(button => {

            button.addEventListener("click", function () {

                openChat();

                const intent = button.dataset.sdOpen;

                addMessage(t(intent), "user");

                answer(intent);
            });
        });


    // =====================================================
    // INITIAL LANGUAGE
    // =====================================================

    changeLanguage("en");

})();