// Copies text to the clipboard. The browser allows this only on a secure page (https or localhost), which the site is.
// A refusal by the browser rejects the promise, and the caller shows a message.
export async function copyText(text) {
    await navigator.clipboard.writeText(text);
}
