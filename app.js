const STORAGE_KEY = "drinkwater-ritual-state";
const LANGUAGE_KEY = "drinkwater-ritual-language";

const messages = {
  en: {
    language: "Language",
    exampleName: "e.g. Jane",
    progressLabel: "Water logged toward your daily goal",
    progress: percent => `${percent}% of daily goal`,
    progressValue: (amount, goal) => `${amount} ml of ${goal} ml`,
    invalidPlan: "Enter a goal from 500 to 5000 ml and 1 to 24 reminders. The end time must be later than the start time on the same day.",
    requiredField: "Fill in this field.",
    invalidField: "Enter a valid value.",
    outOfRange: (min, max) => `Enter a value from ${min} to ${max}.`,
    invalidStep: step => `Use increments of ${step}.`,
    planSaved: "Custom plan saved.",
    estimateApplied: "Your estimate is now your daily goal.",
    logged: (amount, total) => `Logged ${amount} ml. You have logged ${total} ml today.`,
    notificationsUnavailable: "System notifications are unavailable. Reminders will appear only on this page.",
    notificationsAllowed: "Notifications enabled. Start reminders for this page.",
    notificationsDenied: "Notifications were not enabled. Reminders will appear only on this page.",
    permissionFailed: "Could not get notification permission. Reminders will appear only on this page.",
    started: "Reminders started for this page.",
    stopped: "Reminders stopped.",
    storageFailed: "Your data could not be saved. It is available only while this page is open.",
    languageSaveFailed: "Your language preference could not be saved for your next visit.",
    perDay: count => `${count} per day`,
    emptyEstimate: "Complete the questionnaire for a daily goal estimate. This estimate is not medical advice.",
    emptySchedule: "No reminder schedule yet.",
    scheduledDrink: (index, time, amount) => `Drink ${index} at ${time} · about ${amount} ml`,
    dailyEstimate: (name, goal, count) => name
      ? `${name}, your estimated daily goal is ${goal} ml across ${count} drinks.`
      : `Your estimated daily goal is ${goal} ml across ${count} drinks.`,
    profileNote: (dosha, signal) => `This estimate uses your dosha profile (${dosha}) and how you usually feel (${signal}).`,
    doshas: { vata: "Vata", pitta: "Pitta", kapha: "Kapha", mixed: "mixed" },
    signals: { dry: "dry and sensitive", balanced: "balanced", heated: "warm and intense", heavy: "heavy and slow-paced" },
    medicalNote: "If you have kidney or heart problems, or your doctor has limited your fluid intake, discuss your daily goal with your doctor.",
    elements: e => `Air ${e.air}% · Fire ${e.fire}% · Water ${e.water}% · Earth ${e.earth}% · Space ${e.space}%`,
    reminderTitle: "Time for water",
    reminder: time => `Time for water. Your reminder was scheduled for ${time}.`,
    inlineOnly: time => `Time for water. Your reminder was scheduled for ${time}. System notifications are unavailable, so this reminder appears only on this page.`,
    off: "Off",
    noneToday: "No more today"
  },
  sk: {
    language: "Jazyk",
    exampleName: "Napríklad Jana",
    progressLabel: "Vypité množstvo vody v porovnaní s denným cieľom",
    progress: percent => `${percent} % denného cieľa`,
    progressValue: (amount, goal) => `${amount} ml z denného cieľa ${goal} ml`,
    invalidPlan: "Zadaj cieľ od 500 do 5000 ml a 1 až 24 pripomienok. Čas konca musí byť neskorší ako čas začiatku v tom istom dni.",
    requiredField: "Vyplň toto pole.",
    invalidField: "Zadaj platnú hodnotu.",
    outOfRange: (min, max) => `Zadaj hodnotu od ${min} do ${max}.`,
    invalidStep: step => `Použi krok ${step}.`,
    planSaved: "Vlastný plán je uložený.",
    estimateApplied: "Odhad sa použil ako nový denný cieľ.",
    logged: (amount, total) => `Pridané množstvo je ${amount} ml. Dnes spolu ${total} ml.`,
    notificationsUnavailable: "Systémové upozornenia nie sú dostupné. Pripomienky sa zobrazia iba na tejto stránke.",
    notificationsAllowed: "Upozornenia sú povolené. Teraz môžeš spustiť pripomienky pre túto stránku.",
    notificationsDenied: "Upozornenia nie sú povolené. Pripomienky sa zobrazia iba na tejto stránke.",
    permissionFailed: "Povolenie na upozornenia sa nepodarilo získať. Pripomienky sa zobrazia iba na tejto stránke.",
    started: "Pripomienky sú na tejto stránke spustené.",
    stopped: "Pripomienky sú zastavené.",
    storageFailed: "Údaje sa nepodarilo uložiť. Zostanú dostupné iba na tejto otvorenej stránke.",
    languageSaveFailed: "Výber jazyka sa nepodarilo uložiť pre ďalšiu návštevu.",
    perDay: count => `${count}× denne`,
    emptyEstimate: "Vyplň dotazník a získaj orientačný odhad denného cieľa. Nejde o lekárske odporúčanie.",
    emptySchedule: "Zatiaľ nemáš naplánované žiadne pripomienky.",
    scheduledDrink: (index, time, amount) => `${index}. dávka o ${time} · približne ${amount} ml`,
    dailyEstimate: (name, goal, count) => `${name ? name + ", tvoj" : "Tvoj"} orientačný denný cieľ je ${goal} ml v ${count} dávkach.`,
    profileNote: (dosha, signal) => `Odhad zohľadňuje tvoju dóšu (${dosha}) aj to, ako sa zvyčajne cítiš (${signal}).`,
    doshas: { vata: "váta", pitta: "pitta", kapha: "kapha", mixed: "zmiešaný profil" },
    signals: { dry: "pocit sucha a citlivosť", balanced: "v rovnováhe", heated: "pocit tepla a intenzita", heavy: "pocit ťažoby a pomalšie tempo" },
    medicalNote: "Ak máš problémy s obličkami alebo so srdcom, prípadne ti lekár obmedzil príjem tekutín, poraď sa s ním o svojom dennom cieli.",
    elements: e => `Vzduch ${e.air} % · Oheň ${e.fire} % · Voda ${e.water} % · Zem ${e.earth} % · Priestor ${e.space} %`,
    reminderTitle: "Čas napiť sa",
    reminder: time => `Čas napiť sa. Pripomienka bola naplánovaná na ${time}.`,
    inlineOnly: time => `Čas napiť sa. Pripomienka bola naplánovaná na ${time}. Systémové upozornenia nie sú dostupné, preto sa pripomienka zobrazuje iba na tejto stránke.`,
    off: "Vypnuté",
    noneToday: "Dnes už žiadna"
  }
};

