// Draws the logo of BERNEOX, a B struck by lightning, from the storyboard of its owner (storyboard.png).
// Every piece is a layer of its own, so that the opening can draw them, split them and light them up.
// Usage: node art/logo/build_logo.js   (needs Playwright with Chromium)
const { chromium } = require('playwright');
const fs = require('fs');
const path = require('path');
const assets = path.join(__dirname, '../../BERNEOXGame/Assets');
const layers = path.join(assets, 'Resources/BERNEOX/Logo'), icons = path.join(assets, 'Art/Icon');

// ---- The shapes, on a canvas of 1152 x 1536 -------------------------------------------------------
const CANVAS = '-10 0 1152 1536';
const upperOuter = 'M178 122Q178 88 212 88H735C913 88 1058 236 1058 418C1058 535 1015 632 962 690';
const lowerOuter = 'C1048 742 1103 855 1103 972C1103 1185 940 1352 735 1352';
const upperHole = 'H690C765 590 825 533 825 462C825 392 765 335 690 335H335C240 335 178 250 178 122Z';
const lowerHole = 'H730C808 1112 872 1048 872 970C872 893 808 830 730 830';
const shapes = {
  body: `${upperOuter}${lowerOuter}H262L425 1112${lowerHole}H415L466 616Q472 590 496 590${upperHole}`,
  whole: `${upperOuter}${lowerOuter}H318C180 1352 92 1240 92 1112L204 436Q210 402 242 402H424Q454 402 449 430L427 590${upperHole}M370 830L322 1090Q318 1112 340 1112${lowerHole}Z`,
  shard: 'M206 436Q212 402 244 402H406L135 790Z',
  bolt: 'M446 462L329 888H521L97 1452L221 1048H44Z',
};

// ---- Glass ----------------------------------------------------------------------------------------
const ramp = (id, x1, y1, x2, y2, stops) => `<linearGradient id="${id}" gradientUnits="userSpaceOnUse" x1="${x1}" y1="${y1}" x2="${x2}" y2="${y2}">${stops.map(([at, color, alpha = 1]) => `<stop offset="${at}" stop-color="${color}" stop-opacity="${alpha}"/>`).join('')}</linearGradient>`;
const defs = `<defs>
  ${ramp('rim', 200, 88, 700, 1380, [[0, '#f2b6ff'], [.3, '#e3a2ff'], [.5, '#a98bff'], [.72, '#9a80ff'], [.93, '#c98cff'], [1, '#ec9cff']])}
  ${ramp('rimCool', 200, 335, 860, 1130, [[0, '#a488ff'], [.5, '#b08cff'], [1, '#927cf6']])}
  ${ramp('topBand', 200, 110, 1040, 620, [[0, '#8671e6'], [.35, '#a686ef'], [.62, '#cfa6f5'], [.8, '#a862e2'], [1, '#7a36c6']])}
  ${ramp('topInner', 200, 260, 900, 640, [[0, '#a02fc2'], [.12, '#8a30c8'], [.45, '#7631c9'], [.7, '#8b48dc'], [1, '#8f5ce2']])}
  ${ramp('waist', 440, 590, 900, 720, [[0, '#8a66e6'], [.6, '#9163e3'], [1, '#8a45d6']])}
  ${ramp('lowInner', 440, 720, 900, 1230, [[0, '#6c2eb6'], [.4, '#6a2cb4'], [.7, '#5f2fb6'], [1, '#5a2fb8']])}
  ${ramp('lowBand', 1040, 700, 300, 1340, [[0, '#8a46d2'], [.22, '#8c3bcc'], [.42, '#a53ad0'], [.62, '#9440cf'], [.85, '#6032b8'], [1, '#4b30ac']])}
  ${ramp('gloss', 990, 740, 1040, 990, [[0, '#d9a8ff', .15], [.45, '#cf9bff', .55], [1, '#d58eff', .85]])}
  ${ramp('stem', 300, 402, 150, 1300, [[0, '#9478ea'], [.35, '#8b5fe0'], [.6, '#6b3cc6'], [1, '#4c30ae']])}
  ${ramp('away', 440, 0, 610, 0, [[0, '#fff'], [1, '#000']])}
  ${ramp('stemLight', 240, 402, 200, 830, [[0, '#a48af0', .9], [1, '#a98bf0', .55]])}
  ${ramp('boltLight', 400, 480, 60, 1040, [[0, '#dcc0ff'], [.5, '#c79dff'], [1, '#d3a9ff']])}
  ${ramp('boltDark', 420, 560, 230, 1000, [[0, '#a86df0'], [.55, '#b14be6'], [1, '#b85ae8']])}
  ${ramp('boltTail', 500, 900, 110, 1430, [[0, '#d982f6'], [.35, '#a944e4'], [.7, '#9a63ee'], [1, '#9f8cff']])}
  ${ramp('edge', 440, 460, 100, 1450, [[0, '#f0a8ff'], [.45, '#ffb4ff'], [.75, '#e79cff'], [1, '#a48cff']])}
  <filter id="soft" x="-20%" y="-20%" width="140%" height="140%"><feGaussianBlur stdDeviation="16"/></filter>
  <filter id="fine" x="-20%" y="-20%" width="140%" height="140%"><feGaussianBlur stdDeviation="5"/></filter>
  ${Object.entries(shapes).map(([k, d]) => `<clipPath id="in-${k}"><path clip-rule="evenodd" d="${d}"/></clipPath>`).join('')}
</defs>`;

