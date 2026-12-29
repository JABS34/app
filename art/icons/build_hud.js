// Draws the controls of Zombie Survival: discs, plates, rims, the movement pad, the frame of the small
// map and its signs. What is grey takes its colour in the game; bronze and light are painted here.
// Usage: node art/icons/build_hud.js [name…]   (needs Playwright with Chromium)
const { chromium } = require('playwright');
const path = require('path');

const out = path.join(__dirname, '../../BERNEOXGame/Assets/Resources/BERNEOX/Icons');
const circle = (r, more, x = 128, y = 128) => `<circle cx="${x}" cy="${y}" r="${r}" ${more}/>`;
const point = (angle, r) => [128 + Math.sin(angle * Math.PI / 180) * r, 128 - Math.cos(angle * Math.PI / 180) * r].map(n => n.toFixed(2)).join(' ');
const arc = (from, to, r) => `M${point(from, r)}A${r} ${r} 0 ${to - from > 180 ? 1 : 0} 1 ${point(to, r)}`;
const box = (inset, r, more, down = 0) => `<rect x="${inset}" y="${inset + down}" width="${256 - inset * 2}" height="${256 - inset * 2}" rx="${r}" ${more}/>`;

const defs = `<defs>
  <linearGradient id="bronze" x1=".25" y1="0" x2=".7" y2="1"><stop offset="0" stop-color="#f0cfa0"/><stop offset=".22" stop-color="#b98d5f"/><stop offset=".55" stop-color="#74543a"/><stop offset=".82" stop-color="#4a3424"/><stop offset="1" stop-color="#8a6849"/></linearGradient>
  <linearGradient id="bronzeIn" x1=".3" y1="0" x2=".6" y2="1"><stop offset="0" stop-color="#3a281b"/><stop offset=".6" stop-color="#6b4e36"/><stop offset="1" stop-color="#d7ae7d"/></linearGradient>
  <radialGradient id="dome" cx=".5" cy=".2" r=".86"><stop offset="0" stop-color="#fff"/><stop offset=".42" stop-color="#d9d9d9"/><stop offset=".8" stop-color="#9c9c9c"/><stop offset="1" stop-color="#7a7a7a"/></radialGradient>
  <linearGradient id="slab" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#f4f4f4"/><stop offset=".5" stop-color="#cfcfcf"/><stop offset="1" stop-color="#a2a2a2"/></linearGradient>
  <linearGradient id="gloss" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#fff" stop-opacity=".85"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></linearGradient>
  <linearGradient id="edge" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#fff"/><stop offset=".5" stop-color="#fff" stop-opacity=".28"/><stop offset="1" stop-color="#fff" stop-opacity=".12"/></linearGradient>
  <radialGradient id="glass" cx=".5" cy=".42" r=".6"><stop offset="0" stop-color="#2a2019" stop-opacity=".34"/><stop offset=".62" stop-color="#1b140f" stop-opacity=".52"/><stop offset="1" stop-color="#0d0907" stop-opacity=".78"/></radialGradient>
  <radialGradient id="cap" cx=".42" cy=".22" r=".9"><stop offset="0" stop-color="#fff6e2"/><stop offset=".4" stop-color="#e6d0a8"/><stop offset=".78" stop-color="#b08f64"/><stop offset="1" stop-color="#7d6142"/></radialGradient>
  <linearGradient id="dish" x1=".3" y1="0" x2=".65" y2="1"><stop offset="0" stop-color="#a88a62"/><stop offset=".5" stop-color="#d8c096"/><stop offset="1" stop-color="#fbeccd"/></linearGradient>
  <radialGradient id="shade"><stop offset=".7" stop-color="#000" stop-opacity="0"/><stop offset=".9" stop-color="#000" stop-opacity=".26"/><stop offset="1" stop-color="#000" stop-opacity=".62"/></radialGradient>
  <radialGradient id="view" gradientUnits="userSpaceOnUse" cx="128" cy="236" r="220"><stop offset="0" stop-color="#ffe2a6" stop-opacity=".78"/><stop offset=".5" stop-color="#ffd58a" stop-opacity=".3"/><stop offset="1" stop-color="#ffcf80" stop-opacity="0"/></radialGradient>
  <filter id="soft3" filterUnits="userSpaceOnUse" x="-20" y="-20" width="296" height="296"><feGaussianBlur stdDeviation="3"/></filter>
  <filter id="soft6" filterUnits="userSpaceOnUse" x="-20" y="-20" width="296" height="296"><feGaussianBlur stdDeviation="6"/></filter>
</defs>`;

