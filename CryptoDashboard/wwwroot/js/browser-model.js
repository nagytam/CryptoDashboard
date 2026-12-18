// The AI model that runs inside this browser. Three runtimes, chosen by the caller:
//   "prompt-api"  Chrome's built-in Gemini Nano through the Prompt API (the LanguageModel global). It runs on this page,
//                 because Chrome offers the Prompt API here and not, as far as the docs say, in a worker.
//   "webllm"      MLC's WebLLM and "transformers" Hugging Face's Transformers.js run in a dedicated worker
//                 (ai-model-worker.js), so their inference never blocks the page.
//
// The model is booted before it is asked: boot() loads it (and reports the download as progress), ask() answers with the
// booted model, and stop() interrupts an answer and unloads the model. The C# side (BrowserGeminiNanoClient) does the
// OpenAI-compatible work: it turns chat messages and tools into the messages this module answers, and reads tool calls
// back out of the reply.

const workerUrl = new URL("./ai-model-worker.js", import.meta.url);
const PROMPT_API = "prompt-api";

// English in and out. Chrome reports a model as unavailable for a language it was not told about.
const OPTIONS = {
    expectedInputs: [{ type: "text", languages: ["en"] }],
    expectedOutputs: [{ type: "text", languages: ["en"] }],
};

const NO_PROMPT_API = "This browser has no Prompt API. Chrome's built-in AI is desktop Chrome only.";

// The model the caller booted: { runtime, modelId, generate(messages), unload() }, or null.
let active = null;

/** True when this browser exposes the Prompt API at all. */
export function isSupported() {
    return typeof LanguageModel !== "undefined" && typeof LanguageModel.create === "function";
}

/** Chrome's word for Gemini Nano: "unavailable", "downloadable", "downloading" or "available". */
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
 * Loads the model for a runtime and keeps it as the one to ask. Replaces any model booted before. Progress goes to
 * sink.OnProgress as a fraction from 0 to 1 and a status text. Downloading Gemini Nano must start from a click: Chrome
 * refuses a multi-gigabyte download on a page's own initiative.
 */
export async function boot(runtime, modelId, sink) {
    await stop();
    active = runtime === PROMPT_API
        ? await bootPromptApi(modelId, sink)
        : await bootWorker(runtime, modelId, sink);
    return true;
}

/**
 * Answers the messages ({ role, content } objects, the system prompt first) with the booted model. Throws when no model is
 * booted, so the caller boots one first.
 */
export async function ask(messages) {
    if (!active) {
        throw new Error("No model is booted.");
    }

    return active.generate(messages);
}

/** Interrupts a running answer and unloads the booted model, which frees its memory. Safe to call when nothing is booted. */
export async function stop() {
    if (!active) {
        return false;
    }

    const stopped = active;
    active = null;
    await stopped.unload();
    return true;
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

// Chrome's built-in model. Creating a session loads the model, so boot creates one, reports the download, and destroys it;
// each answer then runs in a fresh session (see answerWithPromptApi), so the model keeps no state between calls.
async function bootPromptApi(modelId, sink) {
    if (!isSupported()) {
        throw new Error(NO_PROMPT_API);
    }

    const state = await availability();
    if (state === "unavailable") {
        throw new Error("Gemini Nano is unavailable on this device. Chrome needs about 22 GB of free disk space and either a GPU with more than 4 GB of video memory or 16 GB of RAM and 4 CPU cores. chrome://on-device-internals shows the reason.");
    }

    if (state === "downloadable" && !navigator.userActivation?.isActive) {
        throw new Error("Gemini Nano is not downloaded yet. Press its Boot button to start the download.");
    }

    let last = -1;
    const probe = await LanguageModel.create({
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
                report(sink, clamped, "Downloading Gemini Nano");
            });
        },
    });
    probe.destroy();

    return {
        runtime: PROMPT_API,
        modelId,
        async generate(messages) {
            const system = contentOf(messages.filter(message => message.role === "system"));
            const conversation = contentOf(messages.filter(message => message.role !== "system"));
            return answerWithPromptApi(system, conversation);
        },
        async unload() {},
    };
}

// Runs a WebLLM or Transformers.js model in its own worker. The worker is terminated when the model is unloaded, which
// releases the model's memory with it. A request that is still waiting when the worker ends is rejected.
async function bootWorker(runtime, modelId, sink) {
    const worker = new Worker(workerUrl, { type: "module" });
    const pending = new Map();
    let nextId = 1;
    let ended = false;

    const endWith = (reason) => {
        ended = true;
        for (const { reject } of pending.values()) {
            reject(new Error(reason));
        }

        pending.clear();
        worker.terminate();
    };

    worker.onmessage = (event) => {
        const message = event.data;
        if (message.type === "progress") {
            report(sink, message.progress, message.text);
            return;
        }

        const request = pending.get(message.id);
        if (!request) {
            return;
        }

        pending.delete(message.id);
        if (message.ok) {
            request.resolve(message.result);
        } else {
            request.reject(new Error(message.error));
        }
    };

    worker.onerror = (event) => endWith(event.message || "The model worker failed.");

    const send = (message) => {
        if (ended) {
            return Promise.reject(new Error("The model was stopped."));
        }

        return new Promise((resolve, reject) => {
            const id = nextId++;
            pending.set(id, { resolve, reject });
            worker.postMessage({ ...message, id });
        });
    };

    try {
        await send({ type: "boot", runtime, modelId });
    } catch (error) {
        endWith(error.message);
        throw error;
    }

    return {
        runtime,
        modelId,
        generate: (messages) => send({ type: "ask", messages }),
        async unload() {
            // The worker interrupts a running answer and unloads its model before it is terminated.
            try {
                if (!ended) {
                    await send({ type: "stop" });
                }
            } finally {
                endWith("The model was stopped.");
            }
        },
    };
}

/**
 * Answers one prompt with Gemini Nano. A fresh session per call, seeded with the system prompt: the caller sends the
 * whole conversation each time, so a session that remembered earlier turns would answer them twice.
 */
async function answerWithPromptApi(systemPrompt, conversation) {
    const session = await LanguageModel.create({
        ...OPTIONS,
        initialPrompts: systemPrompt ? [{ role: "system", content: systemPrompt }] : [],
    });

    try {
        const fitted = await fitConversation(session, conversation);
        return await session.prompt(fitted);
    } finally {
        session.destroy();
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

function contentOf(messages) {
    return messages.map(message => String(message.content)).join("\n\n");
}

function report(sink, fraction, text) {
    sink?.invokeMethodAsync("OnProgress", fraction, text);
}