const upperLine = 'M176 60C205 180 262 214 334 214H690C828 214 920 325 920 462C920 600 830 710 700 710H200';
const lowerLine = 'M60 710H735C865 710 965 825 965 970C965 1115 860 1230 735 1230H60';
/** The two bowls: a pale outer slope, a deep inner one, and the light that runs along the ridge between them. */
const bowls = `
  <path fill="url(#topBand)" d="M150 60H1130V712H700Z"/>
  <path fill="url(#topInner)" d="${upperLine}V590H120V60Z"/>
  <path fill="url(#waist)" d="M60 575H690C790 575 850 520 880 440L930 480C920 600 830 712 700 712H60Z"/>
  <path fill="url(#lowBand)" d="M700 708C820 690 900 700 960 660L1160 760V1400H60V708Z"/>
  <path fill="url(#lowInner)" d="${lowerLine}Z"/>
  <path fill="url(#gloss)" d="M905 700C985 742 1062 850 1050 1000L962 962C960 850 940 770 860 700Z"/>
  <path fill="#ffd9ff" opacity=".5" filter="url(#soft)" d="M800 130C930 160 1010 270 1012 400C960 290 880 190 780 170Z"/>
  <path fill="#f05ae0" opacity=".55" filter="url(#soft)" d="M700 1300C850 1310 1000 1200 1050 1090C1020 1230 900 1340 740 1350Z"/>
  <path fill="#ff6be8" opacity=".5" filter="url(#soft)" d="M230 240Q290 300 420 306L520 300Q330 290 230 240Z"/>
  <g fill="none" stroke-linecap="round"><path stroke="#ffb2ff" stroke-width="6" opacity=".8" d="M700 214C828 214 920 325 920 462"/>
  <path stroke="#ffc0ff" stroke-width="7" opacity=".85" d="M962 742C1030 800 1052 880 1048 985"/>
  <path stroke="#f6a6ff" stroke-width="7" opacity=".85" d="M960 1040C930 1150 840 1228 742 1230"/></g>`;
const stem = `<mask id="fade"><rect x="-50" width="1300" height="1500" fill="url(#away)"/></mask><g mask="url(#fade)">
  <path fill="url(#stem)" d="M60 380H470L330 1112H735V1400H60Z"/><path fill="url(#lowBand)" opacity=".75" d="M260 1230H740V1400H200Z"/>
  <path fill="url(#stemLight)" d="M190 380H330L300 712C240 730 190 770 160 860L110 900Z"/>
  <path fill="#5b2bb0" opacity=".45" d="M330 500Q350 440 425 420L395 712H305ZM300 712H470V840H372L322 1112H740V1230H340C250 1230 225 1160 238 1080Z"/></g>`;

/** What is inside a shape, and its rim, which stays within the outline. */
const glass = (key, inside, rims) => `<g clip-path="url(#in-${key})">${inside}
  ${rims.map(([color, wide, extra = '']) => `<path fill="none" stroke="${color}" stroke-width="${wide}" ${extra} d="${shapes[key]}"/>`).join('')}</g>`;