/** A round frame of bronze: outer edge, bevel and inner edge. */
const rim = (r, width) => `
  ${circle(r, `fill="none" stroke="#1c120b" stroke-opacity=".9" stroke-width="${width + 5}"`)}
  ${circle(r, `fill="none" stroke="url(#bronze)" stroke-width="${width}"`)}
  ${circle(r - width * 0.32, `fill="none" stroke="url(#bronzeIn)" stroke-width="${width * 0.36}"`)}
  <path d="${arc(-62, 34, r + width * 0.27)}" fill="none" stroke="#fff3d6" stroke-opacity=".75" stroke-width="${width * 0.16}" stroke-linecap="round"/>`;
const rivets = (r, size) => [45, 135, 225, 315].map(a => { const [x, y] = point(a, r).split(' ').map(Number); return circle(size * 1.35, 'fill="#23170f"', x, y) + circle(size, 'fill="url(#bronze)"', x, y) + circle(size * 0.4, 'fill="#fff0cf" fill-opacity=".8"', x - size * 0.25, y - size * 0.3); }).join('');
const chevron = a => `<path transform="rotate(${a} 128 128)" d="M116 36l12-11 12 11" fill="none" stroke="#f1e8d8" stroke-opacity=".72" stroke-width="6.5" stroke-linecap="round" stroke-linejoin="round"/>`;

