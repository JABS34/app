// Like shots.js, for the many screens of the monkey: it also looks for texts and controls on top of each other,
// for what is out of the screen and for targets under 48 dp. Usage: node monkey-shots.js <folder> [no pictures: 1]
const { chromium } = require('playwright');
const fs = require('fs');
const path = require('path');
const folder = path.resolve(process.argv[2]), plain = process.argv[3] === '1';
(async () => {
  const browser = await chromium.launch({ args: ['--allow-file-access-from-files'] });
  const all = new Map();
  const page = await browser.newPage();
  for (const file of fs.readdirSync(folder).filter(f => f.endsWith('.html')).sort()) {
    const name = file.slice(0, -5);
    if (!plain && fs.existsSync(path.join(folder, name + '.png'))) continue;
    await page.goto('file://' + path.join(folder, file));
    const box = await page.locator('#screen').boundingBox();
    await page.setViewportSize({ width: Math.round(box.width), height: Math.round(box.height) });
    await page.evaluate(() => document.fonts.ready);
    const found = await page.evaluate(() => {
      const list = [], root = document.getElementById('screen'), S = root.getBoundingClientRect();
      const short = Math.min(S.width, S.height), dp = short / (S.width / S.height > 0.75 && S.width / S.height < 1.34 ? 700 : short === 720 ? 360 : 411);
      const seen = e => { for (let n = e; n && n !== root; n = n.parentElement) if (+getComputedStyle(n).opacity < 0.3) return false; return true; };
      const every = [...root.querySelectorAll('div')], order = new Map(every.map((e, i) => [e, i]));
      const covers = every.filter(e => { const r = e.getBoundingClientRect(), s = getComputedStyle(e), a = s.backgroundColor.match(/[\d.]+/g) || []; return r.width > S.width * 0.95 && r.height > S.height * 0.9 && (a.length === 3 || +a[3] > 0.35) && +s.opacity > 0.3; });
      const covered = e => covers.some(c => c !== e && order.get(c) > order.get(e) && !e.contains(c) && !c.contains(e));
      const clip = (e, r) => { let b = { left: r.left, right: r.right, top: r.top, bottom: r.bottom }; for (let n = e.parentElement; n && n !== root; n = n.parentElement) if (n.style.overflow === 'hidden') { const c = n.getBoundingClientRect(); b = { left: Math.max(b.left, c.left), right: Math.min(b.right, c.right), top: Math.max(b.top, c.top), bottom: Math.min(b.bottom, c.bottom) }; } return b; };
      const area = b => Math.max(0, b.right - b.left) * Math.max(0, b.bottom - b.top);
      const cross = (a, b) => area({ left: Math.max(a.left, b.left), right: Math.min(a.right, b.right), top: Math.max(a.top, b.top), bottom: Math.min(a.bottom, b.bottom) });
      const texts = [...root.querySelectorAll('.t')].filter(e => e.firstElementChild && e.firstElementChild.textContent.trim() && seen(e) && !covered(e)).map(e => {
        const r = document.createRange(); r.selectNodeContents(e.firstElementChild);
        const raw = r.getBoundingClientRect(), a = e.getBoundingClientRect();
        // What is really painted of a line is about seven tenths of its height.
        const slim = { left: raw.left, right: raw.right, top: raw.top + raw.height * 0.14, bottom: raw.bottom - raw.height * 0.16 };
        return { e, name: e.firstElementChild.textContent.slice(0, 60), raw, a, b: clip(e, slim), whole: slim };
      });
      for (const t of texts) {
        const k = t.a.width / t.e.offsetWidth;
        if (t.raw.width > t.a.width + 2 || t.raw.height > t.a.height + 8 * k) list.push(`NO CABE "${t.name}" ${Math.round(t.raw.width / k)}x${Math.round(t.raw.height / k)} en ${t.e.offsetWidth}x${t.e.offsetHeight}`);
        const listed = [...(function* (n) { for (; n && n !== root; n = n.parentElement) yield n; })(t.e.parentElement)].some(n => n.style.overflow === 'hidden');
        if (!listed && area(t.b) > 0 && (t.b.left < S.left - 1 || t.b.right > S.right + 1 || t.b.top < S.top - 1 || t.b.bottom > S.bottom + 1)) list.push(`FUERA "${t.name}"`);
      }
      for (let i = 0; i < texts.length; i++) for (let j = i + 1; j < texts.length; j++) {
        const x = cross(texts[i].b, texts[j].b);
        if (x > 0.06 * Math.min(area(texts[i].whole), area(texts[j].whole)) && x > 30) list.push(`SE PISAN "${texts[i].name}" y "${texts[j].name}"`);
      }
      const touch = [...root.querySelectorAll('[data-touch]')].filter(e => seen(e) && !covered(e)).map(e => ({ e, r: e.getBoundingClientRect(), b: clip(e, e.getBoundingClientRect()) }));
      for (const t of touch) {
        for (const w of texts) if (!t.e.contains(w.e) && !w.e.contains(t.e) && cross(t.b, w.b) > 0.1 * area(w.whole)) list.push(`BOTÓN «${t.e.title}» SOBRE TEXTO "${w.name}"`);
        if (area(t.r) > 0 && area(t.b) > 0) {
          // Some answer a little beyond what they show.
          const small = (Math.min(t.r.width, t.r.height) + 2 * (+t.e.dataset.reach || 0) * t.r.width / t.e.offsetWidth) / dp;
          if (small < 47.5) list.push(`PEQUEÑO «${t.e.title}» ${Math.round(small)} dp`);
          const inside = cross(t.r, S);
          if (inside < area(t.r) * 0.9 && area(t.b) > area(t.r) * 0.9) list.push(`BOTÓN FUERA «${t.e.title}» ${Math.round(100 - inside * 100 / area(t.r))} %`);
        }
      }
      return [...new Set(list)];
    });
    found.forEach(f => { const w = all.get(f) || []; w.push(name); all.set(f, w); });
    if (!plain) await page.screenshot({ path: path.join(folder, name + '.png') });
  }
  await browser.close();
  for (const [f, w] of [...all].sort((a, b) => b[1].length - a[1].length)) console.log(`${w.length}x ${f}   [${w.slice(0, 3).join(', ')}]`);
})();
