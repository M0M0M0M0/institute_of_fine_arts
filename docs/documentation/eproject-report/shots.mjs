// Takes the screenshots for the report with a headless Edge driven over the DevTools protocol.
// Usage: node shots.mjs <outputDir>
import { spawn } from "node:child_process";
import { writeFileSync, mkdirSync } from "node:fs";
import { join } from "node:path";

const OUT = process.argv[2];
mkdirSync(OUT, { recursive: true });
const BASE = "http://localhost:5000";
const EDGE = "C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe";
const PORT = 9333;

// Pages to capture: [file, user or null for guest, path, full page?]
const SHOTS = [
  ["01_home", null, "/", false],
  ["02_login", null, "/login", false],
  ["03_student_dashboard", "student01", "/student", false],
  ["04_student_submit", "student01", "/student/submissions/new?competitionId=6", false],
  ["05_student_results", "student01", "/student/results", false],
  ["06_student_offers", "student01", "/student/exhibition-offers", false],
  ["07_teacher_grading", "teacher01", "/teacher/evaluations/16", true],
  ["08_staff_competition", "staff01", "/staff/competitions/3", false],
  ["09_staff_exhibition_entries", "staff01", "/staff/exhibition-entries?exhibitionId=2", false],
  ["10_staff_report", "staff01", "/reports/rpt-01?competitionId=1", false],
  ["11_admin_students", "admin01", "/admin/students", false],
];
const PASSWORDS = { student01: "Student@123", teacher01: "Teacher@123", staff01: "Staff@123", admin01: "Admin@123" };

const edge = spawn(EDGE, ["--headless=new", `--remote-debugging-port=${PORT}`, `--user-data-dir=${join(OUT, "..", "edge-profile")}`,
  "--window-size=1366,900", "--hide-scrollbars", "about:blank"], { stdio: "ignore" });
const sleep = ms => new Promise(r => setTimeout(r, ms));

let targets;
for (let i = 0; i < 40; i++) {
  try { targets = await (await fetch(`http://127.0.0.1:${PORT}/json/list`)).json(); if (targets.some(t => t.type === "page")) break; } catch { }
  await sleep(500);
}
const ws = new WebSocket(targets.find(t => t.type === "page").webSocketDebuggerUrl);
await new Promise(r => ws.addEventListener("open", r));
let id = 0; const pending = new Map(); const waiters = [];
ws.addEventListener("message", e => {
  const m = JSON.parse(e.data);
  if (m.id && pending.has(m.id)) { pending.get(m.id)(m); pending.delete(m.id); }
  if (m.method) waiters.filter(w => w.method === m.method).forEach(w => { w.resolve(m); waiters.splice(waiters.indexOf(w), 1); });
});
const send = (method, params = {}) => new Promise(r => { const n = ++id; pending.set(n, r); ws.send(JSON.stringify({ id: n, method, params })); });
const once = method => new Promise(resolve => waiters.push({ method, resolve }));
const go = async url => { const p = once("Page.loadEventFired"); await send("Page.navigate", { url }); await p; await sleep(1200); };
const evalJs = expr => send("Runtime.evaluate", { expression: expr, awaitPromise: true });

await send("Page.enable");
await send("Emulation.setDeviceMetricsOverride", { width: 1366, height: 900, deviceScaleFactor: 1, mobile: false });

let current = undefined;
for (const [file, user, path, full] of SHOTS) {
  if (user !== current) {
    await send("Network.clearBrowserCookies");
    if (user) {
      await go(`${BASE}/login`);
      const p = once("Page.loadEventFired");
      await evalJs(`(() => { const f = document.querySelector('main form'); f.querySelector('[name=Username]').value = ${JSON.stringify(user)};
        f.querySelector('[name=Password]').value = ${JSON.stringify(PASSWORDS[user])}; f.submit(); })()`);
      await p; await sleep(800);
    }
    current = user;
  }
  await go(BASE + path);
  let clip;
  if (full) {
    const m = await send("Page.getLayoutMetrics");
    const h = Math.min(Math.ceil(m.result.cssContentSize.height), 2200);
    clip = { x: 0, y: 0, width: 1366, height: h, scale: 1 };
  }
  const shot = await send("Page.captureScreenshot", { format: "png", ...(clip ? { clip, captureBeyondViewport: true } : {}) });
  writeFileSync(join(OUT, file + ".png"), Buffer.from(shot.result.data, "base64"));
  const title = await evalJs("document.title");
  console.log(file, "-", title.result.result.value);
}
ws.close(); edge.kill();
