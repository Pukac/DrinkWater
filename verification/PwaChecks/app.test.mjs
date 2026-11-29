import { test } from "node:test";
import assert from "node:assert/strict";
import vm from "node:vm";
import { readFile } from "node:fs/promises";
process.env.TZ = "Europe/Bratislava";
const source = await readFile(new URL("../../app.js", import.meta.url), "utf8");
const key = "drinkwater-ritual-state";

function boot(iso, saved, brokenStorage = false, apis = {}) {
  let clock = Date.parse(iso), id = 0;
  const elements = new Map(), timers = new Map(), intervals = [], windowEvents = {}, documentEvents = {}, notices = [];
  class Element {
    value = ""; style = {}; dataset = {}; children = []; handlers = {}; text = "";
    addEventListener(event, fn) { this.handlers[event] = fn; }
    setAttribute(name, value) { this[name] = value; }
    removeAttribute(name) { delete this[name]; }
    focus() { this.focused = true; }
    set textContent(value) { this.text = String(value); this.children = []; }
    get textContent() { return this.text + this.children.map(c => c.textContent).join(""); }
    set innerHTML(_) { throw new Error("HTML sink used"); }
    replaceChildren(...children) { this.text = ""; this.children = children; }
    append(child) { this.children.push(child); }
  }
  const el = name => { if (!elements.has(name)) elements.set(name, new Element()); return elements.get(name); };
  el("water").dataset.amount = "250";
  class ClockDate extends Date {
    constructor(...args) { super(...(args.length ? args : [clock])); }
    static now() { return clock; }
  }
  const storage = { value: typeof saved === "string" ? saved : saved ? JSON.stringify(saved) : null,
    language: apis.language ?? null,
    getItem(item) { return item === key ? this.value : this.language; },
    setItem(item, value) {
      if (brokenStorage) throw new Error("quota");
      if (item === key) this.value = value;
      else if (item === "drinkwater-ritual-language") this.language = value;
    } };
  const context = vm.createContext({ Date: ClockDate, console, localStorage: storage,
    navigator: apis.serviceWorker ? { serviceWorker: apis.serviceWorker } : {},
    alert: text => notices.push(text), document: {
      documentElement: el("html"), getElementById: el, createElement: () => new Element(),
      querySelectorAll: selector => selector === ".water-btn" ? [el("water")] : [],
      addEventListener: (event, fn) => { documentEvents[event] = fn; }
    }, window: { Notification: apis.notification, addEventListener: (event, fn) => { windowEvents[event] = fn; },
      setTimeout: (fn, delay) => { timers.set(++id, { fn, at: clock + delay }); return id; },
      clearTimeout: id => timers.delete(id), setInterval: fn => { intervals.push(fn); } }
  });
  vm.runInContext(source, context);
  return { el, timers, notices, storage, read: code => vm.runInContext(code, context),
    now: iso => { clock = Date.parse(iso); }, click: id => el(id).handlers.click(),
    submit: id => el(id).handlers.submit({ preventDefault() {} }), tick: () => intervals.forEach(fn => fn()),
    focus: () => windowEvents.focus(), show: () => windowEvents.pageshow() };
}

test("local midnight on startup, including summer offset", () => {
  for (const iso of ["2026-11-08T00:30:00+01:00", "2026-07-08T00:30:00+02:00"]) {
    const app = boot(iso, { lastTrackedDate: iso.slice(0, 8) + "07", consumed: 500 });
    assert.equal(app.el("consumedToday").textContent, "0 ml");
    assert.equal(JSON.parse(app.storage.value).lastTrackedDate, iso.slice(0, 10));
  }
});

test("existing Slovak estimates follow the selected language and retain the original name, goal and custom notes", () => {
  const iso = "2026-11-08T07:00:00+01:00";
  const saved = {
    lastTrackedDate: "2026-11-08", goal: 2400, consumed: 330, remindersPerDay: 6, startTime: "09:00", endTime: "21:00",
    recommendation: { goal: 2100, reminders: 8, elementsLabel: "Vzduch 20% · Ohen 21% · Voda 19% · Zem 20% · Priestor 20%",
      notes: ["Ľubo ma orientacny ciel 2100 ml denne rozdeleny do 8 davok.",
        "Ak mas problemy s oblickami, srdcom alebo ti lekar obmedzil tekutiny, tento wellness odhad si treba individualne upravit.",
        "Vlastná poznámka"] }
  };
  const app = boot(iso, saved, false, { language: "unrecognised" });
  assert.equal(app.el("html").lang, "en");
  assert.match(app.el("recommendationNotes").textContent, /Ľubo.*2100 ml/);
  assert.match(app.el("recommendationNotes").textContent, /kidney/);
  const englishNotes = app.el("recommendationNotes").textContent;
  assert.match(app.el("elementProfile").textContent, /Fire/);
  const oldState = app.storage.value;
  app.click("languageSk");
  assert.equal(app.storage.language, "sk");
  assert.equal(app.storage.value, oldState);
  assert.match(app.el("elementProfile").textContent, /Oheň/);
  assert.ok(app.el("recommendationNotes").textContent.includes("Vlastná poznámka"));
  const reopened = boot(iso, oldState, false, { language: app.storage.language });
  assert.equal(reopened.el("html").lang, "sk");
  assert.equal(reopened.el("goalToday").textContent, "2400 ml");
  assert.equal(reopened.el("consumedToday").textContent, "330 ml");
  reopened.click("languageEn");
  assert.equal(reopened.el("recommendationNotes").textContent, englishNotes);
});

