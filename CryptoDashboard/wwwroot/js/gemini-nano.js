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
        const fitted = await fitConversation(session, conversation);
        return await session.prompt(fitted);
    } finally {
        session.destroy();
    }
}

/**
 * What this page needs to know to explain why Gemini Nano is or is not here. Every probe is guarded,
 * so the diagnostics themselves never throw.
 */
export async function diagnostics() {
    const nav = navigator;
    const ua = nav.userAgent || "";
    const chrome = /Chrome\/([\d.]+)/.exec(ua);
    const info = {
        secureContext: window.isSecureContext === true,
        origin: location.origin,
        userAgent: ua,
        chromeVersion: chrome ? chrome[1] : null,
        platform: nav.userAgentData?.platform || nav.platform || "unknown",
        mobile: nav.userAgentData?.mobile ?? /Android|iPhone|iPad/.test(ua),
        promptApi: isSupported(),
        webGpu: "gpu" in nav,
        cpuThreads: nav.hardwareConcurrency ?? null,
        deviceMemoryGb: nav.deviceMemory ?? null,
        availability: null,
        availabilityError: null,
        params: null,
        paramsError: null,
    };

    if (!info.promptApi) {
        return info;
    }

    try {
        info.availability = await LanguageModel.availability(OPTIONS);
    } catch (error) {
        info.availabilityError = String(error?.message || error);
    }

    // The sampling defaults are informational only. Chrome builds differ: some expose params() as a
    // function, some expose it as a plain object, and some not at all. Only a real failure is reported.
    if (typeof LanguageModel.params === "function") {
        try {
            info.params = toParams(await LanguageModel.params());
        } catch (error) {
            info.paramsError = String(error?.message || error);
        }
    } else if (LanguageModel.params && typeof LanguageModel.params === "object") {
        info.params = toParams(LanguageModel.params);
    }

    return info;
}

function toParams(params) {
    return params
        ? { defaultTopK: params.defaultTopK, maxTopK: params.maxTopK, defaultTemperature: params.defaultTemperature, maxTemperature: params.maxTemperature }
        : null;
}

/** Runs a one-word prompt and reports the reply and how long it took. Used to prove the model loads and answers. */
export async function testPrompt() {
    const started = performance.now();
    try {
        const reply = await prompt("You are a connectivity check.", "Reply with the single word OK.");
        return { ok: true, reply: String(reply).trim(), milliseconds: Math.round(performance.now() - started), error: null };
    } catch (error) {
        return { ok: false, reply: null, milliseconds: Math.round(performance.now() - started), error: String(error?.message || error) };
    }
}

/** Tokens kept free for the answer itself. */
const REPLY_RESERVE = 64;

/**
 * Drops the oldest lines of the transcript until it fits the session's context window, as Chrome
 * measures it. The window differs by device and build, so the C# side cannot know the right size.
 * The last line (the open "Assistant:" turn) is always kept.
 */
async function fitConversation(session, conversation) {
    const lines = conversation.split("\n");
    const room = session.contextWindow - session.contextUsage - REPLY_RESERVE;

    while (lines.length > 1) {
        const text = lines.join("\n");
        if (await session.measureContextUsage(text) <= room) {
            return text;
        }

        lines.shift();
    }

    return lines.join("\n");
}