function loadLanguage() {
  try { return localStorage.getItem(LANGUAGE_KEY) === "sk" ? "sk" : "en"; }
  catch { return "en"; }
}

let language = loadLanguage();
let actionMessage;
let hasManualError = false;
let languageSaveFailed = false;
let stateSaveFailed = false;
const staticLabels = Array.from(document.querySelectorAll("[data-sk]"), element => ({
  element, en: element.textContent, sk: element.dataset.sk
}));

function message(key, ...args) {
  const value = messages[language][key];
  return typeof value === "function" ? value(...args) : value;
}

function showAction(key, ...args) {
  actionMessage = { key, args };
  document.getElementById("actionStatus").textContent = message(key, ...args);
}

function showStorageStatus() {
  document.getElementById("storageStatus").textContent =
    [stateSaveFailed && message("storageFailed"), languageSaveFailed && message("languageSaveFailed")].filter(Boolean).join(" ");
}

function localizeFieldError(field) {
  field.setCustomValidity("");
  const validity = field.validity;
  if (validity.valid) return;
  let error = message("invalidField");
  if (validity.valueMissing && !validity.badInput) error = message("requiredField");
  else if (validity.rangeUnderflow || validity.rangeOverflow) error = message("outOfRange", field.min, field.max);
  else if (validity.stepMismatch) error = message("invalidStep", Number(field.step || 1).toLocaleString(language));
  field.setCustomValidity(error);
}

document.addEventListener("invalid", event => localizeFieldError(event.target), true);
document.addEventListener("input", event => {
  if (event.target.validity?.customError) event.target.setCustomValidity("");
});