const drawings = {
  // ---- Round controls ------------------------------------------------------------------------------
  hud_disc: [256, `${circle(114, 'fill="#000" fill-opacity=".5" filter="url(#soft6)"', 128, 134)}
    ${circle(114, 'fill="url(#dome)"')}
    <path d="${arc(-72, 72, 98)}Q128 128 ${point(-72, 98)}" fill="url(#gloss)" fill-opacity=".34"/>
    <path d="${arc(120, 240, 104)}" fill="none" stroke="#fff" stroke-opacity=".3" stroke-width="5" stroke-linecap="round" filter="url(#soft3)"/>`],
  hud_rim: [256, rim(114, 13)],
  hud_gauge: [256, circle(114, 'fill="none" stroke="#fff" stroke-width="10"') + circle(110.5, 'fill="none" stroke="#000" stroke-opacity=".22" stroke-width="3"')],
  hud_pad: [512, `${circle(116, 'fill="#000" fill-opacity=".4" filter="url(#soft6)"', 128, 131)}
    ${circle(116, 'fill="url(#glass)"')}
    ${circle(74, 'fill="#000" fill-opacity=".2"')}${circle(74, 'fill="none" stroke="#f1e8d8" stroke-opacity=".2" stroke-width="1.6"')}
    ${[0, 90, 180, 270].map(chevron).join('')}
    ${[30, 60, 120, 150, 210, 240, 300, 330].map(a => `<path d="M${point(a, 95)}L${point(a, 101)}" stroke="#f1e8d8" stroke-opacity=".34" stroke-width="2.6" stroke-linecap="round"/>`).join('')}
    ${rim(116, 9)}${rivets(116, 5.5)}`],
  hud_heading: [512, `<path d="${arc(-27, 27, 101)}" fill="none" stroke="#ffb347" stroke-width="13" stroke-opacity=".6" stroke-linecap="round" filter="url(#soft6)"/>
    <path d="${arc(-22, 22, 101)}" fill="none" stroke="#ffe3ad" stroke-width="5.5" stroke-linecap="round"/>`],
  hud_knob: [256, `${circle(100, 'fill="#000" fill-opacity=".55" filter="url(#soft6)"', 128, 139)}
    ${circle(104, 'fill="#2a1c12"')}${circle(101, 'fill="url(#cap)"')}
    <path d="${arc(-66, 40, 92)}" fill="none" stroke="#fff" stroke-opacity=".85" stroke-width="5" stroke-linecap="round" filter="url(#soft3)"/>
    ${circle(66, 'fill="#5d4429" fill-opacity=".55"', 128, 126)}${circle(64, 'fill="url(#dish)"', 128, 129)}
    ${[46, 30].map(r => circle(r, 'fill="none" stroke="#8a6a44" stroke-opacity=".45" stroke-width="3"', 128, 129) + circle(r, 'fill="none" stroke="#fff6e0" stroke-opacity=".6" stroke-width="1.6"', 128, 131.5)).join('')}
    ${circle(9, 'fill="#d0683f"', 128, 129)}${circle(9, 'fill="none" stroke="#7d3517" stroke-width="2.5"', 128, 129)}${circle(3, 'fill="#ffe2bd"', 125, 126)}`],
  // ---- Square controls, cut in nine parts by the game ------------------------------------------------
  hud_plate: [256, `${box(12, 58, 'fill="#000" fill-opacity=".5" filter="url(#soft6)"', 5)}
    ${box(10, 58, 'fill="#0d0805" fill-opacity=".85"')}${box(14, 54, 'fill="url(#slab)"')}
    ${box(17, 51, 'fill="none" stroke="url(#edge)" stroke-width="6"')}`],
  hud_edge: [256, `${box(16, 53, 'fill="none" stroke="#ffb347" stroke-opacity=".75" stroke-width="13" filter="url(#soft6)"')}
    ${box(15, 54, 'fill="none" stroke="#ffd48c" stroke-width="8"')}`],
  // ---- The small map ---------------------------------------------------------------------------------
  hud_map: [512, `${box(18, 22, 'fill="none" stroke="#000" stroke-opacity=".42" stroke-width="18" filter="url(#soft6)"')}
    ${box(11, 27, 'fill="none" stroke="#1c120b" stroke-opacity=".9" stroke-width="16"')}
    ${box(11, 27, 'fill="none" stroke="url(#bronze)" stroke-width="11.5"')}
    ${box(14.6, 24, 'fill="none" stroke="url(#bronzeIn)" stroke-width="4.2"')}
    <path d="M40 8H168" fill="none" stroke="#fff3d6" stroke-opacity=".75" stroke-width="2" stroke-linecap="round"/>
    ${[[17, 17], [239, 17], [17, 239], [239, 239]].map(([x, y]) => circle(8, 'fill="#23170f"', x, y) + circle(6, 'fill="url(#bronze)"', x, y) + circle(2.4, 'fill="#fff0cf" fill-opacity=".8"', x - 1.5, y - 1.8)).join('')}`],
  hud_north: [128, `<path d="M128 26l58 112-58-28-58 28z" transform="translate(0 8)" fill="#000" fill-opacity=".5" filter="url(#soft6)"/>
    <path d="M128 26l58 112-58-28-58 28z" fill="#ffc46b" stroke="#2a1a0e" stroke-width="13" stroke-linejoin="round"/><path d="M128 26l58 112-58-28z" fill="#d0683f"/>`],
  hud_view: [256, '<path d="M128 236L30 40Q128 -14 226 40z" fill="url(#view)"/>'],
  hud_me: [128, `<path d="M128 30l78 176-78-40-78 40z" transform="translate(0 9)" fill="#000" fill-opacity=".55" filter="url(#soft6)"/>
    <path d="M128 30l78 176-78-40-78 40z" fill="#fffaf0" stroke="#1c120b" stroke-width="20" stroke-linejoin="round" paint-order="stroke"/><path d="M128 30l78 176-78-40z" fill="#e2cfa8"/>`],
  hud_foe: [64, `${circle(104, 'fill="#f2555a" fill-opacity=".35"')}${circle(74, 'fill="#2a0c0d"')}${circle(56, 'fill="#f2555a"')}${circle(20, 'fill="#ffc9c0"', 108, 106)}`]
};

(async () => {
  const wanted = process.argv.slice(2);
  const browser = await chromium.launch();
  let count = 0;
  for (const [name, [size, body]] of Object.entries(drawings)) {
    if (wanted.length && !wanted.includes(name)) continue;
    const page = await browser.newPage({ viewport: { width: size, height: size } });
    await page.setContent(`<body style="margin:0;background:transparent"><svg xmlns="http://www.w3.org/2000/svg" width="${size}" height="${size}" viewBox="0 0 256 256" style="display:block">${defs}${body}</svg></body>`);
    await page.screenshot({ path: path.join(out, name + '.png'), omitBackground: true });
    await page.close();
    count++;
  }
  await browser.close();
  console.log(count + ' drawings written to ' + out);
})();
