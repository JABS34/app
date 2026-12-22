// Draws the interface glyphs as white PNG files of 128 px, or 256 px for the large symbols of
// Reflex and Memory. Unity tints them at runtime.
// Usage: node art/icons/build_icons.js   (needs Playwright with Chromium)
const { chromium } = require('playwright');
const path = require('path');

const out = path.join(__dirname, '../../BERNEOXGame/Assets/Resources/BERNEOX/Icons');
const line = 'fill="none" stroke="#fff" stroke-width="6" stroke-linecap="round" stroke-linejoin="round"';

// 64 x 64 drawings. "cut" is the colour that becomes transparent.
const glyphs = {
  heart: '<path fill="#fff" d="M32 56C14 43 6 33 6 22 6 13 13 7 20 7c5 0 9 3 12 8 3-5 7-8 12-8 7 0 14 6 14 15 0 11-8 21-26 34z"/>',
  run: `<circle cx="41" cy="10" r="6" fill="#fff"/><path ${line} d="M18 24l12-4 9 4-8 16 11 8 1 12M31 40l-7 9H11M39 25l5 8 9 2"/>`,
  dodge: `<circle cx="37" cy="33" r="13" fill="#fff"/><path ${line} d="M37 11a22 22 0 1 1-19 11"/><path fill="#fff" d="M9 13l19 1-10 16z"/>`,
  search: `<circle cx="27" cy="27" r="17" ${line} stroke-width="7"/><path ${line} stroke-width="9" d="M41 41l14 14"/>`,
  place: '<path fill="#fff" stroke="#fff" stroke-width="4" stroke-linejoin="round" d="M6 32L32 9l26 23z"/><path fill="#fff" fill-rule="evenodd" d="M13 34h38v23H13zm14 7v16h10V41z"/>',
  fire: '<path fill="#fff" fill-rule="evenodd" d="M34 2c2 13 20 20 20 38 0 13-10 22-22 22S10 53 10 40c0-9 5-14 9-21 1 5 3 8 7 9 1-9 1-18 8-26zM32 36c-3 6-8 8-8 13a8 8 0 0 0 16 0c0-5-5-7-8-13z"/>',
  boss: `<path fill="#fff" fill-rule="evenodd" d="M17 34c0-9 6-14 15-14s15 5 15 14c0 6-2 10-5 13l-2 11H24l-2-11c-3-3-5-7-5-13zm8 0a4.500 4.500 0 1 0 .1 0zm14 0a4.500 4.500 0 1 0 .1 0z"/><path ${line} stroke-width="5" d="M21 21C12 19 8 13 8 5M10 14L3 11M43 21c9-2 13-8 13-16M54 14l7-3"/>`,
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
  // Subjects of ¿Qué prefieres?
  choice_all: '<circle cx="19" cy="19" r="12" fill="#fff"/><rect x="35" y="8" width="22" height="22" rx="5" fill="#fff"/><path fill="#fff" stroke="#fff" stroke-width="4" stroke-linejoin="round" d="M19 37l11 19H8z"/><path fill="#fff" d="M46 34l4 8 9 1-6 7 1 9-8-4-8 4 1-9-6-7 9-1z"/>',
  choice_superpoderes: '<path fill="#fff" stroke="#fff" stroke-width="3" stroke-linejoin="round" d="M38 4L12 36h16l-5 24 28-34H34z"/>',
  choice_viajes: `<circle cx="32" cy="32" r="25" ${line}/><path fill="#fff" fill-rule="evenodd" stroke="#fff" stroke-width="2" stroke-linejoin="round" d="M46 18L37 37 18 46l9-19zM32 28a4 4 0 1 0 .1 0z"/>`,
  choice_comida: '<path fill="#fff" d="M32 19c-5-4-22-5-22 14 0 13 9 26 16 26 3 0 4-1 6-1s3 1 6 1c7 0 16-13 16-26 0-19-17-18-22-14z"/><path fill="none" stroke="#fff" stroke-width="5" stroke-linecap="round" d="M32 16c0-5 2-9 6-11"/>',
  choice_imposibles: `<path ${line} stroke-width="7" d="M32 32c-5-7-10-11-16-11a11 11 0 0 0 0 22c6 0 11-4 16-11s10-11 16-11a11 11 0 0 1 0 22c-6 0-11-4-16-11z"/>`,
  choice_vida: `<path fill="#fff" d="M9 24h36v18c0 8-5 14-13 14H22C14 56 9 50 9 42z"/><path ${line} d="M46 29h4a7 7 0 0 1 0 15h-5"/><path ${line} stroke-width="5" d="M19 8c-3 4 3 5 0 9M32 8c-3 4 3 5 0 9"/>`,
  next: `<path ${line} stroke-width="8" d="M26 12l20 20-20 20"/>`,
  back: `<path ${line} stroke-width="8" d="M38 12L18 32l20 20"/>`,
  reflex_signal: '<path fill="#fff" fill-rule="evenodd" d="M32 2a30 30 0 1 0 0 60 30 30 0 0 0 0-60zm0 10a20 20 0 1 1 0 40 20 20 0 0 1 0-40z"/><circle cx="32" cy="32" r="12" fill="#fff"/>',
  reflex_triangle: '<path fill="#fff" stroke="#fff" stroke-width="7" stroke-linejoin="round" d="M32 9l25 44H7z"/>',
  reflex_cross: '<path fill="none" stroke="#fff" stroke-width="15" stroke-linecap="round" d="M14 14l36 36M50 14L14 50"/>',
  reflex_square: '<rect x="8" y="8" width="48" height="48" rx="8" fill="none" stroke="#fff" stroke-width="12"/>',
  // Drawings of Memory: fifteen outlines that can be told apart without colour.
  memory_moon: '<path fill="#fff" d="M42 6a28 28 0 1 0 17 39A24 24 0 0 1 42 6z"/>',
  memory_star: '<path fill="#fff" stroke="#fff" stroke-width="4" stroke-linejoin="round" d="M32 5l8 18 20 2-15 13 5 20-18-11-18 11 5-20L4 25l20-2z"/>',
  memory_fir: '<path fill="#fff" stroke="#fff" stroke-width="3" stroke-linejoin="round" d="M32 4l14 18h-7l13 16h-8l12 14H8l12-14h-8l13-16h-7z"/><path fill="#fff" d="M27 52h10v10H27z"/>',
  memory_mushroom: '<path fill="#fff" fill-rule="evenodd" d="M4 34C4 17 16 6 32 6s28 11 28 28c0 3-2 5-5 5H9c-3 0-5-2-5-5zm15-9a5 5 0 1 0 .1 0zm15-10a5 5 0 1 0 .1 0zm12 11a4 4 0 1 0 .1 0z"/><path fill="#fff" d="M24 42h16l3 15c0 3-2 5-5 5H26c-3 0-5-2-5-5z"/>',
  memory_flame: '<path fill="#fff" fill-rule="evenodd" d="M34 2c2 13 20 20 20 38 0 13-10 22-22 22S10 53 10 40c0-9 5-14 9-21 1 5 3 8 7 9 1-9 1-18 8-26zM32 36c-3 6-8 8-8 13a8 8 0 0 0 16 0c0-5-5-7-8-13z"/>',
  memory_key: '<path fill="#fff" fill-rule="evenodd" d="M18 16a16 16 0 1 0 15 21h7v9h9v-9h4v7h8V27H33a16 16 0 0 0-15-11zm0 10a6 6 0 1 1 0 12 6 6 0 0 1 0-12z"/>',
  memory_leaf: '<path fill="#fff" d="M58 6C30 4 8 16 8 38c0 6 2 10 4 13 6-14 16-23 30-29-13 9-22 20-27 36l6 2c1-4 2-7 4-10 24 4 36-16 33-44z"/>',
  memory_fish: '<path fill="#fff" fill-rule="evenodd" d="M4 32c8-13 18-18 29-16 7 1 12 5 16 9l12-9c-3 11-3 21 0 32l-12-9c-4 4-9 8-16 9C22 50 12 45 4 32zm15-6a4 4 0 1 0 .1 0z"/>',
  memory_cabin: '<path fill="#fff" stroke="#fff" stroke-width="4" stroke-linejoin="round" d="M4 32L32 8l28 24z"/><path fill="#fff" fill-rule="evenodd" d="M12 36h40v23H12zm15 7v16h11V43z"/><path fill="#fff" d="M44 9h8v13h-8z"/>',
  memory_cloud: '<path fill="#fff" transform="translate(3 4) scale(.88)" d="M17 52a14 14 0 0 1-1-28 18 18 0 0 1 34-3 15.500 15.500 0 0 1-2 31z"/>',
  memory_umbrella: `<path fill="#fff" d="M4 34C5 17 17 7 32 7s27 10 28 27c-3-4-8-4-11 0-4-5-12-5-17 0-5-5-13-5-17 0-3-4-8-4-11 0z"/><path ${line} d="M32 32v20c0 7 11 7 11 0"/>`,
  memory_bell: '<path fill="#fff" d="M28 7a4 4 0 0 1 8 0c10 2 15 9 15 20 0 10 2 15 7 20v3H6v-3c5-5 7-10 7-20 0-11 5-18 15-20zM24 53h16a8 8 0 0 1-16 0z"/>',
  memory_bolt: '<path fill="#fff" stroke="#fff" stroke-width="3" stroke-linejoin="round" d="M38 3L12 36h16l-5 25 28-35H34z"/>',
  memory_crown: '<path fill="#fff" stroke="#fff" stroke-width="4" stroke-linejoin="round" d="M6 16l14 13L32 9l12 20 14-13-6 31H12z"/><path fill="#fff" d="M10 52h44v7H10z"/>',
  memory_cat: '<path fill="#fff" fill-rule="evenodd" stroke="#fff" stroke-width="3" stroke-linejoin="round" d="M9 6l14 11c6-2 12-2 18 0L55 6c3 14 3 22 2 31-2 14-12 22-25 22S9 51 7 37C6 28 6 20 9 6zm12 24a5 5 0 1 0 .1 0zm22 0a5 5 0 1 0 .1 0zM27 45l5 5 5-5z"/>'
};

(async () => {
  const browser = await chromium.launch();
  const page = await browser.newPage({ viewport: { width: 128, height: 128 } });
  for (const [name, body] of Object.entries(glyphs)) {
    const size = /^(reflex|memory)_/.test(name) ? 256 : 128;
    await page.setViewportSize({ width: size, height: size });
    await page.setContent(`<body style="margin:0;background:transparent"><svg xmlns="http://www.w3.org/2000/svg" width="${size}" height="${size}" viewBox="0 0 64 64">${body}</svg>`);
    await page.screenshot({ path: path.join(out, name + '.png'), omitBackground: true });
  }
  await browser.close();
  console.log(Object.keys(glyphs).length + ' glyphs written to ' + out);
})();
