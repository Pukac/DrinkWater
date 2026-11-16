const STORAGE_KEY = "drinkwater-ritual-state";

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

manualForm.addEventListener("submit", (event) => {
  event.preventDefault();
  document.getElementById("manualError").textContent = "";
  for (const id of ["manualGoal", "manualReminders", "manualStart", "manualEnd"]) {
    document.getElementById(id).removeAttribute("aria-invalid");
    document.getElementById(id).removeAttribute("aria-describedby");
  }

  const goal = Number(document.getElementById("manualGoal").value);
  const count = Number(document.getElementById("manualReminders").value);
  const start = document.getElementById("manualStart").value;
  const end = document.getElementById("manualEnd").value;
  if (!validPlan(goal, count, start, end)) {
    document.getElementById("manualError").textContent = "Zadaj ciel 500 az 5000 ml, 1 az 24 pripomienok a casy HH:mm s koncom neskor v rovnakom dni.";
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
  document.getElementById("actionStatus").textContent = "Manualny plan ulozeny.";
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

  document.getElementById("manualGoal").value = String(state.goal);
  document.getElementById("manualReminders").value = String(state.remindersPerDay);
  document.getElementById("manualStart").value = state.startTime;
  document.getElementById("manualEnd").value = state.endTime;

  saveAndRender(true);
  document.getElementById("actionStatus").textContent = "Orientacny odhad pouzity ako novy ciel.";
});

document.querySelectorAll(".water-btn").forEach((button) => {
  button.addEventListener("click", () => {
    const now = new Date();
    const amount = Number(button.dataset.amount || 0);
    resetDailyStateIfNeeded(now);
    state.consumed += amount;
    saveAndRender(false, now);
    document.getElementById("actionStatus").textContent = `Zapisanych ${amount} ml. Dnes spolu ${state.consumed} ml.`;
  });
});

enableNotificationsBtn.addEventListener("click", async () => {
  try {
    const api = window.Notification;
    if (typeof api?.requestPermission !== "function") {
      document.getElementById("actionStatus").textContent = "Systemove upozornenia nie su dostupne. Pripomienky sa zobrazia iba v otvorenej stranke.";
      return;
    }
    const permission = await api.requestPermission();
    state.notificationPermission = permission;
    saveAndRender();
    document.getElementById("actionStatus").textContent = permission === "granted"
      ? "Upozornenia povolene. Pripomienky spusti pre tuto otvorenu stranku."
      : "Upozornenia neboli povolene. Pripomienky sa zobrazia iba v otvorenej stranke.";
  } catch {
    document.getElementById("actionStatus").textContent = "Povolenie upozorneni sa nepodarilo ziskat. Pripomienky sa zobrazia iba v otvorenej stranke.";
  }
});

startRemindersBtn.addEventListener("click", () => {
  remindersActive = true;
  saveAndRender(true);
  document.getElementById("actionStatus").textContent = "Pripomienky spustene pre tuto otvorenu stranku.";
});

stopRemindersBtn.addEventListener("click", () => {
  remindersActive = false;
  clearReminderTimers();
  saveAndRender();
  document.getElementById("actionStatus").textContent = "Pripomienky zastavene.";
});

hydrateForms();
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
      const rec = loaded.recommendation;
      if (rec && Number.isFinite(rec.goal) && Number.isFinite(rec.reminders) &&
          typeof rec.elementsLabel === "string" && Array.isArray(rec.notes) && rec.notes.every(n => typeof n === "string")) {
        result.recommendation = rec;
      }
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
    document.getElementById("storageStatus").textContent = "";
  } catch {
    document.getElementById("storageStatus").textContent = "Data sa nepodarilo ulozit. Zostavaju iba v tejto otvorenej stranke.";
  }
  render();
}

