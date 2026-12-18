// Runs WebLLM (MLC) and Transformers.js models in a dedicated worker, so a model's inference never blocks the page: the
// clock and the rest of the UI keep redrawing while the model is thinking. browser-model.js starts one worker per booted
// model and talks to it with messages: { id, type: "boot" | "ask" | "stop", ... } in, and { id, ok, result | error } or
// { type: "progress", id, progress, text } out.
//
// Chrome's Prompt API (Gemini Nano) is not run here: it runs on the page, where browser-model.js calls it directly.
const webLlmUrl = "https://esm.run/@mlc-ai/web-llm@0.2.89";
const transformersUrl = "https://esm.run/@huggingface/transformers@4";
let webLlm = null;
let transformers = null;
let active = null;

const loaders = {
    webllm: async (modelId, progress) => {
        await requireWebGpu();
        progress(0, "Loading the WebLLM engine");
        webLlm ??= await import(webLlmUrl);
        const engine = await webLlm.CreateMLCEngine(modelId, {
            initProgressCallback: (update) => progress(update.progress, update.text),
        });
        return {
            async generate(messages) {
                const reply = await engine.chat.completions.create({ messages, max_tokens: 512, temperature: 0.2 });
                return reply.choices[0].message.content ?? "";
            },
            async unload() {
                engine.interruptGenerate();
                await engine.unload();
            },
        };
    },

    // Runs on WebGPU when the browser has an adapter. Otherwise it runs on the CPU through WebAssembly, which needs no GPU
    // but is slower and uses the 8-bit file instead of the 4-bit one.
    transformers: async (modelId, progress) => {
        progress(0, "Checking for WebGPU");
        const onGpu = (await webGpuAdapter()) !== null;
        progress(0, onGpu ? "Loading on WebGPU" : "No WebGPU adapter: loading on the CPU (WebAssembly), which is slower");
        transformers ??= await import(transformersUrl);
        const options = {
            progress_callback: (update) => {
                if (update.status === "progress") {
                    progress(update.progress / 100, update.file ?? "Loading");
                }
            },
        };
        const generator = await transformers.pipeline("text-generation", modelId, onGpu
            ? { ...options, device: "webgpu", dtype: "q4" }
            : { ...options, device: "wasm", dtype: "q8" });
        return {
            async generate(messages) {
                const output = await generator(messages, { max_new_tokens: 512, temperature: 0.2, do_sample: true });
                const turns = output[0].generated_text;
                return turns[turns.length - 1].content ?? "";
            },
            async unload() {
                await generator.dispose();
            },
        };
    },
};

// The GPU adapter WebGPU hands out, or null. Chrome can expose navigator.gpu and still have no adapter, for example when the
// GPU driver is blocklisted; the libraries then fail with a message that does not say why.
async function webGpuAdapter() {
    if (!navigator.gpu) {
        return null;
    }

    try {
        return await navigator.gpu.requestAdapter();
    } catch {
        return null;
    }
}

async function requireWebGpu() {
    if (!navigator.gpu) {
        throw new Error("This browser has no WebGPU. Use Chrome 113 or newer, and check chrome://gpu for the WebGPU status.");
    }

    if ((await webGpuAdapter()) === null) {
        throw new Error("WebGPU is present, but no GPU adapter is usable. Check chrome://gpu for the WebGPU and Vulkan status; on Linux, enabling chrome://flags/#enable-unsafe-webgpu and chrome://flags/#enable-vulkan may help. This model needs WebGPU.");
    }
}

async function stopActive() {
    if (!active) {
        return false;
    }

    const stopped = active;
    active = null;
    await stopped.unload();
    return true;
}

self.onmessage = async (event) => {
    const { id, type } = event.data;
    const progress = (value, text) => self.postMessage({ type: "progress", id, progress: value, text });
    try {
        let result;
        if (type === "boot") {
            const load = loaders[event.data.runtime];
            if (!load) {
                throw new Error(`Unknown browser runtime: ${event.data.runtime}`);
            }

            await stopActive();
            active = await load(event.data.modelId, progress);
            result = true;
        } else if (type === "ask") {
            if (!active) {
                throw new Error("No model is booted.");
            }

            result = await active.generate(event.data.messages);
        } else if (type === "stop") {
            result = await stopActive();
        } else {
            throw new Error(`Unknown worker message: ${type}`);
        }

        self.postMessage({ id, ok: true, result });
    } catch (error) {
        self.postMessage({ id, ok: false, error: String(error?.message ?? error) });
    }
};
