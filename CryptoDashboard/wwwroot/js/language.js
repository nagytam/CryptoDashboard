// Sets the language of the document, so that screen readers and hyphenation follow the language the app shows.
export function setDocumentLanguage(code) {
    document.documentElement.lang = code;
}
