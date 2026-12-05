(() => {
    "use strict";
    if (window.recaptchaSpamDefense) return;

    let apiPromise;
    function withTimeout(promise, message) {
        return new Promise((resolve, reject) => {
            const timer = setTimeout(() => reject(new Error(message)), 15000);
            Promise.resolve(promise).then(value => {
                clearTimeout(timer);
                resolve(value);
            }, error => {
                clearTimeout(timer);
                reject(error);
            });
        });
    }

    function loadApi() {
        if (apiPromise) return apiPromise;
        apiPromise = withTimeout(new Promise((resolve, reject) => {
            const ready = () => window.grecaptcha.ready(() => resolve(window.grecaptcha));
            if (window.grecaptcha?.render) { ready(); return; }
            window.recaptchaSpamDefenseLoaded = ready;
            // Reuse an existing Google loader if the application supplied one.
            const existing = document.querySelector('script[src*="/recaptcha/api.js"]');
            if (existing) {
                if (window.grecaptcha?.ready) ready();
                else existing.addEventListener("load", ready, { once: true });
                existing.addEventListener("error", () => reject(new Error("reCAPTCHA could not load.")), { once: true });
                return;
            }
            const script = document.createElement("script");
            script.src = "https://www.google.com/recaptcha/api.js?render=explicit&onload=recaptchaSpamDefenseLoaded";
            script.async = true;
            script.onerror = () => reject(new Error("reCAPTCHA could not load. Check your connection and reload."));
            document.head.appendChild(script);
        }), "reCAPTCHA took too long to load. Please reload and try again.");
        return apiPromise;
    }

    function init(root = document) {
        root.querySelectorAll("[data-rsd]").forEach(element => {
            if (element.dataset.rsdInitialized) return;
            element.dataset.rsdInitialized = "true";
            const form = element.closest("form");
            const token = element.querySelector("[data-rsd-token]");
            const error = element.querySelector("[data-rsd-error]");
            const showError = message => { error.textContent = message; error.hidden = !message; };
            if (!form) { showError("Place reCAPTCHA inside a form."); return; }
            if (form.querySelectorAll("[data-rsd]").length !== 1) {
                showError("Use one reCAPTCHA per form; separate forms can use different versions.");
                form.addEventListener("submit", event => event.preventDefault());
                return;
            }

            const v3 = element.dataset.rsd === "V3";
            let api, widgetId, busy = false, resubmitting = false;
            const initialized = loadApi().then(google => {
                api = google;
                widgetId = google.render(element.querySelector("[data-rsd-widget]"), {
                    sitekey: element.dataset.sitekey,
                    size: v3 ? "invisible" : "normal",
                    badge: "inline",
                    callback: value => { if (!v3) { token.value = value; showError(""); } },
                    "expired-callback": () => { token.value = ""; if (!v3) showError("reCAPTCHA expired. Please complete it again."); },
                    "error-callback": () => { token.value = ""; showError("reCAPTCHA failed. Please try again or reload."); }
                });
            });
            // Handle load failures even when the form has never been submitted.
            initialized.catch(e => showError(e.message));

            form.addEventListener("reset", () => {
                token.value = "";
                if (api && widgetId !== undefined) api.reset(widgetId);
                showError("");
            });
            form.addEventListener("submit", async event => {
                if (resubmitting) return;
                if (event.defaultPrevented) return;
                if (!v3) {
                    if (!token.value) { event.preventDefault(); showError("Please complete the reCAPTCHA checkbox."); }
                    return;
                }
                event.preventDefault();
                if (busy) return;
                // Respect MVC unobtrusive validation before requesting a short-lived token.
                if (!form.checkValidity() || (window.jQuery?.fn?.valid && !window.jQuery(form).valid())) return;
                busy = true;
                const submitter = event.submitter;
                const wasDisabled = submitter?.disabled;
                if (submitter) submitter.disabled = true;
                form.setAttribute("aria-busy", "true");
                token.value = "";
                showError("");
                try {
                    await initialized;
                    api.reset(widgetId);
                    // Google's explicit V3 API executes the rendered client ID, not the V2 key.
                    const value = await withTimeout(api.execute(widgetId, { action: element.dataset.action }),
                        "reCAPTCHA took too long. Please try again.");
                    if (!value) throw new Error("reCAPTCHA returned no token. Please try again.");
                    token.value = value;
                    if (submitter) submitter.disabled = wasDisabled;
                    resubmitting = true;
                    try {
                        // Preserve HTML validation, other submit listeners and the clicked button.
                        if (submitter?.form === form) form.requestSubmit(submitter);
                        else form.requestSubmit();
                    } finally {
                        resubmitting = false;
                        // If another handler cancels submission, the next attempt gets a new token.
                        token.value = "";
                    }
                } catch (e) {
                    token.value = "";
                    showError(e.message || "reCAPTCHA failed. Please try again.");
                } finally {
                    busy = false;
                    if (submitter) submitter.disabled = wasDisabled;
                    form.removeAttribute("aria-busy");
                }
            });
        });
    }

    window.recaptchaSpamDefense = { init };
    if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", () => init());
    else init();
})();
