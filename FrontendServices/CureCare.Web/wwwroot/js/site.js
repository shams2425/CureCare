// CureCare Global UI Behavior: form loading states and accessibility helpers
(function () {
    "use strict";

    document.addEventListener("DOMContentLoaded", function () {
        const loadingForms = document.querySelectorAll("form.cc-loading-form");

        loadingForms.forEach(function (form) {
            form.addEventListener("submit", function (event) {
                // Respect jQuery Unobtrusive Validation if loaded
                if (typeof window.jQuery !== "undefined" && typeof window.jQuery.fn.valid === "function") {
                    if (!window.jQuery(form).valid()) {
                        return;
                    }
                }

                const submitter = event.submitter instanceof HTMLButtonElement
                    ? event.submitter
                    : form.querySelector("button[type='submit']");

                if (!submitter || submitter.dataset.ccSubmitting === "true") {
                    return;
                }

                submitter.dataset.ccSubmitting = "true";

                // Preserve submitter name/value as hidden input when disabling button
                if (submitter.name) {
                    const hidden = document.createElement("input");
                    hidden.type = "hidden";
                    hidden.name = submitter.name;
                    hidden.value = submitter.value;
                    form.appendChild(hidden);
                }

                const loadingText = submitter.getAttribute("data-loading-text") || "Processing...";
                submitter.disabled = true;
                submitter.innerHTML =
                    '<span class="spinner-border spinner-border-sm" role="status" aria-hidden="true"></span> ' +
                    loadingText;
            });
        });
    });
})();
