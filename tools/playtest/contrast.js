// Measures the contrast of every text of the exported frames over what is really drawn behind it: panels, lights and pictures.
// Usage: node contrast.js <folder> [more folders]      Asks for WCAG AAA: 7 for the text that is read, 4.5 for the large one.
const { chromium } = require('playwright');
const fs = require('fs');
const path = require('path');

const Large = 24, LargeBold = 18.66, Phone = 411;
(async () => {
  const browser = await chromium.launch({ args: ['--allow-file-access-from-files'] });
  const worst = new Map();
  let measured = 0;
  for (const folder of process.argv.slice(2).map(f => path.resolve(f))) {
    for (const file of fs.readdirSync(folder).filter(f => f.endsWith('.html')).sort()) {
      const page = await browser.newPage();
      await page.goto('file://' + path.join(folder, file));
      const box = await page.locator('#screen').boundingBox();
      await page.setViewportSize({ width: Math.round(box.width), height: Math.round(box.height) });
      await page.evaluate(() => document.fonts.ready);
      const written = (await page.screenshot()).toString('base64');
      await page.addStyleTag({ content: '.t,.t *{color:transparent!important;text-shadow:none!important;-webkit-text-stroke:0!important}' });
      const bare = (await page.screenshot()).toString('base64');
      const found = await page.evaluate(async ({ written, bare, Phone }) => {
        const pixels = async data => {
          const image = new Image();
          image.src = 'data:image/png;base64,' + data;
          await image.decode();
          const canvas = document.createElement('canvas');
          canvas.width = image.width; canvas.height = image.height;
          const pen = canvas.getContext('2d');
          pen.drawImage(image, 0, 0);
          return pen.getImageData(0, 0, image.width, image.height);
        };
        const a = await pixels(written), b = await pixels(bare), list = [];
        const light = (d, i) => {
          const part = k => { const v = d[i + k] / 255; return v <= 0.04045 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4; };
          return 0.2126 * part(0) + 0.7152 * part(1) + 0.0722 * part(2);
        };
        const screen = document.getElementById('screen').getBoundingClientRect(), dp = Phone / Math.min(screen.width, screen.height);
        // A dialog darkens the whole page under it: what stays below is not there to be read now.
        const veils = [...document.querySelectorAll('#screen div:not(.t)')].filter(d => {
          const r = d.getBoundingClientRect(), paint = getComputedStyle(d), ground = (paint.backgroundColor.match(/[\d.]+/g) || []).map(Number);
          return r.width * r.height > screen.width * screen.height * 0.6 && ground.length && (ground[3] ?? 1) * paint.opacity > 0.2 && paint.webkitMaskImage === 'none';
        });
        for (const e of document.querySelectorAll('.t')) {
          if (veils.some(v => e.compareDocumentPosition(v) & Node.DOCUMENT_POSITION_FOLLOWING)) continue;
          const span = e.firstElementChild;
          if (!span || !span.textContent.trim()) continue;
          let clear = 1;
          for (let n = e; n && n.id !== 'screen'; n = n.parentElement) clear *= +getComputedStyle(n).opacity;
          const style = getComputedStyle(span), r = span.getBoundingClientRect(), scale = e.getBoundingClientRect().width / e.offsetWidth;
          let most = 0;
          const inside = [];
          for (let y = Math.max(0, Math.floor(r.top)); y < Math.min(a.height, r.bottom); y++)
          for (let x = Math.max(0, Math.floor(r.left)); x < Math.min(a.width, r.right); x++) {
            const i = (y * a.width + x) * 4;
            const change = Math.abs(a.data[i] - b.data[i]) + Math.abs(a.data[i + 1] - b.data[i + 1]) + Math.abs(a.data[i + 2] - b.data[i + 2]);
            if (change < 24) continue;
            inside.push([change, i]);
            most = Math.max(most, change);
          }
          // Only the heart of the strokes: their edges are half background.
          const heart = inside.filter(p => p[0] > most * 0.8);
          if (heart.length < 6) continue;
          const ink = e.style.color.match(/[\d.]+/g).map(Number), at = inside.find(p => p[0] === most)[1];
          // Something bright crosses it: it lasts a moment.
          if (ink.length > 3 && ink[3] < 0.97 || [0, 1, 2].some(k => Math.abs(a.data[at + k] - ink[k]) > 28)) continue;
          const one = light(ink, 0), ratios = heart.map(([, i]) => { const two = light(b.data, i); return [(Math.max(one, two) + 0.05) / (Math.min(one, two) + 0.05), i]; }).sort((m, n) => m[0] - n[0]);
          const [ratio, low] = ratios[Math.floor(ratios.length * 0.1)], hex = d => '#' + d.map(k => k.toString(16).padStart(2, '0')).join('');
          list.push({ text: span.textContent.slice(0, 46), ratio, size: parseFloat(style.fontSize) * scale * dp, bold: +style.fontWeight >= 600, clear, ink: hex(ink.slice(0, 3)), ground: hex([...b.data.slice(low, low + 3)]) });
        }
        return list;
      }, { written, bare, Phone });
      for (const t of found) {
        // What is on its way in or out, or is not available, is not there to be read.
        if (t.clear < 0.97) continue;
        measured++;
        const asked = t.size >= Large || t.bold && t.size >= LargeBold ? 4.5 : 7;
        if (t.ratio >= asked - 0.05) continue;
        const key = path.basename(folder) + ' ' + t.text;
        if (!worst.has(key) || worst.get(key).ratio > t.ratio) worst.set(key, { ...t, asked, file });
      }
      await page.close();
    }
  }
  await browser.close();
  [...worst.values()].sort((m, n) => m.ratio / m.asked - n.ratio / n.asked).forEach(t =>
    console.log(`${t.ratio.toFixed(1)} of ${t.asked}  ${t.ink} on ${t.ground}  ${t.size.toFixed(0)} dp  ${t.file.slice(0, -5)}: "${t.text}"`));
  console.log(`${measured} texts measured, ${worst.size} below AAA`);
})();
