// Sets the language of the document, so that screen readers and hyphenation follow the language the app shows.
// The languages the browser prefers, in order, e.g. ["de-AT", "en"].
export function browserLanguages() {
    return navigator.languages ? Array.from(navigator.languages) : [navigator.language];
}

export function setDocumentLanguage(code) {
    document.documentElement.lang = code;
}
