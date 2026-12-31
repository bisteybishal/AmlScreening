(function () {

    "use strict";

    // =====================================================
    // COMPLIANCE RULE TYPES
    // =====================================================

    const RuleTypes = Object.freeze({

        AmountThreshold: "AmountThreshold",

        Velocity: "Velocity"

    });


    // =====================================================
    // COMPLIANCE ACTIONS
    // =====================================================

    const RuleActions = Object.freeze({

        Allow: "ALLOW",

        Review: "REVIEW",

        Block: "BLOCK"

    });


    // =====================================================
    // INITIALIZE COMPLIANCE RULE FORM
    // =====================================================

    function initializeComplianceRules() {

        // -------------------------------------------------
        // BASIC RULE INFORMATION
        // -------------------------------------------------

        const ruleType =
            document.getElementById("RuleType");

        if (!ruleType) {
            return;
        }

        const form = ruleType.closest("form");

        if (!form) {
            return;
        }

        // Prevent duplicate initialization

        if (form.dataset.complianceInitialized === "true") {
            return;
        }


        // -------------------------------------------------
        // RULE CONFIGURATION SECTIONS
        // -------------------------------------------------

        const amountConfiguration =
            form.querySelector("#amountConfiguration");

        const velocityConfiguration =
            form.querySelector("#velocityConfiguration");

        const ruleTypeDescription =
            form.querySelector("#ruleTypeDescription");


        // -------------------------------------------------
        // AMOUNT THRESHOLD FIELDS
        // -------------------------------------------------

        const thresholdAmount =
            form.querySelector("#ThresholdAmount");

        const currency =
            form.querySelector("#Currency");


        // -------------------------------------------------
        // VELOCITY FIELDS
        // -------------------------------------------------

        const transactionCount =
            form.querySelector("#TransactionCount");

        const lookbackMinutes =
            form.querySelector("#LookbackMinutes");


        // -------------------------------------------------
        // RISK CONFIGURATION FIELDS
        // -------------------------------------------------

        const riskScore =
            form.querySelector("#RiskScore");

        const action =
            form.querySelector("#Action");


        // -------------------------------------------------
        // LIVE PREVIEW ELEMENTS
        // -------------------------------------------------

        const rulePreview =
            form.querySelector("#rulePreview");

        const previewRiskScore =
            form.querySelector("#previewRiskScore");

        const previewAction =
            form.querySelector("#previewAction");


        // -------------------------------------------------
        // VERIFY REQUIRED HTML ELEMENTS
        // -------------------------------------------------

        if (
            !amountConfiguration ||
            !velocityConfiguration ||
            !thresholdAmount ||
            !currency ||
            !transactionCount ||
            !lookbackMinutes ||
            !riskScore ||
            !action ||
            !rulePreview ||
            !previewRiskScore ||
            !previewAction ||
            !ruleTypeDescription
        ) {

            console.warn(
                "Compliance rule configuration elements are missing."
            );

            return;
        }

        form.dataset.complianceInitialized = "true";


        // =================================================
        // FORMAT TRANSACTION AMOUNT
        // =================================================

        function formatAmount(amount) {

            return new Intl.NumberFormat("en-US", {

                minimumFractionDigits: 2,

                maximumFractionDigits: 2

            }).format(amount);
        }


        // =================================================
        // FORMAT TRANSACTION COUNT
        // =================================================

        function formatCount(count) {

            return new Intl.NumberFormat("en-US")
                .format(count);
        }


        // =================================================
        // FORMAT LOOKBACK TIME
        // =================================================

        function formatLookback(minutes) {

            if (minutes % 1440 === 0) {

                const days = minutes / 1440;

                return `${days} ${days === 1 ? "day" : "days"}`;
            }

            if (minutes % 60 === 0) {

                const hours = minutes / 60;

                return `${hours} ${hours === 1 ? "hour" : "hours"}`;
            }

            return `${minutes} ${minutes === 1 ? "minute" : "minutes"}`;
        }


        // =================================================
        // SHOW OR HIDE CONFIGURATION SECTION
        // =================================================

        function toggleSection(section, isVisible) {

            if (!section) {
                return;
            }

            section.hidden = !isVisible;

            section.classList.toggle(
                "d-none",
                !isVisible
            );

            section.setAttribute(
                "aria-hidden",
                String(!isVisible)
            );

            const fields = section.querySelectorAll(
                "input, select, textarea"
            );

            fields.forEach(function (field) {

                field.disabled = !isVisible;

                field.required = isVisible;

            });
        }


        // =================================================
        // UPDATE RULE TYPE CONFIGURATION
        // =================================================

        function updateRuleConfiguration() {

            const selectedRuleType =
                ruleType.value;

            switch (selectedRuleType) {

                // =========================================
                // AMOUNT THRESHOLD
                // =========================================

                case RuleTypes.AmountThreshold:

                    toggleSection(
                        amountConfiguration,
                        true
                    );

                    toggleSection(
                        velocityConfiguration,
                        false
                    );

                    ruleTypeDescription.textContent =
                        "Monitor individual transactions that reach " +
                        "or exceed a configured amount.";

                    break;


                // =========================================
                // TRANSACTION VELOCITY
                // =========================================

                case RuleTypes.Velocity:

                    toggleSection(
                        amountConfiguration,
                        false
                    );

                    toggleSection(
                        velocityConfiguration,
                        true
                    );

                    ruleTypeDescription.textContent =
                        "Monitor transaction frequency within " +
                        "a configured time period.";

                    break;


                // =========================================
                // NO RULE SELECTED
                // =========================================

                default:

                    toggleSection(
                        amountConfiguration,
                        false
                    );

                    toggleSection(
                        velocityConfiguration,
                        false
                    );

                    ruleTypeDescription.textContent =
                        "Select a compliance rule type to continue.";

                    break;
            }

            updateRulePreview();
        }


        // =================================================
        // UPDATE RISK SCORE BADGE
        // =================================================

        function updateRiskScoreBadge() {

            const rawScore =
                riskScore.value.trim();

            const score =
                Number(rawScore);

            previewRiskScore.className =
                "badge";

            if (
                rawScore === "" ||
                !Number.isInteger(score) ||
                score < 0 ||
                score > 100
            ) {

                previewRiskScore.classList.add(
                    "bg-secondary"
                );

                previewRiskScore.textContent =
                    "Risk Score: Invalid";

                return;
            }

            previewRiskScore.textContent =
                `Risk Score: ${score}`;

            previewRiskScore.classList.add(
                "bg-primary"
            );
        }


        // =================================================
        // UPDATE ACTION BADGE
        // =================================================

        function updateActionBadge() {

            const selectedAction =
                action.value.trim().toUpperCase();

            previewAction.className = "badge";

            switch (selectedAction) {

                case RuleActions.Allow:

                    previewAction.classList.add(
                        "bg-success"
                    );

                    previewAction.textContent =
                        "Action: Allow";

                    break;


                case RuleActions.Review:

                    previewAction.classList.add(
                        "bg-warning",
                        "text-dark"
                    );

                    previewAction.textContent =
                        "Action: Review";

                    break;


                case RuleActions.Block:

                    previewAction.classList.add(
                        "bg-danger"
                    );

                    previewAction.textContent =
                        "Action: Block";

                    break;


                default:

                    previewAction.classList.add(
                        "bg-secondary"
                    );

                    previewAction.textContent =
                        "Action: Not Selected";

                    break;
            }
        }


        // =================================================
        // GET ACTION DESCRIPTION
        // =================================================

        function getActionDescription() {

            const selectedAction =
                action.value.trim().toUpperCase();

            switch (selectedAction) {

                case RuleActions.Allow:

                    return "The configured action is Allow.";

                case RuleActions.Review:

                    return "The rule recommends manual review.";

                case RuleActions.Block:

                    return "The rule recommends blocking the transaction.";

                default:

                    return "";
            }
        }


        // =================================================
        // GENERATE AMOUNT THRESHOLD PREVIEW
        // =================================================

        function generateAmountPreview() {

            const amount =
                Number(thresholdAmount.value);

            const currencyCode =
                currency.value.trim().toUpperCase();

            if (
                !thresholdAmount.value ||
                !Number.isFinite(amount) ||
                amount <= 0 ||
                !thresholdAmount.validity.valid
            ) {

                return {
                    valid: false,
                    message:
                        "Enter a valid threshold amount greater than zero."
                };
            }

            if (!/^[A-Z]{3}$/.test(currencyCode)) {

                return {
                    valid: false,
                    message:
                        "Enter a valid three-letter currency code."
                };
            }

            return {

                valid: true,

                message:
                    `This rule triggers when an individual transaction ` +
                    `reaches ${currencyCode} ${formatAmount(amount)} ` +
                    `or more. ${getActionDescription()}`

            };
        }


        // =================================================
        // GENERATE VELOCITY PREVIEW
        // =================================================

        function generateVelocityPreview() {

            const count =
                Number(transactionCount.value);

            const minutes =
                Number(lookbackMinutes.value);

            if (
                !transactionCount.value ||
                !Number.isInteger(count) ||
                count <= 0 ||
                count > 2147483647
            ) {

                return {
                    valid: false,
                    message:
                        "Enter a valid transaction count greater than zero."
                };
            }

            if (
                !lookbackMinutes.value ||
                !Number.isInteger(minutes) ||
                minutes <= 0 ||
                minutes > 2147483647
            ) {

                return {
                    valid: false,
                    message:
                        "Enter a valid lookback period greater than zero."
                };
            }

            const transactionLabel =
                count === 1
                    ? "transaction"
                    : "transactions";

            return {

                valid: true,

                message:
                    `This rule triggers when the partner records ` +
                    `${formatCount(count)} or more ${transactionLabel} ` +
                    `within ${formatLookback(minutes)}. ` +
                    `${getActionDescription()}`

            };
        }


        // =================================================
        // UPDATE LIVE RULE PREVIEW
        // =================================================

        function updateRulePreview() {

            const selectedRuleType =
                ruleType.value;

            let result = {

                valid: false,

                message:
                    "Select a rule type to preview the configuration."

            };

            switch (selectedRuleType) {

                case RuleTypes.AmountThreshold:

                    result = generateAmountPreview();

                    break;


                case RuleTypes.Velocity:

                    result = generateVelocityPreview();

                    break;
            }


            // Update preview text safely

            rulePreview.textContent =
                result.message;


            // Update preview styling

            rulePreview.classList.toggle(
                "text-muted",
                !result.valid
            );

            rulePreview.classList.toggle(
                "fw-semibold",
                result.valid
            );


            // Update risk and action badges

            updateRiskScoreBadge();

            updateActionBadge();
        }


        // =================================================
        // NORMALIZE CURRENCY
        // =================================================

        function normalizeCurrency() {

            const normalizedValue =
                currency.value.toUpperCase();

            if (currency.value !== normalizedValue) {

                const start =
                    currency.selectionStart;

                const end =
                    currency.selectionEnd;

                currency.value = normalizedValue;

                if (
                    start !== null &&
                    end !== null
                ) {

                    currency.setSelectionRange(
                        start,
                        end
                    );
                }
            }
        }


        // =================================================
        // RULE TYPE CHANGE EVENT
        // =================================================

        ruleType.addEventListener(
            "change",
            updateRuleConfiguration
        );


        // =================================================
        // CURRENCY CHANGE EVENT
        // =================================================

        currency.addEventListener(
            "input",
            normalizeCurrency
        );

        currency.addEventListener(
            "blur",
            function () {

                currency.value =
                    currency.value.trim().toUpperCase();

                updateRulePreview();
            }
        );


        // =================================================
        // LIVE PREVIEW EVENT LISTENERS
        // =================================================

        const previewFields = [

            thresholdAmount,

            currency,

            transactionCount,

            lookbackMinutes,

            riskScore,

            action
        ];

        previewFields.forEach(function (field) {

            field.addEventListener(
                "input",
                updateRulePreview
            );

            field.addEventListener(
                "change",
                updateRulePreview
            );
        });


        // =================================================
        // FORM SUBMISSION
        // =================================================

        form.addEventListener(
            "submit",
            function () {

                if (!currency.disabled) {

                    currency.value =
                        currency.value.trim().toUpperCase();
                }

                // Ensure irrelevant configuration fields
                // remain disabled during submission.

                updateRuleConfiguration();
            }
        );


        // =================================================
        // FORM RESET
        // =================================================

        form.addEventListener(
            "reset",
            function () {

                window.setTimeout(
                    updateRuleConfiguration,
                    0
                );
            }
        );


        // =================================================
        // RESTORE FORM WHEN USING BROWSER BACK BUTTON
        // =================================================

        window.addEventListener(
            "pageshow",
            updateRuleConfiguration
        );


        // =================================================
        // INITIAL PAGE LOAD
        // =================================================

        normalizeCurrency();

        updateRuleConfiguration();
    }


    // =====================================================
    // DOCUMENT READY
    // =====================================================

    if (document.readyState === "loading") {

        document.addEventListener(
            "DOMContentLoaded",
            initializeComplianceRules
        );

    }
    else {

        initializeComplianceRules();
    }

})();