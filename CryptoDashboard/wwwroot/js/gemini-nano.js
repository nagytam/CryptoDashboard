// Gemini Nano, run inside this browser by Chrome's built-in Prompt API (the LanguageModel global).
//
// Chrome provides one model for the whole browser. This module only asks whether it is here, brings
// it here if it is not (a download that needs a click), and answers prompts with it. The C# side
// (BrowserGeminiNanoClient) does the OpenAI-compatible work: it turns chat messages and tools into
// the single prompt this API takes, and reads tool calls back out of the reply.

// English in and out. Chrome reports a model as unavailable for a language it was not told about.
const OPTIONS = {
    expectedInputs: [{ type: "text", languages: ["en"] }],
    expectedOutputs: [{ type: "text", languages: ["en"] }],
};

/** True when this browser exposes the Prompt API at all. */
export function isSupported() {
    return typeof LanguageModel !== "undefined" && typeof LanguageModel.create === "function";
}

/** Chrome's word for the model: "unavailable", "downloadable", "downloading" or "available". */
export async function availability() {
    if (!isSupported()) {
        return "unavailable";
    }

    try {
        return await LanguageModel.availability(OPTIONS);
    } catch (error) {
        // Chrome throws, rather than answering, on builds where the feature is switched off.
        return "unavailable";
    }
}

/**
 * Downloads the model if Chrome does not have it yet. Must run from a click: Chrome refuses to start
 * a multi-gigabyte download on a page's own initiative. Progress goes to dotNetRef.OnDownloadProgress
 * as a fraction from 0 to 1.
 */
export async function download(dotNetRef) {
    if (!isSupported()) {
        throw new Error("This browser has no Prompt API. Chrome's built-in AI is desktop Chrome only.");
    }

    let last = -1;

    const session = await LanguageModel.create({
        ...OPTIONS,
        monitor(monitor) {
            monitor.addEventListener("downloadprogress", event => {
                // The spec reports a 0..1 fraction. Older builds reported bytes against event.total.
                const fraction = event.loaded > 1 && event.total > 0 ? event.loaded / event.total : event.loaded;
                const clamped = Math.max(0, Math.min(1, fraction || 0));

                // Chrome fires far more often than a UI needs.
                if (clamped - last < 0.01 && clamped < 1) {
                    return;
                }

                last = clamped;
                dotNetRef.invokeMethodAsync("OnDownloadProgress", clamped);
            });
        },
    });

    session.destroy();
}

/**
 * Answers one prompt. A fresh session per call, seeded with the system prompt: the caller sends the
 * whole conversation each time, so a session that remembered earlier turns would answer them twice.
 */
export async function prompt(systemPrompt, conversation) {
    if (!isSupported()) {
        throw new Error("This browser has no Prompt API. Chrome's built-in AI is desktop Chrome only.");
    }

    const session = await LanguageModel.create({
        ...OPTIONS,
        initialPrompts: [{ role: "system", content: systemPrompt }],
    });

    try {
        return await session.prompt(conversation);
    } finally {
        session.destroy();
    }
}
