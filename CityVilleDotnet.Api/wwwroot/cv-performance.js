// Opt-in diagnostics only. No network requests, player data, or unbounded history.
(function () {
    "use strict";
    if (new URLSearchParams(location.search).get("diagnostics") !== "1") return;
    const samples = [];
    let frames = 0, start = performance.now(), raf = 0, timer = 0, stopped = false;
    let longTasks = 0, longTaskMs = 0, observer;
    try {
        if (PerformanceObserver.supportedEntryTypes.includes("longtask")) {
            observer = new PerformanceObserver(list => {
                for (const entry of list.getEntries()) {
                    longTasks++;
                    longTaskMs += entry.duration;
                }
            });
            observer.observe({ type: "longtask" });
        }
    } catch (_) {}
    function frame() {
        frames++;
        if (!stopped && !document.hidden) raf = requestAnimationFrame(frame);
    }
    function sample() {
        const now = performance.now();
        const elapsed = now - start;
        if (!document.hidden && elapsed > 0) {
            const mem = performance.memory;
            samples.push({
                seconds: Math.round(now / 1000),
                browserFps: Math.round(frames * 1000 / elapsed),
                longTasks,
                longTaskMs: Math.round(longTaskMs),
                jsHeapMiB: mem ? Math.round(mem.usedJSHeapSize / 1048576) : null
            });
            if (samples.length > 120) samples.shift();
        }
        start = now; frames = 0; longTasks = 0; longTaskMs = 0;
    }
    function visibility() {
        cancelAnimationFrame(raf);
        frames = 0; longTasks = 0; longTaskMs = 0; start = performance.now();
        if (!stopped && !document.hidden) raf = requestAnimationFrame(frame);
    }
    function stop() {
        stopped = true;
        clearInterval(timer);
        cancelAnimationFrame(raf);
        if (observer) observer.disconnect();
        document.removeEventListener("visibilitychange", visibility);
        window.removeEventListener("pagehide", stop);
    }
    window.cvPerf = Object.freeze({
        snapshot: () => samples.map(s => ({...s})),
        report: () => console.table(samples),
        stop
    });
    document.addEventListener("visibilitychange", visibility);
    window.addEventListener("pagehide", stop);
    visibility();
    timer = setInterval(sample, 10000);
})();
