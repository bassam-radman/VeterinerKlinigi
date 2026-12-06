
// @ts-nocheck
(function () {
    "use strict";

    const jq = window.jQuery;

    if (!jq || !jq.validator) {
        return;
    }

    // Turkce ondalik sayilari kabul et.
    jq.validator.methods.number = function (value, element) {
        return this.optional(element) ||
            /^\d+(,\d+)?$/.test(value.trim());
    };

    // Ondalik sayilarin aralik kontrolu.
    jq.validator.methods.range = function (value, element, params) {
        if (this.optional(element)) {
            return true;
        }

        if (!/^\d+(,\d+)?$/.test(value.trim())) {
            return false;
        }

        const sayi = Number(value.replace(",", "."));
        const min = Number(String(params[0]).replace(",", "."));
        const max = Number(String(params[1]).replace(",", "."));

        return Number.isFinite(sayi) &&
            sayi >= min &&
            sayi <= max;
    };
})();
