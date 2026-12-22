// Draws the interface glyphs as white PNG files of 128 px, or 256 px for the large symbols of
// Reflex. Unity tints them at runtime.
// Usage: node art/icons/build_icons.js   (needs Playwright with Chromium)
const { chromium } = require('playwright');
const path = require('path');

const out = path.join(__dirname, '../../BERNEOXGame/Assets/Resources/BERNEOX/Icons');
const line = 'fill="none" stroke="#fff" stroke-width="6" stroke-linecap="round" stroke-linejoin="round"';

// 64 x 64 drawings. "cut" is the colour that becomes transparent.
const glyphs = {
  heart: '<path fill="#fff" d="M32 56C14 43 6 33 6 22 6 13 13 7 20 7c5 0 9 3 12 8 3-5 7-8 12-8 7 0 14 6 14 15 0 11-8 21-26 34z"/>',
  run: `<circle cx="41" cy="10" r="6" fill="#fff"/><path ${line} d="M18 24l12-4 9 4-8 16 11 8 1 12M31 40l-7 9H11M39 25l5 8 9 2"/>`,
  attack: `<path fill="#fff" d="M57 7L52 24 27 45l-8-8L40 12z"/><path ${line} d="M13 34l17 17M20 44L8 56"/>`,
  hand: '<path fill="#fff" d="M20 34V15a4 4 0 0 1 8 0v14h2V9a4 4 0 0 1 8 0v20h2V13a4 4 0 0 1 8 0v18h2v-9a4 4 0 0 1 8 0v18c0 12-8 19-19 19-9 0-14-4-18-11L10 38c-2-4 3-7 6-4z"/>',
  build: `<path fill="#fff" d="M12 10h26c8 0 13 4 15 11l-9-2v7H12z"/><path fill="#fff" d="M22 30h10v28H22z"/>`,
  pause: '<rect x="15" y="11" width="12" height="42" rx="4" fill="#fff"/><rect x="37" y="11" width="12" height="42" rx="4" fill="#fff"/>',
  backpack: `<path ${line} d="M22 16v-3a10 8 0 0 1 20 0v3"/><path fill="#fff" d="M12 30c0-9 6-15 14-15h12c8 0 14 6 14 15v6H12z"/><path fill="#fff" d="M12 41h11v5h18v-5h11v11c0 4-3 7-7 7H19c-4 0-7-3-7-7z"/>`,
  rotate: `<path ${line} d="M51 20A22 22 0 1 0 54 36"/><path fill="#fff" d="M56 7v19H37z"/>`,
  check: `<path ${line} stroke-width="9" d="M11 34l14 14 28-32"/>`,
  close: `<path ${line} stroke-width="8" d="M15 15l34 34M49 15L15 49"/>`,
  blocked: `<circle cx="32" cy="32" r="23" ${line} stroke-width="7"/><path ${line} stroke-width="7" d="M17 17l30 30"/>`,
  marker: '<path fill="#fff" d="M32 6l22 44-22-10-22 10z"/>',
  clock: `<circle cx="32" cy="32" r="24" ${line}/><path ${line} d="M32 18v15l10 7"/>`,
  moon: '<path fill="#fff" d="M40 6a27 27 0 1 0 18 38A23 23 0 0 1 40 6z"/>',
  play: '<path fill="#fff" d="M17 9c0-3 3-5 6-3l31 22c3 2 3 6 0 8L23 58c-3 2-6 0-6-3z"/>',
  trophy: `<path fill="#fff" d="M18 7h28v18c0 9-6 15-14 15s-14-6-14-15z"/><path ${line} stroke-width="5" d="M17 13H8c0 11 4 16 11 17M47 13h9c0 11-4 16-11 17"/><path fill="#fff" d="M28 38h8v9h8v10H20V47h8z"/>`,
  gear: '<path fill="#fff" fill-rule="evenodd" d="M27 5h10l2 8 5 2 7-4 7 7-4 7 2 5 8 2v10l-8 2-2 5 4 7-7 7-7-4-5 2-2 8H27l-2-8-5-2-7 4-7-7 4-7-2-5-8-2V32l8-2 2-5-4-7 7-7 7 4 5-2zM32 23a11 11 0 1 0 0 22 11 11 0 0 0 0-22z" transform="translate(3.2 2) scale(.9)"/>',
  game_zombie: `<path fill="#fff" fill-rule="evenodd" d="M12 27C12 14 20 6 32 6s20 8 20 21c0 8-2 12-6 16v10H18V43c-4-4-6-8-6-16zm10 0a5 5 0 1 0 .1 0zm20-2a7 7 0 1 0 .1 0zM25 44v4h14v-4z"/><path ${line} stroke-width="4" d="M36 6l-3 8 5 3"/>`,
  game_reflex: `<circle cx="32" cy="32" r="24" ${line}/><circle cx="32" cy="32" r="11" fill="#fff"/><path ${line} d="M32 3v10M32 51v10M3 32h10M51 32h10"/>`,
  game_memory: `<rect x="7" y="15" width="25" height="35" rx="5" fill="#fff" transform="rotate(-9 19 32)"/><rect x="33" y="13" width="24" height="35" rx="5" ${line} transform="rotate(9 45 31)"/>`,
  game_trivia: `<path ${line} stroke-width="9" d="M20 21c0-8 5-13 13-13s13 5 13 12c0 10-13 10-13 21"/><circle cx="33" cy="55" r="5.5" fill="#fff"/>`,
  game_choices: `<path ${line} d="M32 58V38L14 24M32 38l18-14"/><path fill="#fff" d="M6 10l18 3L12 30zM58 10l-18 3 12 17z"/>`,
  back: `<path ${line} stroke-width="8" d="M38 12L18 32l20 20"/>`,
  reflex_signal: '<path fill="#fff" fill-rule="evenodd" d="M32 2a30 30 0 1 0 0 60 30 30 0 0 0 0-60zm0 10a20 20 0 1 1 0 40 20 20 0 0 1 0-40z"/><circle cx="32" cy="32" r="12" fill="#fff"/>',
  reflex_triangle: '<path fill="#fff" stroke="#fff" stroke-width="7" stroke-linejoin="round" d="M32 9l25 44H7z"/>',
  reflex_cross: '<path fill="none" stroke="#fff" stroke-width="15" stroke-linecap="round" d="M14 14l36 36M50 14L14 50"/>',
  reflex_square: '<rect x="8" y="8" width="48" height="48" rx="8" fill="none" stroke="#fff" stroke-width="12"/>'
};

(async () => {
  const browser = await chromium.launch();
  const page = await browser.newPage({ viewport: { width: 128, height: 128 } });
  for (const [name, body] of Object.entries(glyphs)) {
    const size = name.startsWith('reflex_') ? 256 : 128;
    await page.setViewportSize({ width: size, height: size });
    await page.setContent(`<body style="margin:0;background:transparent"><svg xmlns="http://www.w3.org/2000/svg" width="${size}" height="${size}" viewBox="0 0 64 64">${body}</svg>`);
    await page.screenshot({ path: path.join(out, name + '.png'), omitBackground: true });
  }
  await browser.close();
  console.log(Object.keys(glyphs).length + ' glyphs written to ' + out);
})();