test("a failed language preference write still switches the interface for this visit", () => {
  const app = boot("2026-11-08T07:00:00+01:00", null, true);
  app.click("languageSk");
  assert.equal(app.el("html").lang, "sk");
  assert.equal(app.el("languageSk")["aria-pressed"], "true");
  assert.ok(app.el("storageStatus").textContent.length > 0);
  app.click("water");
  assert.equal(app.el("consumedToday").textContent, "250 ml");
  app.click("languageEn");
  assert.equal(app.el("html").lang, "en");
  assert.match(app.el("storageStatus").textContent, /language preference/);
});
test("first drink in open page after midnight belongs to new local day", () => {
  const app = boot("2026-11-07T23:55:00+01:00", { lastTrackedDate: "2026-11-07", consumed: 500 });
  app.now("2026-11-08T00:01:00+01:00"); app.click("water");
  assert.equal(app.el("consumedToday").textContent, "250 ml");
  app.focus(); app.show(); assert.equal(app.el("consumedToday").textContent, "250 ml");
});
test("day rollover reconciles active reminders and drops a suspended old callback", () => {
  const app = boot("2026-11-07T19:50:00+01:00"); app.click("startReminders");
  const stale = [...app.timers.values()][0].fn;
  app.now("2026-11-08T00:01:00+01:00"); app.tick(); stale();
  assert.equal(app.el("nextReminder").textContent, "08:00");
  assert.equal(app.timers.size, 8); assert.deepEqual(app.notices, []);
});
test("plan edit and repeated start replace timers; Stop and reload are explicitly off", () => {
  const app = boot("2026-11-08T07:00:00+01:00"); app.click("startReminders");
  const stale = [...app.timers.values()][0].fn;
  for (const [id, value] of Object.entries({ manualGoal: "2200", manualReminders: "3", manualStart: "09:00", manualEnd: "21:00" })) app.el(id).value = value;
  app.submit("manualForm"); assert.equal(app.timers.size, 3);
  app.click("startReminders"); assert.equal(app.timers.size, 3);
  stale(); assert.deepEqual(app.notices, []);
  app.click("stopReminders"); assert.equal(app.timers.size, 0); assert.equal(app.el("nextReminder").textContent, "Off");
  app.submit("manualForm"); assert.equal(app.timers.size, 0);
  const reloaded = boot("2026-11-08T07:00:00+01:00", app.storage.value);
  assert.equal(reloaded.timers.size, 0); assert.equal(reloaded.el("nextReminder").textContent, "Off");
});
test("timer delivery refreshes next label; suspended reminders do not burst", async () => {
  const app = boot("2026-11-08T07:00:00+01:00"); app.click("startReminders");
  app.now("2026-11-08T08:00:00+01:00"); await [...app.timers.values()][0].fn();
  assert.ok(app.el("actionStatus").textContent.includes("08:00"));
  assert.equal(app.el("nextReminder").textContent, "09:43");
  const notice = app.el("actionStatus").textContent;
  app.now("2026-11-08T12:00:00+01:00"); await [...app.timers.values()][1].fn();
  assert.equal(app.el("actionStatus").textContent, notice);
  assert.deepEqual(app.notices, []); // Delivery no longer opens a blocking alert.
});
test("DST offset change reschedules once without resetting today's total", () => {
  const app = boot("2026-10-25T02:10:00+02:00", { lastTrackedDate: "2026-10-25", consumed: 500 });
  app.click("startReminders"); const before = [...app.timers.keys()];
  app.now("2026-10-25T02:10:00+01:00"); app.focus();
  assert.equal(app.el("consumedToday").textContent, "500 ml");
  assert.ok([...app.timers.keys()].every(id => !before.includes(id)));
});
test("raw questionnaire name and stored notes remain literal text", () => {
  const attack = '<img src=x onerror="window.pwned=true">';
  const app = boot("2026-11-08T07:00:00+01:00");
  for (const [id, value] of Object.entries({ name: attack, weight: "70", height: "170", activity: "medium", climate: "temperate", bodySignal: "balanced", dosha: "mixed" })) app.el(id).value = value;
  app.submit("quizForm"); assert.ok(app.el("recommendationNotes").textContent.includes(attack));
  const stored = JSON.parse(app.storage.value);
  stored.recommendation.notes = [attack]; stored.schedule = [attack];
  const reloaded = boot("2026-11-08T07:00:00+01:00", stored);
  assert.equal(reloaded.el("recommendationNotes").textContent, attack);
  assert.equal(reloaded.el("scheduleList").children.length, stored.remindersPerDay);
  assert.ok(!reloaded.el("scheduleList").textContent.includes(attack));
});
test("invalid range keeps old plan and timers; malformed storage and failed writes are handled", () => {
  const app = boot("2026-11-08T07:00:00+01:00"); app.click("startReminders");
  const saved = app.storage.value, ids = [...app.timers.keys()];
  app.el("manualStart").value = "20:00"; app.el("manualEnd").value = "08:00";
  app.submit("manualForm"); assert.equal(app.storage.value, saved); assert.deepEqual([...app.timers.keys()], ids);
  assert.equal(boot("2026-11-08T07:00:00+01:00", "{bad").el("goalToday").textContent, "2200 ml");
  const quota = boot("2026-11-08T07:00:00+01:00", null, true); quota.click("water");
  assert.equal(quota.el("consumedToday").textContent, "250 ml"); assert.ok(quota.el("storageStatus").textContent.length > 0);
});

