import assert from "node:assert/strict";
import { mkdtemp, copyFile, readFile, writeFile, rm } from "node:fs/promises";
import { tmpdir } from "node:os";
import path from "node:path";
import { pathToFileURL } from "node:url";
import { createPwaServer, projectRoot } from "./serve.mjs";
import AxeBuilder from "@axe-core/playwright";

// Use an already installed Playwright and browser; no downloads or dependency changes.
const { chromium } = await import(process.env.PLAYWRIGHT_MODULE
  ? pathToFileURL(process.env.PLAYWRIGHT_MODULE).href : "playwright");
const fixture = await mkdtemp(path.join(tmpdir(), "DrinkWater-pwa-"));
const assets = ["index.html", "app.js", "styles.css", "manifest.json", "manifest-sk.json", "sw.js", "icon.svg"];
for (const asset of assets) await copyFile(path.join(projectRoot, asset), path.join(fixture, asset));
const originalApp = await readFile(path.join(fixture, "app.js"), "utf8");
const originalSw = await readFile(path.join(fixture, "sw.js"), "utf8");
const server = createPwaServer(fixture);
await new Promise(resolve => server.listen(0, "127.0.0.1", resolve));
const origin = `http://127.0.0.1:${server.address().port}`;
let browser;
try {
  browser = await chromium.launch({ headless: true,
    ...(process.env.PWA_BROWSER_PATH ? { executablePath: process.env.PWA_BROWSER_PATH }
      : process.env.PWA_BROWSER_CHANNEL === "chromium" ? {} : { channel: process.env.PWA_BROWSER_CHANNEL || "msedge" }) });
  console.log(`Browser: ${browser.version()}`);
  const context = await browser.newContext({ timezoneId: "Europe/Bratislava", locale: "sk-SK", viewport: { width: 390, height: 844 } });
  const page = await context.newPage();
  const errors = [];
  page.on("pageerror", error => errors.push(error.message));
  await page.clock.install({ time: new Date("2026-11-07T23:55:00+01:00") });
  await page.addInitScript(() => { window.alert = () => {}; });
  await page.goto(origin);
  assert.equal(await page.locator("html").getAttribute("lang"), "en");
  assert.equal(await page.getByRole("button", { name: "EN – English" }).getAttribute("aria-pressed"), "true");
  await page.keyboard.press("Tab");
  assert.equal(await page.locator(":focus").getAttribute("href"), "#mainContent");
  await page.keyboard.press("Enter");
  assert.equal(await page.locator(":focus").getAttribute("id"), "mainContent");
  await page.getByRole("button", { name: "+250 ml", exact: true }).click();
  await page.clock.setSystemTime(new Date("2026-11-08T00:01:00+01:00"));
  await page.getByRole("button", { name: "+250 ml", exact: true }).click();
  assert.equal(await page.locator("#consumedToday").textContent(), "250 ml");
  assert.ok((await page.locator("#dailyProgress").getAttribute("aria-valuetext")).includes("250 ml"));
  assert.ok((await page.locator("#actionStatus").textContent()).includes("250 ml"));
  console.log("PASS: real DOM midnight logging and mobile layout");
  await page.clock.setSystemTime(new Date("2026-11-08T07:00:00+01:00"));
  await page.locator("#startReminders").click();
  assert.equal(await page.evaluate(() => reminderTimers.size), 8);
  await page.locator("#name").fill("Žofia");
  await page.locator("#manualGoal").fill("2450");
  const pending = await page.evaluate(() => ({ timers: [...reminderTimers.keys()], saved: localStorage.getItem("drinkwater-ritual-state") }));
  await page.getByRole("button", { name: "SK – slovenčina" }).click();
  assert.equal(await page.locator("html").getAttribute("lang"), "sk");
  assert.equal(await page.locator("#languageSk").getAttribute("aria-pressed"), "true");
  assert.equal(await page.getByRole("heading", { name: "Rýchly zápis vody" }).count(), 1);
  assert.equal(await page.getByLabel("Denný cieľ (ml)", { exact: true }).inputValue(), "2450");
  assert.equal(await page.locator("#name").inputValue(), "Žofia");
  assert.equal(await page.locator("#consumedToday").textContent(), "250 ml");
  assert.deepEqual(await page.evaluate(() => ({ timers: [...reminderTimers.keys()], saved: localStorage.getItem("drinkwater-ritual-state") })), pending);
  await page.locator("#weight").fill("71.55");
  await page.locator("#quizForm button").click();
  assert.match(await page.locator("#weight").evaluate(el => el.validationMessage), /0,1/);
  await page.locator("#languageEn").click();
  assert.match(await page.locator("#weight").evaluate(el => el.validationMessage), /0\.1/);
  await page.locator("#weight").fill("71.5");
  assert.equal(await page.locator("#weight").evaluate(el => el.validity.valid), true);
  await page.locator("#languageSk").click();
  const skAccessibility = await new AxeBuilder({ page }).withTags(["wcag2a", "wcag2aa", "wcag21aa"]).analyze();
  assert.deepEqual(skAccessibility.violations.map(v => v.id), []);
  await page.locator("#manualReminders").fill("3");
  await page.locator("#manualStart").fill("09:00");
  await page.locator("#manualEnd").fill("21:00");
  await page.locator("#manualForm button").click();
  assert.equal(await page.evaluate(() => reminderTimers.size), 3);
  await page.locator("#stopReminders").click();
  assert.equal(await page.evaluate(() => reminderTimers.size), 0);
  assert.equal(await page.locator("#nextReminder").textContent(), "Vypnuté");
  await page.locator("#manualEnd").fill("08:00");
  await page.locator("#manualForm button").click();
  assert.equal(await page.locator(":focus").getAttribute("id"), "manualEnd");
  assert.equal(await page.locator("#manualEnd").getAttribute("aria-invalid"), "true");
  assert.ok((await page.locator("#manualError").textContent()).length > 0);
  const slovakError = await page.locator("#manualError").textContent();
  await page.locator("#languageEn").click();
  assert.notEqual(await page.locator("#manualError").textContent(), slovakError);
  assert.equal(await page.locator("#manualEnd").inputValue(), "08:00");
  await page.locator("#manualEnd").fill("21:00");
  await page.locator("#manualForm button").click();
  await page.reload();
  assert.equal(await page.locator("#nextReminder").textContent(), "Off");
  console.log("PASS: real form edits replace timers; Stop and reload show off");
  const attack = '<img src=x onerror="window.pwned=true">';
  await page.locator("#name").fill(attack);
  await page.locator("#quizForm button").click();
  assert.ok((await page.locator("#recommendationNotes").textContent()).includes(attack));
  assert.equal(await page.locator("#recommendationNotes img").count(), 0);
  await page.evaluate(value => {
    const stored = JSON.parse(localStorage.getItem("drinkwater-ritual-state"));
    stored.recommendation.notes = [value]; stored.schedule = [value];
    localStorage.setItem("drinkwater-ritual-state", JSON.stringify(stored));
  }, attack);
  await page.reload();
  assert.equal(await page.locator("#recommendationNotes").textContent(), attack);
  assert.equal(await page.locator("#scheduleList img, #recommendationNotes img").count(), 0);
  assert.equal(await page.evaluate(() => window.pwned), undefined);
  assert.equal(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth), true);
  await page.setViewportSize({ width: 320, height: 844 });
  await page.addStyleTag({ content: "html { font-size: 200%; }" });
  assert.equal(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth), true);
  // Longer words and different system fonts must also fit on an especially narrow viewport.
  await page.setViewportSize({ width: 280, height: 844 });
  assert.equal(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth), true);
  await page.setViewportSize({ width: 320, height: 844 });
  await page.emulateMedia({ reducedMotion: "reduce" });
  assert.equal(await page.locator(".water-btn").first().evaluate(el => getComputedStyle(el).transitionDuration), "0s");
  const accessibility = await new AxeBuilder({ page }).withTags(["wcag2a", "wcag2aa", "wcag21aa"]).analyze();
  assert.deepEqual(accessibility.violations.map(v => ({ id: v.id, nodes: v.nodes.map(n => n.target) })), []);
  console.log("PASS: keyboard skip link, field errors, progress/status semantics, 280/320px enlarged text, reduced motion and automated axe scan");
  assert.deepEqual(errors, []);
  console.log("PASS: questionnaire/stored markup stays text; no script execution or page errors");
  await context.close();

  // A real worker registration with injected mobile/API failures. No OS notification is displayed.
  const notificationContext = await browser.newContext({ timezoneId: "Europe/Bratislava" });
  const notificationPage = await notificationContext.newPage();
  const notificationErrors = [];
  notificationPage.on("pageerror", error => notificationErrors.push(error.message));
  await notificationPage.clock.install({ time: new Date("2026-11-08T07:00:00+01:00") });
  await notificationPage.addInitScript(() => {
    window.workerNotices = [];
    window.constructorCalls = 0;
    window.workerDisplayFails = false;
    window.notificationRejections = [];
    window.addEventListener("unhandledrejection", event => window.notificationRejections.push(String(event.reason)));
    window.Notification = class {
      static permission = "granted";
      static async requestPermission() { throw new Error("Synthetic permission failure"); }
      constructor() { window.constructorCalls++; throw new TypeError("Unsupported mobile constructor"); }
    };
    ServiceWorkerRegistration.prototype.showNotification = async function (title, options) {
      if (!this.active) throw new Error("Registration is not active");
      window.workerNotices.push({ title, body: options.body });
      if (window.workerDisplayFails) throw new Error("Synthetic worker display failure");
    };
  });
  await notificationPage.goto(origin);
  await notificationPage.evaluate(() => navigator.serviceWorker.ready);
  await notificationPage.locator("#startReminders").click();
  await notificationPage.locator("#languageSk").click();
  await notificationPage.clock.fastForward(60 * 60000);
  await notificationPage.waitForFunction(() => window.workerNotices.length === 1);
  assert.equal(await notificationPage.evaluate(() => window.constructorCalls), 0);
  assert.equal(await notificationPage.evaluate(() => window.workerNotices[0].title), "Čas napiť sa");
  await notificationPage.locator("#languageEn").click();
  assert.ok((await notificationPage.evaluate(() => window.workerNotices[0].body)).includes("08:00"));
  assert.equal(await notificationPage.locator("#nextReminder").textContent(), "09:43");
  await notificationPage.evaluate(() => { window.workerDisplayFails = true; });
  await notificationPage.clock.fastForward(103 * 60000);
  await notificationPage.waitForFunction(() => document.getElementById("actionStatus").textContent.includes("only on this page"));
  assert.equal(await notificationPage.evaluate(() => window.constructorCalls), 1);
  assert.equal(await notificationPage.locator("#nextReminder").textContent(), "11:26");
  await notificationPage.evaluate(() => {
    window.realGetRegistration = navigator.serviceWorker.getRegistration.bind(navigator.serviceWorker);
    navigator.serviceWorker.getRegistration = () => new Promise(resolve => { window.resolveRegistration = resolve; });
  });
  await notificationPage.clock.fastForward(103 * 60000);
  await notificationPage.waitForFunction(() => typeof window.resolveRegistration === "function");
  await notificationPage.locator("#stopReminders").click();
  await notificationPage.evaluate(async () => {
    window.resolveRegistration(await window.realGetRegistration());
  });
  await notificationPage.clock.runFor(1);
  assert.equal(await notificationPage.evaluate(() => window.workerNotices.length), 2);
  assert.equal(await notificationPage.evaluate(() => window.constructorCalls), 1);
  assert.equal(await notificationPage.locator("#nextReminder").textContent(), "Off");
  assert.equal(await notificationPage.locator("#actionStatus").textContent(), "Reminders stopped.");
  await notificationPage.locator("#enableNotifications").click();
  await notificationPage.waitForFunction(() => document.getElementById("actionStatus").textContent.includes("Could not get notification permission"));
  assert.deepEqual(notificationErrors, []);
  assert.deepEqual(await notificationPage.evaluate(() => window.notificationRejections), []);
  console.log("PASS: active worker delivery with unsupported mobile constructor; rejected APIs, inline fallback, pending Stop and permission failure");
  await notificationContext.close();

  // Start a fresh origin context with the old v1 worker, then upgrade in place.
  await writeFile(path.join(fixture, "app.js"), `window.pwaBuild='A';\n${originalApp}`);
  await writeFile(path.join(fixture, "sw.js"), `
    const CACHE_NAME='drinkwater-ritual-v1';
    self.addEventListener('install',e=>e.waitUntil(caches.open(CACHE_NAME).then(c=>c.addAll(['./','./index.html','./styles.css','./app.js','./manifest.json']))));
    self.addEventListener('fetch',e=>e.respondWith(caches.match(e.request).then(c=>c||fetch(e.request))));`);
  const cacheContext = await browser.newContext();
  const cachedPage = await cacheContext.newPage();
  await cachedPage.goto(origin);
  await cachedPage.evaluate(() => navigator.serviceWorker.ready);
  await cachedPage.reload();
  assert.equal(await cachedPage.evaluate(() => window.pwaBuild), "A");
  await cachedPage.evaluate(async () => { await caches.open("unrelated-app-cache"); });
  await writeFile(path.join(fixture, "app.js"), `window.pwaBuild='B';\n${originalApp}`);
  await writeFile(path.join(fixture, "sw.js"), originalSw);
  await cachedPage.evaluate(async () => {
    navigator.serviceWorker.addEventListener("controllerchange", () => { window.updatedWorkerClaimedPage = true; }, { once: true });
    await (await navigator.serviceWorker.getRegistration()).update();
  });
  await cachedPage.waitForFunction(() => window.updatedWorkerClaimedPage === true, null, { timeout: 30000 });
  await cachedPage.waitForFunction(async () => {
    const keys = await caches.keys();
    return keys.some(k => k.startsWith("drinkwater-ritual:") && k.endsWith(":v3")) && !keys.includes("drinkwater-ritual-v1");
  });
  await cachedPage.reload();
  assert.equal(await cachedPage.evaluate(() => window.pwaBuild), "B");
  assert.ok((await cachedPage.evaluate(() => caches.keys())).includes("unrelated-app-cache"));
  // Change only app.js: unchanged SW must still refresh its cached copy online.
  await writeFile(path.join(fixture, "app.js"), `window.pwaBuild='C';\n${originalApp}`);
  await cachedPage.reload();
  assert.equal(await cachedPage.evaluate(() => window.pwaBuild), "C");
  await cacheContext.setOffline(true);
  await cachedPage.locator("#languageSk").click();
  await cachedPage.reload();
  assert.equal(await cachedPage.evaluate(() => window.pwaBuild), "C");
  assert.ok(await cachedPage.evaluate(async () => (await (await fetch("icon.svg")).text()).includes("<svg")));
  assert.equal(await cachedPage.locator("#goalToday").textContent(), "2200 ml");
  assert.equal(await cachedPage.locator("html").getAttribute("lang"), "sk");
  assert.equal(await cachedPage.getByRole("heading", { name: "Rýchly zápis vody" }).count(), 1);
  assert.equal(await cachedPage.evaluate(async () => (await (await fetch(document.querySelector('[rel="manifest"]').href)).json()).lang), "sk");
  await cachedPage.locator("#languageEn").click();
  assert.equal(await cachedPage.getByRole("heading", { name: "Quick water log" }).count(), 1);
  console.log("PASS: v1 → v3 migration, unrelated cache retained, app-only update and offline shell/icon");
  await cacheContext.setOffline(false);
  assert.equal((await fetch(`${origin}/.git/config`)).status, 404);
  assert.equal((await fetch(`${origin}/DrinkWater.Android/AppState.cs`)).status, 404);
  console.log("PASS: local server exposes only public PWA assets");
  await cacheContext.close();
} finally {
  await browser?.close();
  server.closeAllConnections();
  await new Promise(resolve => server.close(resolve));
  // Only delete the exact disposable directory created above, within the OS temp root.
  const relative = path.relative(tmpdir(), fixture);
  if (!relative.startsWith("..") && !path.isAbsolute(relative) && path.basename(fixture).startsWith("DrinkWater-pwa-"))
    await rm(fixture, { recursive: true, force: true });
}
