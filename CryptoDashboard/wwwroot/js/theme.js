// Sets the look of the page. The stylesheet has one block of colours per theme, selected by the data-theme attribute
// of the html element. The default theme has no attribute, so the light colours are the ones set on :root.
export function setDocumentTheme(code) {
    if (!code || code === "default") {
        document.documentElement.removeAttribute("data-theme");
    } else {
        document.documentElement.setAttribute("data-theme", code);
    }
}
