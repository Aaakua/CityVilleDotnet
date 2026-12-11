/* Local preference only. Never modifies the SWF, session or gameplay data. */
(() => {
    "use strict";
    const key = "cityville.portal.theme";
    const root = document.documentElement;
    const normalize = value => value === "dark" ? "dark" : "light";
    let theme = "light";
    try { theme = normalize(window.localStorage.getItem(key)); } catch { /* storage unavailable */ }
    const sync = () => {
        root.dataset.cvTheme = theme;
        document.querySelectorAll("[data-cv-theme-toggle]").forEach(input => {
            input.checked = theme === "dark";
        });
    };
    // Apply before the page is painted, without a global filter.
    root.dataset.cvTheme = theme;
    const init = () => {
        document.querySelectorAll("[data-cv-theme-switch]").forEach(label => {
            const input = label.querySelector("[data-cv-theme-toggle]");
            if (!input) return;
            label.hidden = false;
            input.addEventListener("change", () => {
                theme = input.checked ? "dark" : "light";
                sync();
                try { window.localStorage.setItem(key, theme); } catch { /* still works this session */ }
            });
        });
        sync();
    };
    window.addEventListener("storage", event => {
        if (event.key !== key && event.key !== null) return;
        theme = normalize(event.newValue);
        sync();
    });
    if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", init, { once: true });
    else init();
})();
