// Browser notifications for the price and portfolio alerts. The browser lets a page ask for permission only from a click,
// so the page asks when the visitor presses its button. A notice is shown only when the permission has been granted.
// "unsupported" means the browser has no Notification API (or the page is not allowed to use it).

export function permission() {
    return "Notification" in window ? Notification.permission : "unsupported";
}

export async function requestPermission() {
    if (!("Notification" in window)) {
        return "unsupported";
    }

    return await Notification.requestPermission();
}

// Returns true when the notice was shown. Some mobile browsers refuse to show a notice from a page, and that is not an error.
export function show(title, body) {
    if (!("Notification" in window) || Notification.permission !== "granted") {
        return false;
    }

    try {
        new Notification(title, { body });
        return true;
    } catch {
        return false;
    }
}