function applyLanguage() {
  document.documentElement.lang = language;
  for (const label of staticLabels) label.element.textContent = label[language];
  document.getElementById("appManifest").setAttribute("href", language === "sk" ? "manifest-sk.json" : "manifest.json");
  document.getElementById("languageSwitch").setAttribute("aria-label", message("language"));
  document.getElementById("languageEn").setAttribute("aria-pressed", String(language === "en"));
  document.getElementById("languageSk").setAttribute("aria-pressed", String(language === "sk"));
  document.getElementById("name").setAttribute("placeholder", message("exampleName"));
  document.getElementById("dailyProgress").setAttribute("aria-label", message("progressLabel"));
  for (const field of document.querySelectorAll("input:invalid")) {
    if (field.validity.customError) localizeFieldError(field);
  }
  if (hasManualError) document.getElementById("manualError").textContent = message("invalidPlan");
  if (actionMessage) showAction(actionMessage.key, ...actionMessage.args);
  showStorageStatus();
}

function selectLanguage(selected) {
  language = selected;
  try {
    localStorage.setItem(LANGUAGE_KEY, selected);
    languageSaveFailed = false;
  } catch {
    languageSaveFailed = true;
  }
  applyLanguage();
  render();
}

document.getElementById("languageEn").addEventListener("click", () => selectLanguage("en"));
document.getElementById("languageSk").addEventListener("click", () => selectLanguage("sk"));
window.addEventListener("storage", event => {
  if (event.storageArea === localStorage && (event.key === LANGUAGE_KEY || event.key === null)) {
    language = loadLanguage();
    languageSaveFailed = false;
    applyLanguage();
    render();
  }
});

const defaultState = {
  lastTrackedDate: localDateKey(new Date()),
  consumed: 0,
  goal: 2200,
  remindersPerDay: 8,
  startTime: "08:00",
  endTime: "20:00",
  recommendation: null,
  schedule: [],
  notificationPermission: "default"
};

let state = loadState();
resetDailyStateIfNeeded();
ensureSchedule();
let remindersActive = false;
let timerGeneration = 0;
const reminderTimers = new Map();
let calendarContext = contextKey(new Date());

const consumedTodayEl = document.getElementById("consumedToday");
const goalTodayEl = document.getElementById("goalToday");
const nextReminderEl = document.getElementById("nextReminder");
const progressFillEl = document.getElementById("progressFill");
const progressTextEl = document.getElementById("progressText");
const recommendedGoalEl = document.getElementById("recommendedGoal");
const recommendedScheduleEl = document.getElementById("recommendedSchedule");
const elementProfileEl = document.getElementById("elementProfile");
const recommendationNotesEl = document.getElementById("recommendationNotes");
const scheduleListEl = document.getElementById("scheduleList");

const manualForm = document.getElementById("manualForm");
const quizForm = document.getElementById("quizForm");
const enableNotificationsBtn = document.getElementById("enableNotifications");
const startRemindersBtn = document.getElementById("startReminders");
const stopRemindersBtn = document.getElementById("stopReminders");

if ("serviceWorker" in navigator) {
  window.addEventListener("load", () => {
    navigator.serviceWorker.register("sw.js", { updateViaCache: "none" }).catch(() => {});
  });
}

function clearManualError() {
  hasManualError = false;
  document.getElementById("manualError").textContent = "";
  for (const id of ["manualGoal", "manualReminders", "manualStart", "manualEnd"]) {
    const field = document.getElementById(id);
    field.removeAttribute("aria-invalid");
    field.removeAttribute("aria-describedby");
    if (field.validity?.customError) field.setCustomValidity("");
  }
}

manualForm.addEventListener("submit", (event) => {
  event.preventDefault();
  clearManualError();

  const goal = Number(document.getElementById("manualGoal").value);
  const count = Number(document.getElementById("manualReminders").value);
  const start = document.getElementById("manualStart").value;
  const end = document.getElementById("manualEnd").value;
  if (!validPlan(goal, count, start, end)) {
    hasManualError = true;
    document.getElementById("manualError").textContent = message("invalidPlan");
    const invalid = document.getElementById(!Number.isInteger(goal) || goal < 500 || goal > 5000
      ? "manualGoal" : !Number.isInteger(count) || count < 1 || count > 24 ? "manualReminders" : "manualEnd");
    invalid.setAttribute("aria-invalid", "true");
    invalid.setAttribute("aria-describedby", "manualError");
    invalid.focus();
    return;
  }
  state.goal = goal;
  state.remindersPerDay = count;
  state.startTime = start;
  state.endTime = end;
  state.schedule = buildSchedule(state.startTime, state.endTime, state.remindersPerDay);

  saveAndRender(true);
  showAction("planSaved");
});