test("mobile delivery uses the active service worker without constructing Notification", async () => {
  const shown = [];
  let constructorCalls = 0;
  class MobileNotification {
    static permission = "granted";
    constructor() { constructorCalls++; throw new TypeError("Unsupported mobile constructor"); }
  }
  const app = boot("2026-11-08T07:00:00+01:00", null, false, { notification: MobileNotification,
    serviceWorker: { getRegistration: async () => ({ active: {}, showNotification: async (...args) => shown.push(args) }) } });
  app.click("startReminders"); app.now("2026-11-08T08:00:00+01:00");
  await [...app.timers.values()][0].fn();
  assert.equal(shown.length, 1); assert.equal(shown[0][0], "Time for water");
  assert.ok(shown[0][1].body.includes("08:00")); assert.equal(constructorCalls, 0);
  assert.equal(app.el("nextReminder").textContent, "09:43");
});

test("absent/rejected worker and unsupported mobile constructor keep an in-page reminder", async () => {
  class MobileNotification { static permission = "granted"; constructor() { throw new TypeError("Mobile"); } }
  for (const serviceWorker of [undefined,
    { getRegistration: async () => { throw new Error("Lookup denied"); } },
    { getRegistration: async () => ({ active: null, showNotification: () => { throw new Error("Inactive"); } }) },
    { getRegistration: async () => ({ active: {}, showNotification: async () => { throw new Error("Display denied"); } }) }]) {
    const app = boot("2026-11-08T07:00:00+01:00", null, false, { notification: MobileNotification, serviceWorker });
    app.click("startReminders"); app.now("2026-11-08T08:00:00+01:00");
    await [...app.timers.values()][0].fn();
    assert.ok(app.el("actionStatus").textContent.includes("only on this page"));
    assert.equal(app.el("nextReminder").textContent, "09:43"); assert.deepEqual(app.notices, []);
    app.now("2026-11-08T09:43:00+01:00");
    await [...app.timers.values()].find(timer => timer.at === Date.parse("2026-11-08T09:43:00+01:00")).fn();
    assert.ok(app.el("actionStatus").textContent.includes("09:43"));
    assert.equal(app.el("nextReminder").textContent, "11:26");
  }
});

test("desktop constructor remains a fallback when no active worker is available", async () => {
  const shown = [];
  class DesktopNotification { static permission = "granted"; constructor(...args) { shown.push(args); } }
  const app = boot("2026-11-08T07:00:00+01:00", null, false, { notification: DesktopNotification });
  app.click("startReminders"); app.now("2026-11-08T08:00:00+01:00"); await [...app.timers.values()][0].fn();
  assert.equal(shown.length, 1); assert.ok(shown[0][1].body.includes("08:00"));
  assert.equal(app.el("nextReminder").textContent, "09:43");
});

