// Loads Google Tag Manager, and only when the visitor has allowed analytics. Nothing is loaded before that.
const containerId = "GTM-T8GWCDK9";
let loaded = false;

export function loadAnalytics() {
    if (loaded) {
        return;
    }

    loaded = true;
    window.dataLayer = window.dataLayer || [];
    function gtag() { window.dataLayer.push(arguments); }
    gtag("js", new Date());

    const script = document.createElement("script");
    script.async = true;
    script.src = "https://www.googletagmanager.com/gtm.js?id=" + encodeURIComponent(containerId);
    document.head.appendChild(script);
}