function render() {
  consumedTodayEl.textContent = `${state.consumed} ml`;
  goalTodayEl.textContent = `${state.goal} ml`;

  const progress = Math.min(100, Math.round((state.consumed / state.goal) * 100) || 0);
  progressFillEl.style.width = `${progress}%`;
  progressTextEl.textContent = `${progress} % denneho ciela`;
  const progressBar = document.getElementById("dailyProgress");
  progressBar.setAttribute("aria-valuenow", String(progress));
  progressBar.setAttribute("aria-valuetext", `${state.consumed} ml z ciela ${state.goal} ml`);

  if (state.recommendation) {
    recommendedGoalEl.textContent = `${state.recommendation.goal} ml`;
    recommendedScheduleEl.textContent = `${state.recommendation.reminders}x denne`;
    elementProfileEl.textContent = state.recommendation.elementsLabel;
    recommendationNotesEl.replaceChildren(...state.recommendation.notes.map(note => {
      const paragraph = document.createElement("p");
      paragraph.textContent = note;
      return paragraph;
    }));
  } else {
    recommendationNotesEl.textContent = "Vypln dotaznik pre orientacny wellness odhad. Nejde o lekarske odporucanie.";
  }

  renderSchedule();
  nextReminderEl.textContent = getNextReminderLabel();
}

function renderSchedule() {
  scheduleListEl.replaceChildren();
  if (!state.schedule.length) {
    const item = document.createElement("li");
    item.textContent = "Zatial nie je vytvoreny ziaden harmonogram.";
    scheduleListEl.append(item);
    return;
  }

  state.schedule.forEach((time, index) => {
      const dose = Math.round(state.goal / state.schedule.length);
      const item = document.createElement("li");
      item.textContent = `${index + 1}. davka o ${time} - orientacne ${dose} ml`;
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

  const notes = [
    `${payload.name || "Pouzivatel"} ma orientacny ciel ${goal} ml denne rozdeleny do ${reminders} davok.`,
    `Dosha profil ${payload.dosha} a telesne signaly typu ${payload.bodySignal} upravuju odporucanie najma smerom k pravidelnosti a teplote tekutin.`,
    `Ak mas problemy s oblickami, srdcom alebo ti lekar obmedzil tekutiny, tento wellness odhad si treba individualne upravit.`
  ];

  return {
    age,
    bmi: Number(bmi.toFixed(1)),
    goal,
    reminders,
    elements,
    elementsLabel: `Vzduch ${elements.air}% · Ohen ${elements.fire}% · Voda ${elements.water}% · Zem ${elements.earth}% · Priestor ${elements.space}%`,
    notes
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
  const message = `Cas na vodu. Planovana pripomienka na ${timeLabel}.`;
  const status = document.getElementById("actionStatus");
  // An in-page reminder remains visible even if a browser API never settles.
  status.textContent = message;
  const options = { body: message, icon: "icon.svg", tag: "drinkwater-reminder" };
  try {
    const api = window.Notification;
    if (api?.permission === "granted") {
      let registration;
      try { registration = await navigator.serviceWorker?.getRegistration?.(); } catch { /* Try the desktop API below. */ }
      if (!canDeliver()) return;
      if (api.permission === "granted" && registration?.active && typeof registration.showNotification === "function") {
        try {
          await registration.showNotification("Cas na vodu", options);
          return;
        } catch { /* Rejection must not break timer reconciliation or the page. */ }
      }
      if (!canDeliver()) return;
      // Most mobile browsers reject this constructor; it is only a desktop fallback.
      if (api.permission === "granted") {
        try { new api("Cas na vodu", options); return; } catch { /* Keep the in-page reminder. */ }
      }
    }
  } catch { /* Permissions and browser APIs can become unavailable while the page is open. */ }
  if (canDeliver()) {
    status.textContent = `${message} Systemove upozornenie nie je dostupne; pripomienka je iba v otvorenej stranke.`;
  }
}

function getNextReminderLabel() {
  if (!remindersActive) return "Vypnute";
  const now = new Date();
  const next = [...reminderTimers.values()].filter(item => item.target > now).sort((a, b) => a.target - b.target)[0];
  return next ? next.timeLabel : "Dnes uz ziadna";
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
