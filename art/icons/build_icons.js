// Draws the interface glyphs as white PNG files of 256 px, with some layers almost clear so that they
// look like glass. Unity tints them at runtime. The coloured pictures are in build_pictures.js.
// Usage: node art/icons/build_icons.js   (needs Playwright with Chromium)
const { chromium } = require('playwright');
const path = require('path');

const out = path.join(__dirname, '../../BERNEOXGame/Assets/Resources/BERNEOX/Icons');
const line = 'fill="none" stroke="#fff" stroke-width="6" stroke-linecap="round" stroke-linejoin="round"';

// 64 x 64 drawings. "cut" is the colour that becomes transparent.
const glyphs = {
  heart: '<path fill="#fff" fill-opacity=".62" d="M32 56C14 43 6 33 6 22 6 13 13 7 20 7c5 0 9 3 12 8 3-5 7-8 12-8 7 0 14 6 14 15 0 11-8 21-26 34z"/><path fill="#fff" d="M32 56C14 43 6 33 6 22 6 13 13 7 20 7c5 0 9 3 12 8 3-5 7-8 12-8 3 0 6 1 8 3-14 2-24 14-24 28 0 7 2 13 6 17z"/>',
  run: `<circle cx="41" cy="10" r="6" fill="#fff"/><path ${line} d="M18 24l12-4 9 4-8 16 11 8 1 12M31 40l-7 9H11M39 25l5 8 9 2"/>`,
  dodge: `<circle cx="37" cy="33" r="13" fill="#fff"/><path ${line} d="M37 11a22 22 0 1 1-19 11"/><path fill="#fff" d="M9 13l19 1-10 16z"/>`,
  jump: `<circle cx="32" cy="14" r="6" fill="#fff"/><path ${line} stroke-width="6" d="M32 24v13M32 26l-11-9M32 26l11-9M32 37l-9 4 1 9M32 37l9 4-1 9"/><path ${line} stroke-width="4.500" opacity="0.55" d="M14 59h36"/><path ${line} stroke-width="4.500" d="M8 38l4-6 4 6M48 38l4-6 4 6"/>`,
  zip: `<path ${line} stroke-width="5" d="M4 9l56 13"/><circle cx="30" cy="15" r="6" fill="#fff"/><path ${line} stroke-width="5" d="M30 16v9M19 26h22"/><circle cx="30" cy="35" r="5.500" fill="#fff"/><path ${line} stroke-width="6" d="M20 27l4 14 6 3 6-3 4-14M30 44l-3 9-8 5M31 45l3 8 1 7"/>`,
  search: `<circle cx="27" cy="27" r="17" fill="#fff" fill-opacity=".32"/><circle cx="27" cy="27" r="17" ${line} stroke-width="7"/><path ${line} stroke-width="9" d="M41 41l14 14"/><path ${line} stroke-width="4" d="M18 27a9 9 0 0 1 9-9"/>`,
  place: '<path fill="#fff" stroke="#fff" stroke-width="4" stroke-linejoin="round" d="M6 32L32 9l26 23z"/><path fill="#fff" fill-opacity=".6" fill-rule="evenodd" d="M13 34h38v23H13zm14 7v16h10V41z"/>',
  goal: '<path fill="#fff" fill-rule="evenodd" d="M32 3c12 0 21 9 21 20 0 14-14 22-21 38C25 45 11 37 11 23 11 12 20 3 32 3zm0 11a9.500 9.500 0 1 0 .1 0z"/><circle cx="32" cy="23.500" r="4.500" fill="#fff" fill-opacity=".8"/>',
  talk: '<path fill="#fff" d="M12 8h40a7 7 0 0 1 7 7v23a7 7 0 0 1-7 7H31L18 57V45h-6a7 7 0 0 1-7-7V15a7 7 0 0 1 7-7z"/><path fill="#000" fill-opacity=".45" d="M16 18h32v5H16zm0 11h22v5H16z"/>',
  book: '<path fill="#fff" fill-opacity=".62" d="M6 12c9-3 18-2 25 3v40c-7-5-16-6-25-3z"/><path fill="#fff" d="M58 12c-9-3-18-2-25 3v40c7-5 16-6 25-3z"/>',
  fire: '<path fill="#fff" fill-opacity=".62" d="M34 2c2 13 20 20 20 38 0 13-10 22-22 22S10 53 10 40c0-9 5-14 9-21 1 5 3 8 7 9 1-9 1-18 8-26z"/><path fill="#fff" d="M32 32c-3 8-11 10-11 18a11 11 0 0 0 22 0c0-7-7-10-11-18z"/>',
  boss: `<path fill="#fff" fill-rule="evenodd" d="M17 34c0-9 6-14 15-14s15 5 15 14c0 6-2 10-5 13l-2 11H24l-2-11c-3-3-5-7-5-13zm8 0a4.500 4.500 0 1 0 .1 0zm14 0a4.500 4.500 0 1 0 .1 0z"/><path ${line} stroke-width="5" d="M21 21C12 19 8 13 8 5M10 14L3 11M43 21c9-2 13-8 13-16M54 14l7-3"/>`,
  attack: `<path fill="#fff" fill-opacity=".6" d="M57 7L52 24 27 45l-8-8L40 12z"/><path fill="#fff" d="M57 7L19 37l4 4 34-34z"/><path ${line} d="M13 34l17 17M20 44L8 56"/>`,
  hand: '<path fill="#fff" d="M20 34V15a4 4 0 0 1 8 0v14h2V9a4 4 0 0 1 8 0v20h2V13a4 4 0 0 1 8 0v18h2v-9a4 4 0 0 1 8 0v18c0 12-8 19-19 19-9 0-14-4-18-11L10 38c-2-4 3-7 6-4z"/>',
  build: `<path fill="#fff" d="M12 10h26c8 0 13 4 15 11l-9-2v7H12z"/><path fill="#fff" fill-opacity=".6" d="M22 30h10v28H22z"/>`,
  pause: '<rect x="15" y="11" width="12" height="42" rx="4" fill="#fff"/><rect x="37" y="11" width="12" height="42" rx="4" fill="#fff"/>',
  // The two views of Zombie Survival: through the eyes, and somebody seen from behind.
  view_eyes: `<path fill="#fff" fill-opacity=".34" d="M5 32c7-12 16-18 27-18s20 6 27 18c-7 12-16 18-27 18S12 44 5 32z"/><path ${line} d="M5 32c7-12 16-18 27-18s20 6 27 18c-7 12-16 18-27 18S12 44 5 32z"/><circle cx="32" cy="32" r="9" fill="#fff"/>`,
  view_back: `<circle cx="32" cy="21" r="9" fill="#fff"/><path fill="#fff" fill-opacity=".72" d="M16 55c0-14 6-22 16-22s16 8 16 22z"/><path ${line} stroke-width="5" d="M7 18V8h10M47 8h10v10M7 46v10M57 46v10"/>`,
  backpack: `<path ${line} d="M22 16v-3a10 8 0 0 1 20 0v3"/><path fill="#fff" fill-opacity=".6" d="M12 30c0-9 6-15 14-15h12c8 0 14 6 14 15v6H12z"/><path fill="#fff" d="M12 41h11v5h18v-5h11v11c0 4-3 7-7 7H19c-4 0-7-3-7-7z"/>`,
  rotate: `<path ${line} d="M51 20A22 22 0 1 0 54 36"/><path fill="#fff" d="M56 7v19H37z"/>`,
  check: `<path ${line} stroke-width="9" d="M11 34l14 14 28-32"/>`,
  close: `<path ${line} stroke-width="8" d="M15 15l34 34M49 15L15 49"/>`,
  blocked: `<circle cx="32" cy="32" r="23" ${line} stroke-width="7"/><path ${line} stroke-width="7" d="M17 17l30 30"/>`,
  marker: '<path fill="#fff" d="M32 6l22 44-22-10z"/><path fill="#fff" fill-opacity=".62" d="M32 6L10 50l22-10z"/>',
  clock: `<circle cx="32" cy="32" r="24" fill="#fff" fill-opacity=".28"/><circle cx="32" cy="32" r="24" ${line}/><path ${line} d="M32 18v15l10 7"/>`,
  moon: '<path fill="#fff" d="M40 6a27 27 0 1 0 18 38A23 23 0 0 1 40 6z"/><path fill="#fff" fill-opacity=".6" d="M50 8l2 6 6 2-6 2-2 6-2-6-6-2 6-2zM57 27l1.300 3.700L62 32l-3.700 1.300L57 37l-1.300-3.700L52 32l3.700-1.300z"/>',
  play: '<path fill="#fff" fill-opacity=".45" d="M9 13c0-3 3-5 6-3l28 19c3 2 3 5 0 7L15 55c-3 2-6 0-6-3z"/><path fill="#fff" d="M23 11c0-3 3-5 6-3l28 20c3 2 3 6 0 8L29 56c-3 2-6 0-6-3z"/>',
  trophy: `<path fill="#fff" d="M18 7h28v18c0 9-6 15-14 15s-14-6-14-15z"/><path ${line} stroke-width="5" stroke-opacity=".6" d="M17 13H8c0 11 4 16 11 17M47 13h9c0 11-4 16-11 17"/><path fill="#fff" fill-opacity=".6" d="M28 41h8v6h8v10H20V47h8z"/>`,
  gear: '<path fill="#fff" fill-rule="evenodd" d="M27 5h10l2 8 5 2 7-4 7 7-4 7 2 5 8 2v10l-8 2-2 5 4 7-7 7-7-4-5 2-2 8H27l-2-8-5-2-7 4-7-7 4-7-2-5-8-2V32l8-2 2-5-4-7 7-7 7 4 5-2zM32 23a11 11 0 1 0 0 22 11 11 0 0 0 0-22z" transform="translate(3.2 2) scale(.9)"/><circle cx="32" cy="32.600" r="9.600" fill="#fff" fill-opacity=".4"/>',
  game_memory: `<rect x="7" y="15" width="25" height="35" rx="5" fill="#fff" transform="rotate(-9 19 32)"/><rect x="33" y="13" width="24" height="35" rx="5" ${line} transform="rotate(9 45 31)"/>`,
  // Chess: each piece by its outline, all on the same foot.
  game_chess: `<path fill="#fff" fill-rule="evenodd" d="M20 47c0-9 9-12 9-19-4 3-8 6-12 6-5 0-8-4-6-8l10-13 1-9 7 5c14 0 22 10 22 23 0 6-2 10-2 15zm8-29a3 3 0 1 0 .1 0z"/><path fill="#fff" fill-opacity=".6" d="M13 59v-3c0-4 3-6 6-6h26c3 0 6 2 6 6v3z"/>`,
  chess_pawn: '<circle cx="32" cy="18" r="10" fill="#fff"/><path fill="#fff" d="M23 27h18v5h-4c0 6 3 10 8 15H19c5-5 8-9 8-15h-4z"/><path fill="#fff" fill-opacity=".6" d="M13 59v-3c0-4 3-6 6-6h26c3 0 6 2 6 6v3z"/>',
  chess_rook: '<path fill="#fff" d="M16 7h8v5h4V7h8v5h4V7h8v15l-5 4 2 16 3 5H16l3-5 2-16-5-4z"/><path fill="#fff" fill-opacity=".6" d="M13 59v-3c0-4 3-6 6-6h26c3 0 6 2 6 6v3z"/>',
  chess_bishop: '<circle cx="32" cy="7" r="4.500" fill="#fff"/><path fill="#fff" fill-rule="evenodd" d="M32 11c9 7 13 13 13 19 0 4-2 7-5 9l5 8H19l5-8c-3-2-5-5-5-9 0-6 4-12 13-19zm5 9l-7 10 4 2.500 5.500-9z"/><path fill="#fff" fill-opacity=".6" d="M13 59v-3c0-4 3-6 6-6h26c3 0 6 2 6 6v3z"/>',
  chess_queen: '<g fill="#fff"><circle cx="9" cy="15" r="4"/><circle cx="24" cy="9" r="4"/><circle cx="40" cy="9" r="4"/><circle cx="55" cy="15" r="4"/><path d="M10 18l10 10 4-17 8 15 8-15 4 17 10-10-7 23 2 6H15l2-6z"/></g><path fill="#fff" fill-opacity=".6" d="M13 59v-3c0-4 3-6 6-6h26c3 0 6 2 6 6v3z"/>',
  chess_king: '<path fill="#fff" d="M29 2h6v5h6v6h-6v6h-6v-6h-6V7h6z"/><path fill="#fff" d="M32 22c14-6 24 2 21 12-2 6-8 8-9 13H20c-1-5-7-7-9-13-3-10 7-18 21-12z"/><path fill="#fff" fill-opacity=".6" d="M13 59v-3c0-4 3-6 6-6h26c3 0 6 2 6 6v3z"/>',
  hint: `<path fill="#fff" fill-opacity=".6" d="M32 5a19 19 0 0 0-11 34c3 2 4 5 4 8h14c0-3 1-6 4-8A19 19 0 0 0 32 5z"/><path fill="#fff" d="M25 50h14v4a5 5 0 0 1-5 5h-4a5 5 0 0 1-5-5z"/><path ${line} stroke-width="4" d="M22 24a10 10 0 0 1 10-10"/>`,
  undo: `<path ${line} stroke-width="7" d="M16 21h22a15 15 0 0 1 0 30H20"/><path fill="#fff" d="M22 6v30L4 21z"/>`,
  next: `<path ${line} stroke-width="8" d="M26 12l20 20-20 20"/>`,
  back: `<path ${line} stroke-width="8" d="M38 12L18 32l20 20"/>`,
  game_piano: `<rect x="6" y="10" width="52" height="44" rx="7" ${line} stroke-width="5"/><path fill="#fff" fill-opacity=".5" d="M9 34h46v13a4 4 0 0 1-4 4H13a4 4 0 0 1-4-4z"/><path fill="#fff" d="M17 12h8v24a2 2 0 0 1-2 2h-4a2 2 0 0 1-2-2zM28 12h8v24a2 2 0 0 1-2 2h-4a2 2 0 0 1-2-2zM39 12h8v24a2 2 0 0 1-2 2h-4a2 2 0 0 1-2-2z"/>`,
  piano_note: '<path fill="#fff" fill-opacity=".6" d="M24 10l30-6v12l-30 6z"/><path fill="#fff" d="M24 14h5v34h-5zM49 9h5v32h-5z"/><ellipse cx="19" cy="49" rx="10.500" ry="8" fill="#fff" transform="rotate(-18 19 49)"/><ellipse cx="44" cy="42" rx="10.500" ry="8" fill="#fff" transform="rotate(-18 44 42)"/>',
  lock: `<path ${line} stroke-width="7" d="M20 29v-8a12 12 0 0 1 24 0v8"/><path fill="#fff" fill-opacity=".62" d="M12 28h40v24a7 7 0 0 1-7 7H19a7 7 0 0 1-7-7z"/><path fill="#fff" d="M32 36a5 5 0 0 1 3 9v6h-6v-6a5 5 0 0 1 3-9z"/>`,
  // Who gives up lowers it.
  flag: `<path fill="#fff" d="M18 9c9-6 17 4 32-1v26c-15 5-23-5-32 1z"/><path ${line} stroke-width="7" d="M14 7v50"/>`,
  // To play with somebody: one behind the other, and a signal in the air.
  friends: `<g fill="#fff" fill-opacity=".62"><circle cx="43" cy="21" r="9"/><path d="M40 35c12-2 21 6 21 21H46c0-9-2-15-6-21z"/></g><circle cx="23" cy="19" r="11" fill="#fff"/><path fill="#fff" d="M3 57c0-15 8-23 20-23s20 8 20 23z"/>`,
  wifi: `<path ${line} stroke-width="7" stroke-opacity=".55" d="M6 25a38 38 0 0 1 52 0"/><path ${line} stroke-width="7" d="M16 37a23 23 0 0 1 32 0"/><circle cx="32" cy="50" r="6" fill="#fff"/>`,
  // Drawings of Memory: fifteen outlines that can be told apart without colour.
  memory_moon: '<path fill="#fff" d="M42 6a28 28 0 1 0 17 39A24 24 0 0 1 42 6z"/>',
  memory_star: '<path fill="#fff" stroke="#fff" stroke-width="4" stroke-linejoin="round" d="M32 5l8 18 20 2-15 13 5 20-18-11-18 11 5-20L4 25l20-2z"/>',
  memory_mushroom: '<path fill="#fff" fill-rule="evenodd" d="M4 34C4 17 16 6 32 6s28 11 28 28c0 3-2 5-5 5H9c-3 0-5-2-5-5zm15-9a5 5 0 1 0 .1 0zm15-10a5 5 0 1 0 .1 0zm12 11a4 4 0 1 0 .1 0z"/><path fill="#fff" d="M24 42h16l3 15c0 3-2 5-5 5H26c-3 0-5-2-5-5z"/>',
  memory_leaf: '<path fill="#fff" d="M58 6C30 4 8 16 8 38c0 6 2 10 4 13 6-14 16-23 30-29-13 9-22 20-27 36l6 2c1-4 2-7 4-10 24 4 36-16 33-44z"/>',
  memory_cabin: '<path fill="#fff" stroke="#fff" stroke-width="4" stroke-linejoin="round" d="M4 32L32 8l28 24z"/><path fill="#fff" fill-rule="evenodd" d="M12 36h40v23H12zm15 7v16h11V43z"/><path fill="#fff" d="M44 9h8v13h-8z"/>',
  memory_bolt: '<path fill="#fff" stroke="#fff" stroke-width="3" stroke-linejoin="round" d="M38 3L12 36h16l-5 25 28-35H34z"/>',
  memory_crown: '<path fill="#fff" stroke="#fff" stroke-width="4" stroke-linejoin="round" d="M6 16l14 13L32 9l12 20 14-13-6 31H12z"/><path fill="#fff" d="M10 52h44v7H10z"/>',
};

(async () => {
  const browser = await chromium.launch();
  const page = await browser.newPage({ viewport: { width: 128, height: 128 } });
  for (const [name, body] of Object.entries(glyphs)) {
    const size = 256;
    await page.setViewportSize({ width: size, height: size });
    await page.setContent(`<body style="margin:0;background:transparent"><svg xmlns="http://www.w3.org/2000/svg" width="${size}" height="${size}" viewBox="0 0 64 64">${body}</svg>`);
    await page.screenshot({ path: path.join(out, name + '.png'), omitBackground: true });
  }
  await browser.close();
  console.log(Object.keys(glyphs).length + ' glyphs written to ' + out);
})();
