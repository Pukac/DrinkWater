const CACHE_PREFIX = `drinkwater-ritual:${new URL(self.registration.scope).pathname}:`;
const CACHE_NAME = `${CACHE_PREFIX}v3`;
const ASSETS = ["./", "./index.html", "./styles.css", "./app.js", "./manifest.json", "./manifest-sk.json", "./icon.svg"];
const ASSET_URLS = new Set(ASSETS.map(path => new URL(path, self.registration.scope).href));

self.addEventListener("install", event => {
  event.waitUntil((async () => {
    const cache = await caches.open(CACHE_NAME);
    await cache.addAll([...ASSET_URLS].map(url => new Request(url, { cache: "reload" })));
    await self.skipWaiting();
  })());
});

self.addEventListener("activate", event => {
  event.waitUntil((async () => {
    const keys = await caches.keys();
    await Promise.all(keys.filter(key => (key.startsWith(CACHE_PREFIX) && key !== CACHE_NAME) ||
      key === "drinkwater-ritual-v1").map(key => caches.delete(key)));
    await self.clients.claim();
  })());
});

self.addEventListener("fetch", event => {
  const url = new URL(event.request.url);
  url.search = "";
  if (event.request.method !== "GET" || !ASSET_URLS.has(url.href)) return;
  event.respondWith((async () => {
    const cache = await caches.open(CACHE_NAME);
    try {
      // Refresh even when only app.js changed; never reuse a stale HTTP-cache entry.
      const response = await fetch(new Request(event.request, { cache: "no-store" }));
      if (!response.ok) throw new Error("Asset unavailable");
      try { await cache.put(url.href, response.clone()); } catch { /* Keep online usage available if cache is full. */ }
      return response;
    } catch {
      const cached = await cache.match(url.href);
      if (cached) return cached;
      return Response.error();
    }
  })());
});
