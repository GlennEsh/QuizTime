// Thin wrapper over the browser's Web Speech API (Chrome / Edge / Safari).
// It keeps listening across the recognizer's automatic stops and reports the full transcript of the
// current recognition session to .NET, tagged with a session number that increases on every restart.

const Recognition = window.SpeechRecognition || window.webkitSpeechRecognition;

let active = false;
let session = 0;
let current = null;
let dotnet = null;

export function isSupported() {
    return !!Recognition;
}

export function start(ref) {
    dotnet = ref;
    active = true;
    begin();
}

export function stop() {
    active = false;
    if (current) {
        const rec = current;
        current = null;
        rec.onresult = rec.onerror = rec.onend = null;
        try { rec.abort(); } catch { /* already stopped */ }
    }
}

function begin() {
    if (!active) return;
    const id = ++session;
    const rec = new Recognition();
    current = rec;
    rec.continuous = true;
    rec.interimResults = true;
    rec.lang = "en-US";
    rec.maxAlternatives = 1;

    rec.onresult = (e) => {
        if (!active || current !== rec) return;
        let transcript = "";
        for (let i = 0; i < e.results.length; i++) {
            transcript += e.results[i][0].transcript + " ";
        }
        const isFinal = e.results[e.results.length - 1].isFinal;
        dotnet.invokeMethodAsync("OnSpeech", id, transcript.trim(), isFinal);
    };

    rec.onerror = (e) => {
        // "no-speech" and "aborted" are routine; the end handler restarts listening.
        if (e.error === "not-allowed" || e.error === "service-not-allowed" || e.error === "audio-capture") {
            active = false;
            dotnet.invokeMethodAsync("OnSpeechError", e.error);
        }
    };

    rec.onend = () => {
        if (active && current === rec) setTimeout(begin, 100);
    };

    try {
        rec.start();
    } catch {
        // start() throws if already started; ignore.
    }
}