test("missing or ungranted notification permission never attempts an OS notification", async () => {
  for (const permission of ["denied", "default", undefined]) {
    let apiCalls = 0;
    class NotificationApi { static permission = permission; constructor() { apiCalls++; } }
    const app = boot("2026-11-08T07:00:00+01:00", null, false, { notification: permission ? NotificationApi : undefined,
      serviceWorker: { getRegistration: async () => { apiCalls++; } } });
    app.click("startReminders"); app.now("2026-11-08T08:00:00+01:00"); await [...app.timers.values()][0].fn();
    assert.equal(apiCalls, 0); assert.ok(app.el("actionStatus").textContent.includes("only on this page"));
  }
});

test("permission request failure/denial is visible without rejecting the click handler", async () => {
  for (const result of ["denied", "default", "granted", "throw", "unsupported"]) {
    class NotificationApi {
      static async requestPermission() { if (result === "throw") throw new Error("Request rejected"); return result; }
    }
    const app = boot("2026-11-08T07:00:00+01:00", null, false,
      { notification: result === "unsupported" ? undefined : NotificationApi });
    await app.click("enableNotifications");
    assert.ok(app.el("actionStatus").textContent.length > 0);
    assert.equal(app.el("goalToday").textContent, "2200 ml"); assert.equal(app.timers.size, 0);
  }
});

test("pending registration cannot deliver after Stop, plan replacement, day change or expiry", async () => {
  for (const change of ["stop", "edit", "day", "late"]) {
    let resolveRegistration, displays = 0;
    const registration = new Promise(resolve => { resolveRegistration = resolve; });
    class NotificationApi { static permission = "granted"; constructor() { displays++; } }
    const app = boot("2026-11-08T07:00:00+01:00", null, false, { notification: NotificationApi,
      serviceWorker: { getRegistration: () => registration } });
    app.click("startReminders"); app.now("2026-11-08T08:00:00+01:00");
    const delivery = [...app.timers.values()][0].fn();
    // Neither the next label nor the in-page reminder waits for the pending browser API.
    assert.equal(app.el("nextReminder").textContent, "09:43");
    assert.ok(app.el("actionStatus").textContent.includes("08:00"));
    if (change === "stop") app.click("stopReminders");
    if (change === "edit") app.submit("manualForm");
    if (change === "day") { app.now("2026-11-09T08:00:00+01:00"); app.focus(); }
    if (change === "late") app.now("2026-11-08T08:06:00+01:00");
    const status = app.el("actionStatus").textContent;
    resolveRegistration({ active: {}, showNotification: async () => { displays++; } });
    await delivery;
    assert.equal(displays, 0); assert.equal(app.el("actionStatus").textContent, status);
    if (change === "stop") assert.equal(app.el("nextReminder").textContent, "Off");
  }
});

test("worker display rejection after Stop does not fall through to a late desktop notification", async () => {
  let rejectDisplay, displayEntered, constructorCalls = 0;
  const entered = new Promise(resolve => { displayEntered = resolve; });
  const display = new Promise((_, reject) => { rejectDisplay = reject; });
  class NotificationApi { static permission = "granted"; constructor() { constructorCalls++; } }
  const app = boot("2026-11-08T07:00:00+01:00", null, false, { notification: NotificationApi,
    serviceWorker: { getRegistration: async () => ({ active: {}, showNotification: () => { displayEntered(); return display; } }) } });
  app.click("startReminders"); app.now("2026-11-08T08:00:00+01:00");
  const delivery = [...app.timers.values()][0].fn();
  await entered; app.click("stopReminders"); rejectDisplay(new Error("Late display rejection"));
  await delivery;
  assert.equal(constructorCalls, 0);
  assert.equal(app.el("actionStatus").textContent, "Reminders stopped.");
  assert.equal(app.el("nextReminder").textContent, "Off");
});

test("revoked permission is checked again after an asynchronous registration lookup", async () => {
  let resolveRegistration, displays = 0;
  const registration = new Promise(resolve => { resolveRegistration = resolve; });
  class NotificationApi { static permission = "granted"; constructor() { displays++; } }
  const app = boot("2026-11-08T07:00:00+01:00", null, false, { notification: NotificationApi,
    serviceWorker: { getRegistration: () => registration } });
  app.click("startReminders"); app.now("2026-11-08T08:00:00+01:00");
  const delivery = [...app.timers.values()][0].fn();
  NotificationApi.permission = "denied";
  resolveRegistration({ active: {}, showNotification: async () => { displays++; } });
  await delivery;
  assert.equal(displays, 0);
  assert.ok(app.el("actionStatus").textContent.includes("only on this page"));
  assert.equal(app.el("nextReminder").textContent, "09:43");
});
