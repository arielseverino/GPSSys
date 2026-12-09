const CACHE_NAME = "SN-12092026-01";   // change this on every update
const PAGE_URL = "/gpssys/mobile-gps.html";

const FILES_TO_CACHE = [
    PAGE_URL,
    "/gpssys/manifest.json",
    "/gpssys/icons/GPS8Wheel.png"
    // add any local .js / .css files your page uses
];

self.addEventListener("install", event => {
    self.skipWaiting();
    event.waitUntil(
        caches.open(CACHE_NAME).then(async cache => {
            // The page MUST be cached, otherwise the install fails
            const res = await fetch(new Request(PAGE_URL, { cache: "reload" }));
            if (!res.ok) throw new Error("Page not cacheable: " + res.status);
            await cache.put(PAGE_URL, res);

            // The other files are optional
            await Promise.all(
                FILES_TO_CACHE.filter(u => u !== PAGE_URL).map(u =>
                    fetch(new Request(u, { cache: "reload" }))
                        .then(r => r.ok && cache.put(u, r))
                        .catch(() => { })
                )
            );
        })
    );
});

self.addEventListener("activate", event => {
    event.waitUntil(
        caches.keys()
            .then(keys => Promise.all(
                keys.filter(k => k !== CACHE_NAME).map(k => caches.delete(k))
            ))
            .then(() => self.clients.claim())
    );
});

function fetchWithTimeout(request, options) {
    return new Promise((resolve, reject) => {
        const timer = setTimeout(() => reject(new Error("timeout")), 4000);
        fetch(request, options).then(
            r => { clearTimeout(timer); resolve(r); },
            e => { clearTimeout(timer); reject(e); }
        );
    });
}

async function networkFirst(request, cacheKey) {
    const cache = await caches.open(CACHE_NAME);

    try {
        const response = await fetchWithTimeout(
            request,
            { cache: "no-store" }
        );

        // Use the cached copy for any unsuccessful server response.
        if (!response.ok) {
            const cached = await cache.match(
                cacheKey || request,
                { ignoreSearch: true }
            );

            if (cached) return cached;

            return response;
        }

        // Cache successful responses.
        await cache.put(
            cacheKey || request,
            response.clone()
        );

        return response;

    } catch (err) {
        // Network unavailable or timed out.
        const cached = await cache.match(
            cacheKey || request,
            { ignoreSearch: true }
        );

        if (cached) return cached;

        return new Response(
            "Offline and page not cached yet.",
            {
                status: 503,
                headers: {
                    "Content-Type": "text/plain"
                }
            }
        );
    }
}

self.addEventListener("fetch", event => {
    const request = event.request;
    if (request.method !== "GET") return;

    const url = new URL(request.url);
    if (url.origin !== self.location.origin) return;
    if (!url.pathname.startsWith("/gpssys/")) return;

    if (url.pathname === PAGE_URL) {
        event.respondWith(networkFirst(request, PAGE_URL));
    } else {
        event.respondWith(networkFirst(request));
    }
});