quizForm.addEventListener("submit", (event) => {
  event.preventDefault();

  const payload = {
    name: document.getElementById("name").value.trim(),
    birthDate: document.getElementById("birthDate").value,
    sex: document.getElementById("sex").value,
    weight: Number(document.getElementById("weight").value || 70),
    height: Number(document.getElementById("height").value || 170),
    activity: document.getElementById("activity").value,
    climate: document.getElementById("climate").value,
    bodySignal: document.getElementById("bodySignal").value,
    dosha: document.getElementById("dosha").value
  };

  const recommendation = generateRecommendation(payload);
  state.goal = recommendation.goal;
  state.remindersPerDay = recommendation.reminders;
  state.startTime = "07:30";
  state.endTime = "20:30";
  state.recommendation = recommendation;
  state.schedule = buildSchedule(state.startTime, state.endTime, state.remindersPerDay);

  clearManualError();
  hydrateForms();

  saveAndRender(true);
  showAction("estimateApplied");
});

document.querySelectorAll(".water-btn").forEach((button) => {
  button.addEventListener("click", () => {
    const now = new Date();
    const amount = Number(button.dataset.amount || 0);
    resetDailyStateIfNeeded(now);
    state.consumed += amount;
    saveAndRender(false, now);
    showAction("logged", amount, state.consumed);
  });
});

enableNotificationsBtn.addEventListener("click", async () => {
  try {
    const api = window.Notification;
    if (typeof api?.requestPermission !== "function") {
      showAction("notificationsUnavailable");
      return;
    }
    const permission = await api.requestPermission();
    state.notificationPermission = permission;
    saveAndRender();
    showAction(permission === "granted" ? "notificationsAllowed" : "notificationsDenied");
  } catch {
    showAction("permissionFailed");
  }
});

startRemindersBtn.addEventListener("click", () => {
  remindersActive = true;
  saveAndRender(true);
  showAction("started");
});

stopRemindersBtn.addEventListener("click", () => {
  remindersActive = false;
  clearReminderTimers();
  saveAndRender();
  showAction("stopped");
});

hydrateForms();
applyLanguage();
saveAndRender();
// Browsers can suspend timers; also reconcile on returning to a page or BFCache.
window.setInterval(() => saveAndRender(), 30000);
window.addEventListener("focus", () => saveAndRender());
window.addEventListener("pageshow", () => saveAndRender());
document.addEventListener("visibilitychange", () => {
  if (!document.hidden) saveAndRender();
});

function loadState() {
  try {
    const saved = localStorage.getItem(STORAGE_KEY);
    const loaded = saved ? JSON.parse(saved) : {};
    const result = { ...defaultState };
    if (loaded && typeof loaded === "object") {
      if (typeof loaded.lastTrackedDate === "string") result.lastTrackedDate = loaded.lastTrackedDate;
      if (Number.isSafeInteger(loaded.consumed) && loaded.consumed >= 0) result.consumed = loaded.consumed;
      if (validPlan(loaded.goal, loaded.remindersPerDay, loaded.startTime, loaded.endTime)) {
        for (const key of ["goal", "remindersPerDay", "startTime", "endTime"]) result[key] = loaded[key];
      }
      result.recommendation = readRecommendation(loaded.recommendation);
    }
    // Schedules and timer identifiers from storage are never trusted or resumed.
    return result;
  } catch {
    return { ...defaultState };
  }
}

