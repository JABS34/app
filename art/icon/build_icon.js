// Draws the icon of the app: a campfire that looks back. Writes the layers of Android's adaptive icon and the plain one.
// Usage: node art/icon/build_icon.js   (needs Playwright with Chromium)
const { chromium } = require('playwright');
const path = require('path');
const out = path.join(__dirname, '../../BERNEOXGame/Assets/Art/Icon');

// Everything is drawn on Android's 108 dp canvas at 4 px each. Only the circle of 66 dp in the middle is always visible.
const SIZE = 432;
const NIGHT = '#140f0b';

/** A polygon cut into facets from an inner point, each one a little lighter or darker, like the models of the game. */
function facets(points, center, colors) {
  return points.map((p, i) => {
    const q = points[(i + 1) % points.length];
    const color = colors[i % colors.length];
    return `<path d="M${p}L${q}L${center}Z" fill="${color}" stroke="${color}" stroke-width="1.2" stroke-linejoin="round"/>`;
  }).join('');
}

const outer = [[238, 66], [252, 118], [281, 160], [302, 142], [317, 208], [312, 276], [280, 330], [216, 352], [152, 330], [120, 276], [116, 214], [138, 154], [160, 192], [190, 142], [214, 108]];
const middle = [[226, 158], [250, 204], [276, 226], [282, 276], [260, 318], [216, 336], [172, 318], [150, 278], [156, 236], [184, 214], [206, 188]];
// Two slits that lean inwards.
const eyes = ['M160 238L206 262Q208 284 188 284Q164 278 160 238Z', 'M272 238L226 262Q224 284 244 284Q268 278 272 238Z'];

const flame = `<g transform="translate(216 222) scale(.86) translate(-216 -214)">
  ${facets(outer, [216, 250], ['#d0683f', '#e07a48', '#c25a34', '#d9713f', '#b9522f'])}
  ${facets(middle, [216, 262], ['#ffb13d', '#ffbf55', '#f79f34', '#ffc46b'])}
  ${eyes.map(d => `<path d="${d}" fill="${NIGHT}"/>`).join('')}
  <circle cx="192" cy="267" r="5.5" fill="#fff3d4"/><circle cx="240" cy="267" r="5.5" fill="#fff3d4"/></g>`;

const pine = (x, y, s, color) => `<g transform="translate(${x} ${y}) scale(${s})" fill="${color}">
  <path d="M0-150L34-86H16L48-36H24L64 24H-64L-24-36H-48L-16-86H-34Z"/></g>`;
const background = `
  <defs><radialGradient id="g" cx=".5" cy=".64" r=".62"><stop offset="0" stop-color="#8f4826"/><stop offset=".55" stop-color="#452717"/><stop offset="1" stop-color="${NIGHT}"/></radialGradient></defs>
  <rect width="${SIZE}" height="${SIZE}" fill="url(#g)"/>
  ${[[96, 70], [150, 36], [300, 44], [352, 96], [60, 140], [262, 88], [384, 158]].map(([x, y], i) => `<circle cx="${x}" cy="${y}" r="${i % 2 ? 2.2 : 3}" fill="#f1e8d8" opacity=".65"/>`).join('')}
  ${pine(40, 330, 1.5, '#1f1610')}${pine(398, 330, 1.6, '#1f1610')}${pine(104, 336, 1.05, '#2a1c13')}${pine(334, 338, 1.1, '#2a1c13')}
  <path d="M0 344Q216 322 432 344V432H0Z" fill="#241810"/>`;

const svg = (size, view, content, clip = '') => `<svg xmlns="http://www.w3.org/2000/svg" width="${size}" height="${size}" viewBox="${view}">${clip}${content}</svg>`;
// The plain icons show what a launcher would show of the two layers.
const crop = '72 72 288 288';
const round = '<clipPath id="r"><circle cx="216" cy="216" r="144"/></clipPath>', square = '<clipPath id="r"><rect x="72" y="72" width="288" height="288" rx="56"/></clipPath>';
const images = {
  Icon_Background: svg(SIZE, `0 0 ${SIZE} ${SIZE}`, background),
  Icon_Foreground: svg(SIZE, `0 0 ${SIZE} ${SIZE}`, flame),
  Icon_Round: svg(192, crop, `<g clip-path="url(#r)">${background}${flame}</g>`, round),
  Icon_Plain: svg(512, crop, `<g clip-path="url(#r)">${background}${flame}</g>`, square),
};

(async () => {
  const browser = await chromium.launch();
  const page = await browser.newPage({ deviceScaleFactor: 1 });
  for (const [name, image] of Object.entries(images)) {
    const size = Number(image.match(/width="(\d+)"/)[1]);
    await page.setViewportSize({ width: size, height: size });
    await page.setContent(`<style>*{margin:0}svg{display:block}</style>${image}`);
    await page.screenshot({ path: path.join(out, name + '.png'), omitBackground: true });
  }
  await browser.close();
})();