const rims = [['#2b0f66', 66, 'opacity=".35" filter="url(#fine)"'], ['url(#rim)', 52], ['#fff', 10, 'opacity=".35" filter="url(#fine)"']];
const parts = {
  body: glass('body', bowls, rims),
  whole: glass('whole', bowls + stem, rims),
  shard: glass('shard', `<path fill="url(#stemLight)" d="${shapes.shard}"/><path fill="#8f3fd8" d="M420 390L180 640L120 800Z"/><path fill="#b48cf2" d="M236 420H330L225 600Z"/>`, [['url(#rim)', 46]]),
  bolt: glass('bolt', `<path fill="url(#boltLight)" d="M446 462L40 1060L216 960Z"/><path fill="url(#boltDark)" d="M446 462L216 960L340 966L329 888Z"/>
    <path fill="#e08cf8" d="M329 880H530L340 966L216 960Z"/><path fill="#a443dc" d="M216 960L340 966L230 1060H40Z"/><path fill="url(#boltTail)" d="M530 880L340 966L215 1330L97 1452Z"/>
    <path fill="#b35cf0" d="M340 966L221 1048L97 1452L215 1330Z"/>`, [['url(#edge)', 40]]),
};

// ---- Lightning ------------------------------------------------------------------------------------
/** A branch that breaks at random between two points, always the same for a seed. */
function crack(seed, x0, y0, x1, y1, rough) {
  let s = seed;
  const next = () => (s = (s * 16807) % 2147483647) / 2147483647 - .5;
  let points = [[x0, y0], [x1, y1]];
  for (let step = 0, wide = rough; step < 5; step++, wide *= .55)
    points = points.flatMap((p, i) => i ? [[(points[i - 1][0] + p[0]) / 2 + next() * wide, (points[i - 1][1] + p[1]) / 2 + next() * wide], p] : [p]);
  return points;
}
function lightning(seed) {
  const lines = [];
  for (let i = 0; i < 6; i++) {
    const turn = (i / 6 + seed * .07) * Math.PI * 2, far = 170 + (i * 53 + seed * 31) % 70;
    const main = crack(seed * 97 + i * 13 + 5, 256 + Math.cos(turn) * 24, 256 + Math.sin(turn) * 24, 256 + Math.cos(turn) * far, 256 + Math.sin(turn) * far, 74);
    lines.push([main, 5.5]);
    const from = main[14 + i], side = turn + (i % 2 ? .7 : -.7);
    lines.push([crack(seed * 41 + i * 7 + 3, from[0], from[1], from[0] + Math.cos(side) * 66, from[1] + Math.sin(side) * 66, 30), 3]);
  }
  const draw = (color, more, extra) => lines.map(([p, w]) => `<path fill="none" stroke="${color}" stroke-width="${w * more}" stroke-linejoin="round" stroke-linecap="round" ${extra} d="M${p.map(q => q.map(v => v.toFixed(1))).join('L')}"/>`).join('');
  return `<filter id="b" x="-20%" y="-20%" width="140%" height="140%"><feGaussianBlur stdDeviation="7"/></filter><g filter="url(#b)">${draw('#c05cff', 3.4, 'opacity=".8"')}</g>${draw('#ffd6ff', 1, '')}${draw('#ffffff', .45, '')}`;
}

// ---- Icon of the app ------------------------------------------------------------------------------
const NIGHT = '#120d24';
// Android's 108 dp canvas at 4 px each. Only the circle of 66 dp in the middle is always visible.
const iconGround = `<defs><radialGradient id="g" cx=".5" cy=".48" r=".62"><stop offset="0" stop-color="#4b2590"/><stop offset=".5" stop-color="#2a1657"/><stop offset="1" stop-color="${NIGHT}"/></radialGradient></defs>
  <rect width="432" height="432" fill="url(#g)"/>${[[96, 110], [330, 92], [350, 300], [110, 330], [290, 356], [80, 220], [356, 200]].map(([x, y], i) => `<circle cx="${x}" cy="${y}" r="${i % 2 ? 2.4 : 3.4}" fill="#b27cff" opacity=".7"/>`).join('')}`;
const emblem = `${defs}<g filter="url(#soft)" opacity=".85"><path fill="#a63cff" fill-rule="evenodd" d="${shapes.body}${shapes.shard}${shapes.bolt}"/></g>${parts.body}${parts.shard}${parts.bolt}`;
const iconMark = `<svg x="122" y="102" width="176" height="228" viewBox="20 50 1110 1440" overflow="visible">${emblem}</svg>`;