function localDateKey(now) {
  return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, "0")}-${String(now.getDate()).padStart(2, "0")}`;
}

function contextKey(now) {
  return `${localDateKey(now)}:${now.getTimezoneOffset()}`;
}

function validPlan(goal, count, start, end) {
  const time = value => typeof value === "string" && /^([01]\d|2[0-3]):[0-5]\d$/.test(value);
  return Number.isInteger(goal) && goal >= 500 && goal <= 5000 &&
    Number.isInteger(count) && count >= 1 && count <= 24 && time(start) && time(end) && end > start;
}

function resetDailyStateIfNeeded(now = new Date()) {
  const today = localDateKey(now);
  if (state.lastTrackedDate !== today) {
    state.lastTrackedDate = today;
    state.consumed = 0;
  }
}

function ensureSchedule() {
  if (!Array.isArray(state.schedule) || !state.schedule.length) {
    state.schedule = buildSchedule(state.startTime, state.endTime, state.remindersPerDay);
  }
}

function hydrateForms() {
  document.getElementById("manualGoal").value = String(state.goal);
  document.getElementById("manualReminders").value = String(state.remindersPerDay);
  document.getElementById("manualStart").value = state.startTime;
  document.getElementById("manualEnd").value = state.endTime;
}

function saveAndRender(planChanged = false, now = new Date()) {
  resetDailyStateIfNeeded(now);
  const changedContext = calendarContext !== contextKey(now);
  calendarContext = contextKey(now);
  if (remindersActive && (planChanged || changedContext)) scheduleReminderTimers(now);
  try {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(state));
    stateSaveFailed = false;
  } catch {
    stateSaveFailed = true;
  }
  showStorageStatus();
  render();
}

function render() {
  consumedTodayEl.textContent = `${state.consumed} ml`;
  goalTodayEl.textContent = `${state.goal} ml`;

  const progress = Math.min(100, Math.round((state.consumed / state.goal) * 100) || 0);
  progressFillEl.style.width = `${progress}%`;
  progressTextEl.textContent = message("progress", progress);
  const progressBar = document.getElementById("dailyProgress");
  progressBar.setAttribute("aria-valuenow", String(progress));
  progressBar.setAttribute("aria-valuetext", message("progressValue", state.consumed, state.goal));

  const recommendation = state.recommendation;
  recommendedGoalEl.textContent = `${recommendation?.goal ?? defaultState.goal} ml`;
  recommendedScheduleEl.textContent = message("perDay", recommendation?.reminders ?? defaultState.remindersPerDay);
  if (recommendation) {
    elementProfileEl.textContent = recommendation.elements
      ? message("elements", recommendation.elements) : recommendation.elementsLabel;
    recommendationNotesEl.replaceChildren(...recommendation.notes.map(note => {
      const paragraph = document.createElement("p");
      paragraph.textContent = formatNote(note, recommendation);
      return paragraph;
    }));
  } else {
    elementProfileEl.textContent = message("elements", { air: 20, fire: 20, water: 20, earth: 20, space: 20 });
    recommendationNotesEl.textContent = message("emptyEstimate");
  }

  renderSchedule();
  nextReminderEl.textContent = getNextReminderLabel();
}

function renderSchedule() {
  scheduleListEl.replaceChildren();
  if (!state.schedule.length) {
    const item = document.createElement("li");
    item.textContent = message("emptySchedule");
    scheduleListEl.append(item);
    return;
  }

  const dose = Math.round(state.goal / state.schedule.length);
  state.schedule.forEach((time, index) => {
    const item = document.createElement("li");
    item.textContent = message("scheduledDrink", index + 1, time, dose);
    scheduleListEl.append(item);
  });
}

function buildSchedule(startTime, endTime, remindersPerDay) {
  const startMinutes = timeToMinutes(startTime);
  const endMinutes = timeToMinutes(endTime);

  if (remindersPerDay <= 1 || endMinutes <= startMinutes) {
    return [startTime];
  }

  const interval = (endMinutes - startMinutes) / (remindersPerDay - 1);
  return Array.from({ length: remindersPerDay }, (_, index) =>
    minutesToTime(Math.round(startMinutes + interval * index))
  );
}

function formatNote(note, recommendation) {
  if (typeof note === "string") return note;
  if (note.type === "goal") return message("dailyEstimate", note.name, recommendation.goal, recommendation.reminders);
  if (note.type === "profile") return message("profileNote", messages[language].doshas[note.dosha], messages[language].signals[note.signal]);
  return message("medicalNote");
}

function readRecommendation(rec) {
  if (!rec || !Number.isFinite(rec.goal) || !Number.isFinite(rec.reminders) || !Array.isArray(rec.notes)) return null;
  const result = { ...rec };
  const elementKeys = ["air", "fire", "water", "earth", "space"];
  if (!elementKeys.every(key => Number.isFinite(rec.elements?.[key]))) {
    if (typeof rec.elementsLabel !== "string") return null;
    // Older clients also stored the rendered label. Recover its values when possible.
    const match = /^Vzduch (\d+)\s*% · Ohen (\d+)\s*% · Voda (\d+)\s*% · Zem (\d+)\s*% · Priestor (\d+)\s*%$/.exec(rec.elementsLabel);
    result.elements = match ? Object.fromEntries(elementKeys.map((key, i) => [key, Number(match[i + 1])])) : null;
  }
  if (result.elements) delete result.elementsLabel;
  result.notes = rec.notes.map(note => readNote(note, rec));
  return result.notes.includes(null) ? null : result;
}

// Recognize the exact wording saved by the original PWA. Other text stays literal.
function readNote(note, rec) {
  if (typeof note === "string") {
    const suffix = ` ma orientacny ciel ${rec.goal} ml denne rozdeleny do ${rec.reminders} davok.`;
    if (note.endsWith(suffix)) {
      const name = note.slice(0, -suffix.length);
      return { type: "goal", name: name === "Pouzivatel" ? "" : name };
    }
    const profile = /^Dosha profil (vata|pitta|kapha|mixed) a telesne signaly typu (dry|balanced|heated|heavy) upravuju odporucanie najma smerom k pravidelnosti a teplote tekutin\.$/.exec(note);
    if (profile) return { type: "profile", dosha: profile[1], signal: profile[2] };
    if (note === "Ak mas problemy s oblickami, srdcom alebo ti lekar obmedzil tekutiny, tento wellness odhad si treba individualne upravit.")
      return { type: "medical" };
    return note;
  }
  if (note?.type === "goal" && typeof note.name === "string") return note;
  if (note?.type === "profile" && typeof note.dosha === "string" && typeof note.signal === "string" &&
      Object.hasOwn(messages.en.doshas, note.dosha) && Object.hasOwn(messages.en.signals, note.signal)) return note;
  if (note?.type === "medical") return note;
  return null;
}

function generateRecommendation(payload) {
  const age = calculateAge(payload.birthDate);
  const bmi = payload.weight / Math.pow(payload.height / 100, 2);

  let goal = payload.weight * 32;

  if (payload.activity === "medium") goal += 300;
  if (payload.activity === "high") goal += 700;

  if (payload.climate === "hot") goal += 450;
  if (payload.climate === "cool") goal -= 150;

  if (payload.bodySignal === "dry") goal += 250;
  if (payload.bodySignal === "heated") goal += 200;
  if (payload.bodySignal === "heavy") goal -= 100;

  if (payload.dosha === "vata") goal += 200;
  if (payload.dosha === "pitta") goal += 250;
  if (payload.dosha === "kapha") goal -= 100;

  if (age >= 55) goal += 150;
  if (bmi >= 28) goal += 150;

  goal = clamp(Math.round(goal / 50) * 50, 1400, 4500);

  const reminders = clamp(Math.round(goal / 280), 5, 12);
  const elements = calculateElementProfile(payload);

  return {
    age,
    bmi: Number(bmi.toFixed(1)),
    goal,
    reminders,
    elements,
    notes: [
      { type: "goal", name: payload.name },
      { type: "profile", dosha: payload.dosha, signal: payload.bodySignal },
      { type: "medical" }
    ]
  };
}

function calculateElementProfile(payload) {
  let air = 20;
  let fire = 20;
  let water = 20;
  let earth = 20;
  let space = 20;

  if (payload.dosha === "vata") {
    air += 18;
    space += 16;
    water -= 10;
    earth -= 8;
  }

  if (payload.dosha === "pitta") {
    fire += 22;
    water += 8;
    air -= 6;
  }

  if (payload.dosha === "kapha") {
    water += 16;
    earth += 18;
    fire -= 8;
    space -= 6;
  }

  if (payload.bodySignal === "dry") {
    air += 8;
    water -= 5;
  }

  if (payload.bodySignal === "heated") {
    fire += 8;
    water += 4;
  }

  if (payload.bodySignal === "heavy") {
    earth += 6;
    water += 5;
    air -= 4;
  }

  if (payload.climate === "hot") {
    fire += 6;
    water += 3;
  }

  if (payload.climate === "cool") {
    earth += 4;
    water -= 2;
  }

  const birthInfluence = deriveBirthInfluence(payload.birthDate);
  air += birthInfluence.air;
  fire += birthInfluence.fire;
  water += birthInfluence.water;
  earth += birthInfluence.earth;
  space += birthInfluence.space;

  const total = air + fire + water + earth + space;

  return {
    air: Math.round((air / total) * 100),
    fire: Math.round((fire / total) * 100),
    water: Math.round((water / total) * 100),
    earth: Math.round((earth / total) * 100),
    space: Math.round((space / total) * 100)
  };
}

function deriveBirthInfluence(birthDate) {
  if (!birthDate) {
    return { air: 0, fire: 0, water: 0, earth: 0, space: 0 };
  }

  const date = new Date(birthDate);
  const month = date.getMonth() + 1;
  const day = date.getDate();
  const seed = (month * 31 + day) % 5;

  const patterns = [
    { air: 3, fire: 1, water: 0, earth: 1, space: 2 },
    { air: 1, fire: 3, water: 1, earth: 0, space: 2 },
    { air: 0, fire: 1, water: 3, earth: 2, space: 0 },
    { air: 1, fire: 0, water: 1, earth: 3, space: 1 },
    { air: 2, fire: 1, water: 1, earth: 0, space: 3 }
  ];

  return patterns[seed];
}

function calculateAge(birthDate) {
  if (!birthDate) return 30;
  const today = new Date();
  const dob = new Date(birthDate);
  let age = today.getFullYear() - dob.getFullYear();
  const monthDiff = today.getMonth() - dob.getMonth();

  if (monthDiff < 0 || (monthDiff === 0 && today.getDate() < dob.getDate())) {
    age -= 1;
  }

  return age;
}

async function triggerReminder(timeLabel, canDeliver) {
  if (!canDeliver()) return;
  // An in-page reminder remains visible even if a browser API never settles.
  showAction("reminder", timeLabel);
  const options = () => ({ body: message("reminder", timeLabel), lang: language, icon: "icon.svg", tag: "drinkwater-reminder" });
  try {
    const api = window.Notification;
    if (api?.permission === "granted") {
      let registration;
      try { registration = await navigator.serviceWorker?.getRegistration?.(); } catch { /* Try the desktop API below. */ }
      if (!canDeliver()) return;
      if (api.permission === "granted" && registration?.active && typeof registration.showNotification === "function") {
        try {
          await registration.showNotification(message("reminderTitle"), options());
          return;
        } catch { /* Rejection must not break timer reconciliation or the page. */ }
      }
      if (!canDeliver()) return;
      // Most mobile browsers reject this constructor; it is only a desktop fallback.
      if (api.permission === "granted") {
        try { new api(message("reminderTitle"), options()); return; } catch { /* Keep the in-page reminder. */ }
      }
    }
  } catch { /* Permissions and browser APIs can become unavailable while the page is open. */ }
  if (canDeliver()) showAction("inlineOnly", timeLabel);
}

function getNextReminderLabel() {
  if (!remindersActive) return message("off");
  const now = new Date();
  const next = [...reminderTimers.values()].filter(item => item.target > now).sort((a, b) => a.target - b.target)[0];
  return next ? next.timeLabel : message("noneToday");
}

function createTodayTime(timeLabel, now = new Date()) {
  const [hours, minutes] = timeLabel.split(":").map(Number);
  const date = new Date(now);
  date.setHours(hours, minutes, 0, 0);
  return date;
}

function clearReminderTimers() {
  timerGeneration++;
  reminderTimers.forEach((_, id) => window.clearTimeout(id));
  reminderTimers.clear();
}

function scheduleReminderTimers(now) {
  clearReminderTimers();
  const generation = timerGeneration;
  state.schedule.forEach(timeLabel => {
    const target = createTodayTime(timeLabel, now);
    if (target <= now) return;
    const context = contextKey(now);
    const id = window.setTimeout(async () => {
      if (!remindersActive || generation !== timerGeneration) return;
      reminderTimers.delete(id);
      // Reconcile before awaiting any notification API, even one that stalls or rejects.
      saveAndRender();
      const canDeliver = () => {
        const current = new Date();
        return remindersActive && generation === timerGeneration && context === contextKey(current) &&
          current - target >= 0 && current - target <= 5 * 60000;
      };
      if (canDeliver()) await triggerReminder(timeLabel, canDeliver);
    }, target - now);
    reminderTimers.set(id, { timeLabel, target });
  });
}

function timeToMinutes(time) {
  const [hours, minutes] = time.split(":").map(Number);
  return hours * 60 + minutes;
}

function minutesToTime(minutes) {
  const normalized = ((minutes % 1440) + 1440) % 1440;
  const hours = String(Math.floor(normalized / 60)).padStart(2, "0");
  const mins = String(normalized % 60).padStart(2, "0");
  return `${hours}:${mins}`;
}

function clamp(value, min, max) {
  return Math.min(max, Math.max(min, value));
}
