// Turns the exported frames into pictures and checks their layout.
// Usage: node shots.js <folder> [frame…]       Uses <frame>.view.png, made by view.py, as the background when it exists.
const { chromium } = require('playwright');
const fs = require('fs');
const path = require('path');

const folder = path.resolve(process.argv[2]), only = process.argv.slice(3);
(async () => {
  const browser = await chromium.launch({ args: ['--allow-file-access-from-files'] });
  let faults = 0;
  for (const file of fs.readdirSync(folder).filter(f => f.endsWith('.html') && (!only.length || only.includes(f.slice(0, -5)))).sort()) {
    const name = file.slice(0, -5);
    const page = await browser.newPage();
    await page.goto('file://' + path.join(folder, file));
    const box = await page.locator('#screen').boundingBox();
    await page.setViewportSize({ width: Math.round(box.width), height: Math.round(box.height) });
    if (fs.existsSync(path.join(folder, name + '.view.png')))
      await page.evaluate(url => { document.getElementById('screen').style.backgroundImage = `url(${url})`; }, name + '.view.png');
    await page.evaluate(() => document.fonts.ready);
    const found = await page.evaluate(() => {
      const list = [], screen = document.getElementById('screen').getBoundingClientRect();
      const visible = e => { for (let n = e; n && n.id !== 'screen'; n = n.parentElement) if (+getComputedStyle(n).opacity < 0.05) return false; return true; };
      for (const e of document.querySelectorAll('.t')) {
        const span = e.firstElementChild, a = e.getBoundingClientRect(), b = span.getBoundingClientRect();
        if (!span.textContent || !visible(e)) continue;
        const scale = a.width / e.offsetWidth;
        if (b.width > a.width + 2 || b.height > a.height + 8 * scale) list.push(`text does not fit: "${span.textContent}" needs ${Math.round(b.width / scale)}x${Math.round(b.height / scale)} of ${e.offsetWidth}x${e.offsetHeight}`);
        const clipped = e.closest('[style*="overflow:hidden"]');
        if (!clipped && (b.left < screen.left - 1 || b.right > screen.right + 1 || b.top < screen.top - 1 || b.bottom > screen.bottom + 1)) list.push(`text leaves the screen: "${span.textContent}"`);
      }
      // 48 dp on a phone 411 dp tall in landscape (or wide in portrait).
      const short = Math.min(screen.width, screen.height);
      for (const e of document.querySelectorAll('[data-touch]')) {
        const r = e.getBoundingClientRect();
        if (visible(e) && Math.min(r.width, r.height) / short * 411 < 40) list.push(`small target: ${e.title} ${Math.round(Math.min(r.width, r.height) / short * 411)} dp`);
      }
      return [...new Set(list)];
    });
    faults += found.length;
    found.forEach(f => console.log(name + ': ' + f));
    await page.screenshot({ path: path.join(folder, name + '.png') });
    await page.close();
  }
  await browser.close();
  console.log(faults + ' layout faults');
})();