const svg = (w, h, view, content) => `<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}" viewBox="${view}">${content}</svg>`;
const crop = '72 72 288 288';
const cut = shape => `<clipPath id="cut">${shape}</clipPath><g clip-path="url(#cut)">${iconGround}${iconMark}</g>`;
const google = '<path fill="#EA4335" d="M24 9.500c3.540 0 6.710 1.220 9.210 3.600l6.850-6.850C35.900 2.380 30.470 0 24 0 14.620 0 6.510 5.380 2.560 13.220l7.980 6.190C12.430 13.720 17.740 9.500 24 9.500z"/><path fill="#4285F4" d="M46.980 24.550c0-1.570-.15-3.090-.38-4.550H24v9.020h12.940c-.58 2.960-2.260 5.480-4.780 7.180l7.730 6c4.510-4.180 7.090-10.360 7.090-17.650z"/><path fill="#FBBC05" d="M10.530 28.590c-.48-1.450-.76-2.990-.76-4.590s.27-3.140.76-4.590l-7.980-6.190C.92 16.460 0 20.120 0 24c0 3.880.92 7.540 2.560 10.780l7.970-6.190z"/><path fill="#34A853" d="M24 48c6.480 0 11.930-2.130 15.890-5.810l-7.730-6c-2.150 1.450-4.920 2.300-8.160 2.300-6.260 0-11.570-4.220-13.470-9.910l-7.980 6.190C6.510 42.620 14.620 48 24 48z"/>';
const font = path.join(__dirname, 'Nunito-Black.woff2');
const face = fs.existsSync(font) ? `<style>@font-face{font-family:Word;src:url(data:font/woff2;base64,${fs.readFileSync(font).toString('base64')})}</style>` : '';
const word = `${face}<defs>${ramp('w', 0, 40, 0, 200, [[0, '#ecc6ff'], [.45, '#b793f7'], [.8, '#8d6cf0'], [1, '#a585ff']])}<filter id="wg" x="-10%" y="-40%" width="120%" height="180%"><feGaussianBlur stdDeviation="13"/></filter></defs>
  <g font-family="Word" font-size="184" text-anchor="middle" letter-spacing="8"><text x="516" y="186" fill="#9a35ff" opacity=".9" filter="url(#wg)">BERNEOX</text>
  <text x="516" y="186" fill="url(#w)" stroke="#f3dcff" stroke-width="5" paint-order="stroke" stroke-linejoin="round">BERNEOX</text></g>`;

const pictures = [
  ...['body', 'whole', 'shard', 'bolt'].map(k => [layers, 'Logo_' + k[0].toUpperCase() + k.slice(1), svg(768, 1024, CANVAS, defs + parts[k])]),
  // White: the game gives it its colour and its strength.
  [layers, 'Logo_Glow', svg(192, 256, '-242 -310 1616 2156', `<filter id="big" x="-40%" y="-40%" width="180%" height="180%"><feGaussianBlur stdDeviation="58"/></filter><g filter="url(#big)" fill="#fff" stroke="#fff" stroke-width="50"><path d="${shapes.body}"/><path d="${shapes.shard}${shapes.bolt}"/></g>`)],
  [layers, 'Logo_Word', svg(1024, 256, '0 0 1024 256', word)],
  [layers, 'Logo_Lightning_A', svg(512, 512, '0 0 512 512', lightning(3))], [layers, 'Logo_Lightning_B', svg(512, 512, '0 0 512 512', lightning(11))],
  [layers, 'Logo_Wave', svg(512, 512, '0 0 512 512', `<filter id="b" x="-20%" y="-20%" width="140%" height="140%"><feGaussianBlur stdDeviation="9"/></filter><circle cx="256" cy="256" r="216" fill="none" stroke="#b45cff" stroke-width="22" opacity=".75" filter="url(#b)"/><circle cx="256" cy="256" r="216" fill="none" stroke="#f3dcff" stroke-width="5"/>`)],
  [layers, 'Google', svg(128, 128, '0 0 48 48', google)],
  [icons, 'Icon_Background', svg(432, 432, '0 0 432 432', iconGround)], [icons, 'Icon_Foreground', svg(432, 432, '0 0 432 432', iconMark)],
  [icons, 'Icon_Round', svg(192, 192, crop, cut('<circle cx="216" cy="216" r="144"/>'))], [icons, 'Icon_Plain', svg(512, 512, crop, cut('<rect x="72" y="72" width="288" height="288" rx="56"/>'))],
];

(async () => {
  fs.mkdirSync(layers, { recursive: true });
  const browser = await chromium.launch();
  const page = await browser.newPage({ deviceScaleFactor: 1 });
  for (const [folder, name, image] of pictures) {
    const [w, h] = [/width="(\d+)"/, /height="(\d+)"/].map(r => Number(image.match(r)[1]));
    await page.setViewportSize({ width: w, height: h });
    await page.setContent(`<style>*{margin:0}svg{display:block}</style>${image}`);
    await page.evaluate(() => document.fonts.ready);
    await page.screenshot({ path: path.join(folder, name + '.png'), omitBackground: true });
  }
  await browser.close();
  console.log(pictures.length + ' pictures');
})();
