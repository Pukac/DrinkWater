import http from "node:http";
import { readFile } from "node:fs/promises";
import { fileURLToPath, pathToFileURL } from "node:url";
import path from "node:path";

export const projectRoot = fileURLToPath(new URL("../../", import.meta.url));
const files = new Map([
  ["/", ["index.html", "text/html"]], ["/index.html", ["index.html", "text/html"]],
  ["/app.js", ["app.js", "text/javascript"]], ["/sw.js", ["sw.js", "text/javascript"]],
  ["/styles.css", ["styles.css", "text/css"]], ["/manifest.json", ["manifest.json", "application/manifest+json"]],
  ["/manifest-sk.json", ["manifest-sk.json", "application/manifest+json"]],
  ["/icon.svg", ["icon.svg", "image/svg+xml"]]
]);

// Serve only public PWA assets, never repository metadata or Android sources.
export function createPwaServer(root = projectRoot) {
  return http.createServer(async (request, response) => {
    const asset = files.get(new URL(request.url, "http://localhost").pathname);
    if (!asset || !["GET", "HEAD"].includes(request.method)) { response.writeHead(404).end(); return; }
    try {
      const data = await readFile(path.join(root, asset[0]));
      response.writeHead(200, { "Content-Type": `${asset[1]}; charset=utf-8`, "Cache-Control": "no-store" });
      response.end(request.method === "HEAD" ? undefined : data);
    } catch { response.writeHead(404).end(); }
  });
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  const port = Number(process.env.PORT || 4173);
  createPwaServer().listen(port, "127.0.0.1", () => console.log(`DrinkWater PWA: http://127.0.0.1:${port}`));
}
