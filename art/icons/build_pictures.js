// Draws the coloured pictures of the interface: the five games, the cards of Memory,
// the subjects of ¿Qué prefieres? and the medals. 512 px, with their own light and a clear glaze.
// Usage: node art/icons/build_pictures.js [name…]   (needs Playwright with Chromium)
const { chromium } = require('playwright');
const path = require('path');

const out = path.join(__dirname, '../../BERNEOXGame/Assets/Resources/BERNEOX/Icons');
const SIZE = 512;

// ---- Shapes, in a square of 128 ------------------------------------------------------------------
const circle = (x, y, r, s = r) => `M${x - r} ${y}a${r} ${s} 0 1 0 ${2 * r} 0a${r} ${s} 0 1 0 ${-2 * r} 0z`;
const box = (x, y, w, h, r = 0) => `M${x + r} ${y}h${w - 2 * r}a${r} ${r} 0 0 1 ${r} ${r}v${h - 2 * r}a${r} ${r} 0 0 1 ${-r} ${r}h${2 * r - w}a${r} ${r} 0 0 1 ${-r} ${-r}v${2 * r - h}a${r} ${r} 0 0 1 ${r} ${-r}z`;
const star = (x, y, far, near, points = 5, turn = -90) => {
  let d = '';
  for (let i = 0; i < points * 2; i++) {
    const a = (turn + i * 180 / points) * Math.PI / 180, r = i % 2 ? near : far;
    d += (i ? 'L' : 'M') + (x + Math.cos(a) * r).toFixed(1) + ' ' + (y + Math.sin(a) * r).toFixed(1);
  }
  return d + 'z';
};
/** A solid piece: outline, colour from top to bottom, light on its upper left edge and shade on the other. */
const part = (d, top, bottom, more = {}) => ({ d, top, bottom, ...more });
/** Something flat on the pieces drawn before it. */
const mark = (d, color, alpha = 1) => ({ d, color, alpha, flat: true });
const stroke = (d, color, width, alpha = 1) => ({ d, color, alpha, width, flat: true });
const glow = (x, y, r, color, alpha = 0.9) => ({ glow: [x, y, r], color, alpha });

const INK = '#23150f';
const flame = 'M68 6c4 26 38 38 38 72 0 25-19 42-42 42S22 103 22 78c0-17 10-27 18-40 2 10 6 15 13 17 2-17 3-34 15-49z';
const flameHeart = 'M65 66c-4 14-19 18-19 33 0 11 8 19 18 19s18-8 18-19c0-11-12-15-17-33z';
/** The same shape, smaller and somewhere else. Only for paths of lines and curves. */
const small = (d, k, x, y) => {
  let command = '', turn = 0;
  return d.replace(/[a-zA-Z]|-?\d*\.?\d+/g, word => {
    if (/[a-zA-Z]/.test(word)) { command = word; turn = 0; return word; }
    const moved = word * k + (command === command.toUpperCase() ? turn % 2 ? y : x : 0);
    return (turn++ ? ' ' : '') + moved.toFixed(2);
  });
};
const bolt = 'M76 5L22 71h33l-11 52 60-71H70z';
const crescent = 'M84 10a55 55 0 1 0 34 76A47 47 0 0 1 84 10z';
const leaf = 'M116 10C60 6 14 30 14 76c0 12 4 20 9 26 5 6 13 9 22 9 46 3 79-40 71-101z';
const card = (x, y, turn, inside, back) => ({ group: inside, turn: [turn, x + 27, y + 37], d: box(x, y, 54, 74, 10), top: back ? '#6a4fc4' : '#fffaf0', bottom: back ? '#3c2a86' : '#ead9ba' });
/** A billete: a ticket with a bite on each side, a line to tear it by and a star. It must never look like money. */
const pass = (x, y, w, h) => `M${x + 8} ${y}h${w - 16}a8 8 0 0 1 8 8v${h / 2 - 17}a9 9 0 0 0 0 18v${h / 2 - 17}a8 8 0 0 1-8 8h${16 - w}a8 8 0 0 1-8-8v${17 - h / 2}a9 9 0 0 0 0-18v${17 - h / 2}a8 8 0 0 1 8-8z`;
const ticket = (x, y, w, h, turn, top = '#7fe6d4', bottom = '#178a8c') => ({ d: pass(x, y, w, h), top, bottom, turn: [turn, x + w / 2, y + h / 2], group: [
  { d: Array.from({ length: 5 }, (_, i) => `M${x + w * 0.72} ${y + 7 + i * (h - 14) / 5}v${(h - 14) / 10}`).join(''), color: '#0b4a52', alpha: 0.6, width: 3.600, flat: true },
  part(star(x + w * 0.37, y + h / 2 + 1, h * 0.36, h * 0.155), '#ffe890', '#f09a22', { thin: true }),
  mark(box(x + w * 0.8, y + h * 0.24, w * 0.1, h * 0.52, 3), '#0b4a52', 0.35)
] });
const door = (x, top, bottom, knob) => [
  part(`M${x} 112V52a23 27 0 0 1 46 0v60z`, top, bottom),
  mark(`M${x + 8} 104V54a15 18 0 0 1 30 0v50z`, '#000', 0.16),
  mark(box(x + 13, 56, 20, 16, 4), '#fff', 0.4),
  mark(box(x + 13, 78, 20, 20, 4), '#000', 0.14),
  mark(circle(knob, 84, 3.6), '#fff3c4')
];
const owlEye = x => [part(circle(x, 50, 21), '#fff8e6', '#e2cfa8', { thin: true }), mark(circle(x, 50, 14), '#ffc23d'), mark(circle(x, 50, 14), '#ff8a1e', 0.35), mark(circle(x, 51, 8.500), '#1a100b'), mark(circle(x + 3.500, 46, 3.200), '#fff')];

const pictures = {
  // ---- Games -------------------------------------------------------------------------------------
  zombie: { ground: '#1d5140', parts: [
    part('M30 128c0-18 14-26 34-26s34 8 34 26z', '#8b3a2c', '#4d1d18'),
    stroke('M44 104v24M84 104v24M30 116h68', '#2a100d', 3, 0.5),
    part('M22 54C22 26 40 10 64 10s42 16 42 44c0 14-3 23-10 30l-3 16c-2 7-7 10-14 10H49c-7 0-12-3-14-10l-3-16c-7-7-10-16-10-30z', '#a3c98a', '#4f8068'),
    part('M20 46C16 22 36 4 62 4c28 0 48 16 46 42-8-10-14-15-20-15-6 0-8 7-15 7s-8-9-16-9-10 9-17 9-12 0-20 8z', '#6b3b28', '#36190f'),
    glow(46, 60, 22, '#ffb02e', 0.55), glow(84, 58, 26, '#ffb02e', 0.6),
    mark(circle(46, 61, 11.500), '#241009'), mark(circle(84, 59, 14), '#241009'),
    mark(circle(46, 61, 7), '#ffd257'), mark(circle(84, 59, 9), '#ffd257'), mark(circle(47, 62, 2.600), '#7a2b06'), mark(circle(85, 60, 3.200), '#7a2b06'),
    mark('M60 74l5-9 5 9z', '#2c4a3d'),
    mark('M42 88c14-6 32-6 44 0-2 10-10 14-22 14s-20-4-22-14z', '#2a0f12'),
    mark('M46 87l4 8 4-9zM60 85l4 8 4-8zM74 86l3 8 5-7zM54 101l3-7 4 8zM70 101l3-6 3 5z', '#f5ecd2'),
    stroke('M28 72l12 6M31 82l7-10M94 78l8 7', '#2f5a49', 3.200),
    part('M92 18c8-12 20-12 26-10-1 12-9 20-24 18z', '#a6d65b', '#4f8a2c', { thin: true })
  ] },
  // Three keys of a piano in the dark. The one in the middle is being played, and its note rises from it.
  piano: { ground: '#4a2412', parts: [
    glow(64, 70, 60, '#ffb63d', 0.6),
    part('M12 46c0-5 4-8 9-8h86c5 0 9 3 9 8v68c0 5-4 8-9 8H21c-5 0-9-3-9-8z', '#a85a2c', '#43200f'),
    part(box(19, 46, 29, 68, 5), '#fffaf0', '#dcc69c', { thin: true }), part(box(49.500, 50, 29, 68, 5), '#ffe58c', '#f0861a', { thin: true }), part(box(80, 46, 29, 68, 5), '#fffaf0', '#dcc69c', { thin: true }),
    part(box(38, 44, 21, 40, 4), '#54455f', '#120d17', { thin: true }), part(box(69, 44, 21, 40, 4), '#54455f', '#120d17', { thin: true }),
    glow(64, 101, 20, '#fff3b0', 0.9), mark(circle(64, 101, 6.500), '#fffbe6'),
    stroke('M55 34V9M89 28V4', INK, 15), part('M49 4l46-10v17L49 21z', '#ffe58c', '#f0a22a', { thin: true }),
    part(circle(47, 35, 13, 10), '#ffe58c', '#e87d18', { thin: true }), part(circle(81, 29, 13, 10), '#ffe58c', '#e87d18', { thin: true }),
    stroke('M56 33V12M90 27V6', '#ffc84d', 7)
  ] },
  memory: { ground: '#31205f', parts: [
    card(10, 32, -14, [stroke(box(17, 39, 40, 60, 6), '#b9a6ff', 3, 0.7), mark(star(37, 69, 17, 7, 4), '#e3d8ff', 0.95), mark(circle(37, 69, 26), '#b9a6ff', 0.16)], true),
    card(60, 26, 11, [part('M95 42a22 22 0 1 0 15 30A19 19 0 0 1 95 42z', '#ffd45e', '#ee8f1c', { thin: true }), mark(star(100, 54, 6, 2.600, 4), '#8d63e6'), mark(star(72, 40, 4, 1.700, 4), '#8d63e6'), mark(star(103, 88, 4, 1.700, 4), '#8d63e6')], false)
  ] },
  trivia: { ground: '#4a2c14', parts: [
    part('M12 104c18-8 38-8 52 2 14-10 34-10 52-2v16c-18-7-38-7-52 3-14-10-34-10-52-3z', '#fffaf0', '#d8c094'),
    stroke('M64 107v15', '#8d6a3c', 3, 0.7), stroke('M22 112c12-3 24-2 34 3M106 112c-12-3-24-2-34 3', '#b79a68', 2.500, 0.8),
    part('M24 64c-4 22 6 44 40 44s44-22 40-44z', '#a9713d', '#5d3417'),
    part('M42 76c2-8 42-8 44 0 2 18-6 30-22 30S40 94 42 76z', '#f3dcb1', '#c99a5e', { thin: true }),
    stroke('M50 84l5 4 5-4M68 84l5 4 5-4M58 94l6 4 6-4', '#8a5a2b', 3),
    part('M14 6l24 13c16-6 36-6 52 0L114 6c4 18 2 26-1 34 3 26-17 44-49 44S12 66 15 40c-3-8-5-16-1-34z', '#bb8049', '#6e401d'),
    ...owlEye(42), ...owlEye(86),
    part('M56 62h16l-8 17z', '#ffc24a', '#d9761a', { thin: true }),
    stroke('M22 26c10-2 20 0 30 10M106 26c-10-2-20 0-30 10', '#4c2a11', 6)
  ] },
  choices: { ground: '#1f3f46', parts: [
    ...door(14, '#8fe6d3', '#2f8f8a', 52), ...door(68, '#ffc873', '#d9631f', 76),
    mark('M10 112h108v6H10z', '#000', 0.35),
    glow(64, 28, 26, '#fff', 0.35),
    part(circle(64, 26, 19), '#fffaf0', '#e6d2ab'),
    mark('M56 23c0-6 4-9 9-9s9 3 9 8c0 6-7 6-8 12h-5c0-8 7-8 7-12 0-2-1-3-3-3s-3 1-3 4z', '#7a3a12'), mark(circle(63.500, 38.500, 3), '#7a3a12')
  ] },

  // ---- Helps and subjects of Trivia --------------------------------------------------------------
  help_half: { parts: [
    { ...part(box(4, 72, 54, 34, 10), '#8d7a94', '#4a3a58', { clear: 0.75 }), turn: [-13, 31, 89], group: [stroke('M17 89h28', '#2a1f36', 5, 0.5)] },
    { ...part(box(70, 86, 54, 34, 10), '#8d7a94', '#4a3a58', { clear: 0.75 }), turn: [15, 97, 103], group: [stroke('M83 103h28', '#2a1f36', 5, 0.5)] },
    part(box(2, 12, 60, 42, 12), '#ffe58c', '#f0941f'), part(box(66, 12, 60, 42, 12), '#8fe6d3', '#1f8f88'),
    stroke('M18 33h28', '#7a3a0c', 6, 0.75), stroke('M82 33h28', '#0b4a52', 6, 0.75),
    mark(star(56, 66, 6, 2.200, 4), '#fff'), mark(star(72, 74, 5, 2, 4), '#fff'), mark(star(48, 112, 5, 2, 4), '#fff', 0.8)
  ] },
  help_swap: { parts: [
    stroke('M16 58A49 49 0 0 1 100 30', INK, 21), stroke('M112 70A49 49 0 0 1 28 98', INK, 21),
    part('M122 40L88 46 104 12z', '#ffd66b', '#e8831c', { thin: true }), part('M6 88l34-6-16 34z', '#8fe6d3', '#1f8f88', { thin: true }),
    stroke('M16 58A49 49 0 0 1 100 30', '#ffb63d', 12), stroke('M112 70A49 49 0 0 1 28 98', '#4fc4b4', 12),
    part(circle(64, 64, 29), '#fffaf0', '#dcc69c', { thin: true }),
    stroke('M54 56c0-14 21-14 21 0 0 9-11 8-11 16', '#7a3a12', 7), mark(circle(64, 82, 4.200), '#7a3a12')
  ] },
  help_again: { parts: [
    part(`${circle(64, 64, 58)}${circle(64, 64, 25)}`, '#ff7a68', '#b3232c'),
    ...[45, 135, 225, 315].map(a => ({ ...part('M50 7.500a58 58 0 0 1 28 0L73 40.500a25 25 0 0 0-18 0z', '#fffaf0', '#dccab0', { thin: true }), turn: [a, 64, 64], group: [] })),
    stroke('M23 50a43 43 0 0 1 14-22', '#fff', 6, 0.75)
  ] },
  help_double: { parts: [
    glow(64, 66, 62, '#ffd66b', 0.5),
    part('M64 2c4 0 6 3 9 8l15 30 33 5c9 1 12 9 5 16L102 85l6 34c1 9-6 13-14 9L64 112l-30 16c-8 4-15 0-14-9l6-34L2 61c-7-7-4-15 5-16l33-5 15-30c3-5 5-8 9-8z', '#ffe27a', '#ee7f18'),
    stroke('M38 62l17 19M55 62L38 81', '#6b2708', 8.500), stroke('M66 62c1-16 26-15 25 0-1 9-14 13-25 23h26', '#6b2708', 8.500)
  ] },
  subject_cultura: { parts: [
    stroke('M84 10A56 56 0 1 1 26 100', INK, 17), part(box(38, 112, 52, 13, 6), '#ffd66b', '#b8661a', { thin: true }), stroke('M84 10A56 56 0 1 1 26 100', '#f0a22a', 8),
    part(circle(58, 58, 45), '#7fd0ff', '#1f62b0'),
    mark('M38 22c10-6 24-6 32-1 2 8-6 10-8 17-3 8-14 4-16 12-2 7 8 8 6 16-3 9-14 8-18 0-4-9-16-10-19-16 2-12 10-22 23-28z', '#7ac65a'), mark('M76 48c8-4 18-2 25 3 1 12-3 24-10 33-7 3-13-2-12-10-6-6-9-20-3-26z', '#7ac65a'), mark('M48 88c7-4 18-3 22 3-3 6-9 9-15 9-5-2-9-6-7-12z', '#7ac65a'),
    mark('M26 34c7-10 16-15 27-17-12 8-20 18-24 30z', '#fff', 0.5)
  ] },
  subject_tecnologia: { parts: [
    stroke('M64 26V10', INK, 13), stroke('M64 26V10', '#9fb8cc', 5), part(circle(64, 9, 8), '#ff8a7a', '#c01f45', { thin: true }),
    part(box(2, 52, 18, 34, 7), '#ffc873', '#c9641f', { thin: true }), part(box(108, 52, 18, 34, 7), '#ffc873', '#c9641f', { thin: true }),
    part(box(14, 25, 100, 92, 24), '#cfe3f2', '#6d8ca8'), part(box(25, 42, 78, 42, 17), '#1d3450', '#0c1626', { thin: true }),
    glow(46, 63, 17, '#6ff0ff', 0.7), glow(82, 63, 17, '#6ff0ff', 0.7), mark(circle(46, 63, 9), '#8ff6ff'), mark(circle(82, 63, 9), '#8ff6ff'), mark(circle(48, 60, 3), '#fff'), mark(circle(84, 60, 3), '#fff'),
    stroke('M47 99h34', '#33485e', 6), stroke('M56 95v8M64 95v8M72 95v8', '#cfe3f2', 2.500)
  ] },
  subject_ciencia: { parts: [
    part('M46 10h36v34l35 58c7 11 1 22-12 22H23c-13 0-19-11-12-22l35-58z', '#f2fbff', '#a9c6d6', { clear: 0.95 }),
    mark('M36 74h56l18 30c4 7 1 13-7 13H25c-8 0-11-6-7-13z', '#5fcf6a'), mark('M36 74c9-6 18 5 28 0s19-5 28 0l4 7c-10 5-20-4-32 1s-23 3-32-1z', '#a8f08a'),
    mark(circle(48, 98, 7), '#d8ffc0', 0.85), mark(circle(74, 104, 5), '#d8ffc0', 0.85), mark(circle(66, 88, 4), '#d8ffc0', 0.85),
    part(box(38, 3, 52, 14, 6), '#ffd66b', '#c9741a', { thin: true }), mark(circle(58, 50, 5), '#5fcf6a', 0.9), mark(circle(70, 36, 3.500), '#5fcf6a', 0.9), stroke('M54 24v18', '#fff', 5, 0.8)
  ] },
  subject_historia: { parts: [
    part(box(18, 50, 20, 56, 3), '#fff6e2', '#c9a878', { thin: true }), part(box(54, 50, 20, 56, 3), '#fff6e2', '#c9a878', { thin: true }), part(box(90, 50, 20, 56, 3), '#fff6e2', '#c9a878', { thin: true }),
    stroke('M25 56v44M31 56v44M61 56v44M67 56v44M97 56v44M103 56v44', '#a57c4c', 2.500, 0.7),
    part('M64 4l58 32c4 3 3 8-2 8H8c-5 0-6-5-2-8z', '#ffe0a8', '#c98a3c'), part(circle(64, 29, 8), '#ff8a5c', '#b3401c', { thin: true }),
    part(box(9, 40, 110, 13, 4), '#fff6e2', '#d2ad74', { thin: true }), part(box(4, 104, 120, 18, 5), '#ffe0a8', '#b87a34')
  ] },
  subject_entretenimiento: { parts: [
    ...[[34, 38, 17], [94, 38, 17], [52, 24, 18], [78, 22, 18], [64, 42, 18]].map(([x, y, r]) => part(circle(x, y, r), '#fffbe6', '#f0c86a', { thin: true })),
    ...[[40, 34], [58, 22], [84, 24], [68, 40], [92, 40]].map(([x, y]) => mark(circle(x, y, 4), '#d99a3a', 0.45)),
    part('M12 50h104l-14 68c-1 5-4 7-9 7H35c-5 0-8-2-9-7z', '#ff6f5c', '#a81a2a'),
    mark('M31 50h17l5 75H42zM80 50h17L86 125H75z', '#fff6ea'), mark('M12 50h104l-2 10H14z', '#7a0f1c', 0.35)
  ] },
  subject_videojuegos: { parts: [
    part('M34 30h60c18 0 28 14 31 38 3 20 1 40-13 40-11 0-15-10-22-18H38c-7 8-11 18-22 18C2 108 0 88 3 68 6 44 16 30 34 30z', '#a88bff', '#4a2fae'),
    part('M31 48h12v11h11v12H43v11H31V71H20V59h11z', '#fffaf0', '#cbbbe8', { thin: true }),
    part(circle(96, 52, 8), '#ffe27a', '#ee8f1c', { thin: true }), part(circle(96, 80, 8), '#8fe6d3', '#1f8f88', { thin: true }), part(circle(82, 66, 8), '#ff9fb0', '#c0305a', { thin: true }), part(circle(110, 66, 8), '#8fd0ff', '#1f6bb8', { thin: true }),
    stroke('M58 42h12', '#2a1670', 5, 0.6)
  ] },
  subject_deportes: { parts: [
    part(circle(64, 64, 58), '#ffa552', '#c9521a'),
    stroke('M64 7v114M7 64h114M24 23c18 24 18 58 0 82M104 23c-18 24-18 58 0 82', '#4a1c0a', 5.500), mark('M22 42c7-14 18-23 33-27-10 9-18 20-22 33z', '#fff', 0.45)
  ] },

  // ---- Cards of Memory ---------------------------------------------------------------------------
  moon: { parts: [part(crescent, '#ffe58c', '#f0a222'), mark(circle(46, 50, 7), '#d98612', 0.4), mark(circle(36, 76, 5), '#d98612', 0.4), mark(circle(60, 90, 8), '#d98612', 0.35), mark(star(96, 40, 12, 4, 4), '#8d63e6'), mark(star(112, 62, 6, 2, 4), '#8d63e6')] },
  star: { parts: [part('M64 8c3 0 5 2 7 6l13 28 31 4c8 1 10 8 4 13L96 80l6 31c1 8-5 12-12 8L64 104l-26 15c-7 4-13 0-12-8l6-31L9 59c-6-5-4-12 4-13l31-4 13-28c2-4 4-6 7-6z', '#ffe27a', '#f0861a'), mark(circle(50, 62, 5), '#5a2a08'), mark(circle(78, 62, 5), '#5a2a08'), stroke('M53 76c6 7 16 7 22 0', '#5a2a08', 4.500), mark(circle(41, 72, 5), '#ff6f3c', 0.5), mark(circle(87, 72, 5), '#ff6f3c', 0.5)] },
  fir: { parts: [part(box(54, 100, 20, 24, 4), '#9a6135', '#54301a'), part('M64 58l44 44c4 5 1 10-6 10H26c-7 0-10-5-6-10z', '#4fae5b', '#1f6a44'), part('M64 32l35 38c4 5 1 9-5 9H34c-6 0-9-4-5-9z', '#66c566', '#2b7d4a'), part('M64 5l26 32c4 5 1 9-5 9H43c-6 0-9-4-5-9z', '#86dc72', '#389450'), mark(circle(50, 92, 4.500), '#ffd257'), mark(circle(80, 88, 4.500), '#ff7a5c'), mark(circle(66, 66, 4), '#ffd257'), mark(circle(58, 36, 3.600), '#ff7a5c')] },
  mushroom: { parts: [part('M46 70h36l6 38c1 8-4 13-11 13H51c-7 0-12-5-11-13z', '#fff6e2', '#d9bd8e'), mark(circle(56, 94, 4), '#3b2113'), mark(circle(73, 94, 4), '#3b2113'), stroke('M60 103c3 3 6 3 9 0', '#3b2113', 3.500), part('M6 68C6 32 32 8 64 8s58 24 58 60c0 7-4 11-11 11H17C10 79 6 75 6 68z', '#ff7a68', '#b3232c'), mark(circle(38, 48, 10), '#fff6e2'), mark(circle(70, 30, 11), '#fff6e2'), mark(circle(97, 54, 9), '#fff6e2'), mark(circle(62, 62, 6), '#fff6e2')] },
  flame: { parts: [glow(64, 78, 60, '#ff9a2e', 0.4), part(flame, '#ffb13b', '#e0401c'), mark('M67 40c3 17 24 25 24 46 0 17-12 27-27 27S38 103 38 88c0-9 5-15 9-22 2 6 5 9 9 10 1-12 3-24 11-36z', '#ffc93f', 0.85), mark(flameHeart, '#fff4b8')] },
  key: { parts: [part('M38 24a34 34 0 1 0 31 48h15v17h18V72h10v14h14V54H69a34 34 0 0 0-31-30zm0 22a13 13 0 1 1 0 26 13 13 0 0 1 0-26z', '#ffe08a', '#d98218'), mark('M72 60h50v4H72z', '#fff', 0.45)] },
  leaf: { parts: [part(leaf, '#a6dc5e', '#3a8a3a'), stroke('M14 120C30 84 56 54 96 32', '#2a6630', 6), stroke('M44 78c-1-12 1-22 6-32M60 60c1-10 4-18 10-24M50 86c10 2 24 0 34-6M70 62c10 1 20-1 28-6', '#2a6630', 3.500, 0.75)] },
  fish: { parts: [part('M92 62l30-20c-6 18-6 34 0 52L92 78z', '#ffb14a', '#d95a1c'), part('M4 66c18-28 42-38 66-32 16 4 28 18 34 32-6 14-18 28-34 32C46 104 22 94 4 66z', '#62c8f0', '#1f6bb8'), part('M52 36c6-14 20-18 32-14-2 8-4 14-8 18z', '#ffb14a', '#d95a1c', { thin: true }), mark('M50 40c10 16 10 36 0 52 8 4 18 5 26 3 8-20 8-40-2-59-8-2-16 0-24 4z', '#fff', 0.24), mark(circle(30, 60, 8), '#fff'), mark(circle(31, 60, 4.500), '#10253a'), stroke('M58 58c4 5 4 11 0 16M72 56c4 7 4 13 0 20', '#0f4a86', 3.500, 0.7)] },
  cabin: { parts: [part(box(84, 14, 18, 34, 3), '#b5634a', '#6e2f22'), part('M22 58h84v56c0 4-2 6-6 6H28c-4 0-6-2-6-6z', '#d79a5b', '#8a5227'), stroke('M24 74h80M24 88h80M24 102h80', '#6a3a18', 3, 0.55), part('M4 66L58 14c4-4 8-4 12 0l54 52c4 5 2 9-4 9H8c-6 0-8-4-4-9z', '#e8694c', '#9c2c23'), part('M50 120V94a14 14 0 0 1 28 0v26z', '#7a4522', '#46230f'), mark(circle(72, 106, 2.600), '#ffd257'), part(circle(64, 50, 9), '#fff3b0', '#ffb63d', { thin: true }), mark(box(29, 84, 15, 15, 3), '#ffe28a'), mark(box(84, 84, 15, 15, 3), '#ffe28a')] },
  cloud: { parts: [part('M36 98a27 27 0 0 1-2-54 35 35 0 0 1 66-6 30 30 0 0 1-4 60z', '#ffffff', '#9fc4ea'), mark(circle(50, 66, 5), '#24405e'), mark(circle(78, 66, 5), '#24405e'), stroke('M57 77c4 5 10 5 14 0', '#24405e', 4), mark(circle(40, 76, 5.500), '#ff9fb0', 0.6), mark(circle(88, 76, 5.500), '#ff9fb0', 0.6), part('M44 104l-6 14a4 4 0 0 0 8 2zM68 106l-5 14a4 4 0 0 0 8 2zM92 104l-6 14a4 4 0 0 0 8 2z', '#7cc8f5', '#2f7fc4', { thin: true })] },
  umbrella: { parts: [stroke('M64 60v44c0 16 24 16 24 0', INK, 14), stroke('M64 60v44c0 16 24 16 24 0', '#c98a3c', 7), part('M6 68C8 34 34 12 64 12s56 22 58 56c-6-9-17-9-23 0-7-11-27-11-35 0-8-11-28-11-35 0-6-9-17-9-23 0z', '#ff6f8e', '#b01e58'), mark('M64 13C48 24 38 42 29 68c8-11 28-11 35 0 8-11 28-11 35 0C90 42 80 24 64 13z', '#fff', 0.3), part(circle(64, 11, 6), '#ffd257', '#d98218', { thin: true })] },
  bell: { parts: [part(circle(64, 108, 14), '#e08a24', '#8a4310'), part('M64 8c5 0 9 3 9 8 21 4 31 20 31 42 0 20 4 28 13 36 4 5 2 10-4 10H15c-6 0-8-5-4-10 9-8 13-16 13-36 0-22 10-38 31-42 0-5 4-8 9-8z', '#ffe07a', '#e0861a'), stroke('M20 92h88', '#a35513', 5, 0.6), mark('M46 30c-8 8-10 18-10 32 0 9-1 16-4 22h10c2-20-2-38 4-54z', '#fff', 0.45)] },
  bolt: { parts: [glow(64, 64, 58, '#7ad0ff', 0.35), part(bolt, '#fff07a', '#f59a14'), mark('M70 20L36 62h20l12-1 4-14z', '#fff', 0.4)] },
  // The joker of Memory joins any card with its partner. A cap of three horns, with bells, and a smile under it.
  joker: { parts: [
    part('M30 88h68c1 20-14 34-34 34S29 108 30 88z', '#fff0d6', '#e8bf90'), mark(circle(50, 97, 4.500), '#3b2113'), mark(circle(78, 97, 4.500), '#3b2113'), stroke('M52 107c6 8 18 8 24 0', '#3b2113', 4), mark(circle(40, 105, 5), '#ff6f6f', 0.55), mark(circle(88, 105, 5), '#ff6f6f', 0.55),
    part('M20 78C6 62 2 42 10 22c18 2 32 14 38 30C50 34 56 20 64 10c8 10 14 24 16 42 6-16 20-28 38-30 8 20 4 40-10 56z', '#a884ff', '#5b34ad'),
    mark('M20 78C6 62 2 42 10 22c18 2 32 14 38 30 1 10 0 18-4 26z', '#ff6f8e', 0.95), mark('M108 78c14-16 18-36 10-56-18 2-32 14-38 30-1 10 0 18 4 26z', '#3fc9b4', 0.95),
    part(box(14, 74, 100, 17, 8), '#ffe27a', '#e0861a', { thin: true }),
    part(circle(11, 21, 9), '#ffe890', '#f09a22', { thin: true }), part(circle(64, 11, 9), '#ffe890', '#f09a22', { thin: true }), part(circle(117, 21, 9), '#ffe890', '#f09a22', { thin: true })
  ] },
  // The power that gives more time.
  power_clock: { parts: [
    part('M30 104l-10 16h16l8-10zM98 104l10 16H92l-8-10z', '#e08a24', '#8a4310', { thin: true }), part(circle(30, 27, 18), '#ffe27a', '#e0861a'), part(circle(98, 27, 18), '#ffe27a', '#e0861a'), part(box(57, 4, 14, 20, 5), '#ffcf52', '#c96a12', { thin: true }),
    part(circle(64, 70, 49), '#ffd257', '#d9781a'), part(circle(64, 70, 36), '#fffaf0', '#ead9ba', { thin: true }),
    mark(circle(64, 41, 3.200), '#8a4310'), mark(circle(64, 99, 3.200), '#8a4310'), mark(circle(35, 70, 3.200), '#8a4310'),
    stroke('M64 50v21l14 9', '#3b2113', 7), mark(circle(64, 71, 5.500), '#e0401c'),
    part(circle(101, 100, 21), '#a6dc5e', '#3a8a3a'), mark('M97 88h8v8h8v8h-8v8h-8v-8h-8v-8h8z', '#fff')
  ] },
  ticket: { parts: [ticket(4, 30, 120, 68, -14)] },
  tickets: { parts: [ticket(12, 15, 100, 56, 10, '#c59bff', '#5b34ad'), ticket(10, 47, 108, 60, -12)] },
  ticket_pile: { parts: [ticket(20, 10, 88, 48, 16, '#ffb18f', '#b8452c'), ticket(13, 29, 100, 54, -4, '#c59bff', '#5b34ad'), ticket(12, 54, 104, 56, -14)] },
  heart: { parts: [part('M64 116C30 92 8 70 8 44 8 25 22 12 39 12c11 0 20 6 25 15 5-9 14-15 25-15 17 0 31 13 31 32 0 26-22 48-56 72z', '#ff8a7a', '#c01f45'), mark('M64 104C38 84 20 66 19 47c10 22 32 36 45 40 13-4 35-18 45-40-1 19-19 37-45 57z', '#7a0f34', 0.28), mark('M22 40c1-10 8-17 17-17 5 0 9 2 9 5 0 5-8 4-13 9s-6 13-10 13c-3 0-4-5-3-10z', '#fff', 0.7)] },
  crown: { parts: [part('M8 36c0-6 7-8 11-4l21 20 18-34c3-6 9-6 12 0l18 34 21-20c4-4 11-2 11 4l-10 58H18z', '#ffe27a', '#e0861a'), part(box(16, 92, 96, 22, 7), '#ffcf52', '#c96a12'), part(circle(64, 74, 9), '#ff7a8e', '#b01e48', { thin: true }), part(circle(36, 78, 6), '#7ad0ff', '#1f6bb8', { thin: true }), part(circle(92, 78, 6), '#7ad0ff', '#1f6bb8', { thin: true }), mark(circle(40, 103, 4), '#fff', 0.8), mark(circle(64, 103, 4), '#fff', 0.8), mark(circle(88, 103, 4), '#fff', 0.8)] },
  back: { clear: true, parts: [stroke(box(6, 6, 116, 116, 12), '#c9b8ff', 3, 0.55), mark(circle(64, 64, 46), '#c9b8ff', 0.13), stroke(circle(64, 64, 46), '#c9b8ff', 2.500, 0.6), mark(star(64, 64, 44, 15, 8, -90), '#c9b8ff', 0.35), mark(star(64, 64, 34, 11, 4, -90), '#efe6ff', 0.95), mark(star(20, 20, 7, 2.600, 4), '#efe6ff', 0.8), mark(star(108, 20, 7, 2.600, 4), '#efe6ff', 0.8), mark(star(20, 108, 7, 2.600, 4), '#efe6ff', 0.8), mark(star(108, 108, 7, 2.600, 4), '#efe6ff', 0.8)] },
  cat: { parts: [part('M16 14c1-6 6-7 10-4l22 18c11-3 21-3 32 0l22-18c4-3 9-2 10 4 5 24 6 42 4 60-3 28-24 44-52 44S15 102 12 74c-2-18-1-36 4-60z', '#ff9f5a', '#c44f1e'), mark('M23 22l15 13c-7 3-12 8-15 14-2-9-2-18 0-27zM105 22L90 35c7 3 12 8 15 14 2-9 2-18 0-27z', '#ffd2b8', 0.9), mark('M58 28h12l-3 22h-6zM40 34l9 1 2 15zM88 34l-9 1-2 15z', '#8a2f0e', 0.65), part(circle(42, 68, 13), '#f6ffd9', '#a8d95a', { thin: true }), part(circle(86, 68, 13), '#f6ffd9', '#a8d95a', { thin: true }), mark(circle(42, 68, 4, 10), '#1d1208'), mark(circle(86, 68, 4, 10), '#1d1208'), mark('M56 84h16l-8 9z', '#7a1f2e'), stroke('M64 93c-2 8-12 8-14 3M64 93c2 8 12 8 14 3', '#7a2a0c', 3.500), stroke('M34 88L12 84M34 94l-20 5M94 88l22-4M94 94l20 5', '#fff3e0', 3, 0.85)] },

  // ---- The pass and what it gives. The looks are drawn in white: the game gives them their colour --------
  pass: { parts: [part('M64 4l49 17v41c0 32-19 52-49 63C34 114 15 94 15 62V21z', '#9a7bff', '#4527a8'), stroke('M64 15l39 14v33c0 25-14 41-39 51-25-10-39-26-39-51V29z', '#d9caff', 3, 0.55), part(small(flame, 0.58, 27, 27), '#ffd873', '#f0642a', { thin: true }), mark(small(flameHeart, 0.58, 27, 27), '#fff3c4')] },
  look_keys: { parts: [part(box(6, 26, 36, 96, 9), '#ffffff', '#b4b4b4'), part(box(46, 6, 36, 96, 9), '#ffffff', '#b4b4b4'), part(box(86, 34, 36, 88, 9), '#ffffff', '#b4b4b4'), ...[[24, 102], [64, 82], [104, 102]].map(([x, y]) => mark(circle(x, y, 7), '#4a4a4a', 0.75)), ...[[13, 34], [53, 14], [93, 42]].map(([x, y]) => mark(box(x, y, 5, 44, 2.500), '#fff', 0.9))] },
  look_cards: { parts: [{ ...part(box(20, 16, 62, 92, 11), '#dcdcdc', '#8f8f8f'), turn: [-12, 51, 62], group: [] }, { ...part(box(44, 18, 66, 96, 12), '#ffffff', '#b8b8b8'), turn: [7, 77, 66], group: [stroke(box(51, 25, 52, 82, 8), '#5a5a5a', 2.500, 0.55), mark(circle(77, 66, 21), '#5a5a5a', 0.28), mark(star(77, 66, 20, 7, 8), '#fff', 0.85), mark(star(60, 34, 5, 2, 4), '#fff', 0.8), mark(star(94, 98, 5, 2, 4), '#fff', 0.8)] }] },
  look_jacket: { parts: [part('M34 24L8 50c-4 5-4 40-1 58 1 5 5 6 10 5l12-3 6-60z', '#e4e4e4', '#9c9c9c'), part('M94 24l26 26c4 5 4 40 1 58-1 5-5 6-10 5l-12-3-6-60z', '#e4e4e4', '#9c9c9c'), part('M46 10h36l18 14c3 24 3 60 0 92-1 6-4 8-9 8H37c-5 0-8-2-9-8-3-32-3-68 0-92z', '#ffffff', '#b2b2b2'), part('M46 10h36l-4 22-14 12-14-12z', '#8d8d8d', '#5c5c5c', { thin: true }), stroke('M64 44v80', '#4a4a4a', 4, 0.8), stroke('M38 88h16v18H38zM74 88h16v18H74z', '#4a4a4a', 3, 0.5), stroke('M29 114h70', '#4a4a4a', 4, 0.45), mark(box(36, 34, 6, 40, 3), '#fff', 0.85)] },
  look_fire: { parts: [part(flame, '#c4c4c4', '#ffffff'), mark(flameHeart, '#fff', 0.95), mark('M40 58c-8 14-8 30 0 42-3-14-2-28 0-42z', '#fff', 0.6)] },

  // ---- Boons of the lantern in Zombie Survival ---------------------------------------------------
  boon_edge: { parts: [part('M112 6c6 30-6 58-34 80L54 62C70 40 86 18 112 6z', '#f4fbff', '#7f9fb8'), mark('M112 6C92 20 74 42 60 66l8 8C86 52 102 30 112 6z', '#fff', 0.6), part('M36 62l30 30-10 10-30-30z', '#ffd66b', '#c9741a', { thin: true }), part('M36 82l10 10-24 28-14-14z', '#a86a3a', '#5a3018'), stroke('M96 92l14 8M88 104l8 14M104 78l16 0', '#ffd66b', 5)] },
  boon_quickhands: { parts: [stroke('M4 44h26M0 66h22M6 88h26', '#8fe6d3', 7, 0.9), part('M44 58V28c0-10 14-10 14 0v-8c0-10 15-10 15 0v6c0-10 15-10 15 0v10c0-9 14-9 14 1v45c0 24-13 38-34 38-17 0-25-8-33-22L22 72c-6-10 6-17 13-9z', '#ffdcae', '#d08a4c'), stroke('M58 28v30M73 26v32M88 32v28', '#8f5426', 3.500, 0.6), part(box(42, 96, 56, 18, 7), '#8fe6d3', '#2f8f8a', { thin: true })] },
  boon_longarm: { parts: [stroke('M22 106L94 34', INK, 25), stroke('M22 106L94 34', '#d79a5b', 15), stroke('M22 103L92 33', '#ffd9a0', 4, 0.6), part('M124 4L82 24l22 22z', '#eaf4ff', '#7f9fb8'), part(circle(24, 104, 14), '#ffd66b', '#c9741a', { thin: true }), stroke('M66 14c-22 2-40 16-48 36M114 62c-2 22-16 40-36 48', '#ffd66b', 6, 0.85)] },
  boon_boots: { parts: [part('M34 12h38c4 0 7 3 7 7l-3 43 32 14c10 5 14 12 14 22v6H26V84c8-20 4-44 1-64-1-5 2-8 7-8z', '#e8874c', '#8c3b1c'), part('M22 98h102v10c0 5-3 8-8 8H30c-5 0-8-3-8-8z', '#5a3522', '#2c1810', { thin: true }), stroke('M52 40h24M50 54h24M54 68h26', '#ffe2b0', 5), part('M30 48C18 38 4 38 0 44c2 6 8 8 12 8-6 2-6 6-4 10 4 4 10 2 14 0-4 4-2 8 2 10 6 0 10-6 10-12z', '#ffffff', '#a9d8ef', { thin: true })] },
  boon_endurance: { parts: [part('M64 112C32 90 12 70 12 45c0-18 13-31 29-31 11 0 19 6 23 14 4-8 12-14 23-14 16 0 29 13 29 31 0 25-20 45-52 67z', '#ff8a7a', '#c01f45'), part('M55 42h18v14h14v18H73v14H55V74H41V56h14z', '#fff6ea', '#ffd0b0', { thin: true }), mark('M24 42c1-9 7-15 15-15 5 0 8 2 8 5 0 4-7 4-11 8s-5 11-9 11c-3 0-4-5-3-9z', '#fff', 0.7)] },
  boon_breath: { parts: [stroke('M10 50h62a18 18 0 1 0-17-24M10 72h88a17 17 0 1 1-16 23M10 94h44a13 13 0 1 1-12 18', INK, 19), stroke('M10 50h62a18 18 0 1 0-17-24', '#c9f7ea', 10), stroke('M10 72h88a17 17 0 1 1-16 23', '#8fe6d3', 10), stroke('M10 94h44a13 13 0 1 1-12 18', '#58c4b4', 10)] },
  boon_lightning: { parts: [glow(64, 64, 62, '#7ad0ff', 0.6), part('M78 4L24 70h30l-12 54 62-72H70z', '#eafaff', '#4aa8f0'), mark('M72 18L38 62h20l12-1 4-14z', '#fff', 0.7), part(small(bolt, 0.3, 90, 78), '#fff07a', '#f59a14', { thin: true })] },
  boon_firetrail: { parts: [glow(64, 92, 56, '#ff8a2e', 0.55), part(small(flame, 0.42, -8, 58), '#ffcf5a', '#e0401c', { thin: true }), part(small(flame, 0.58, 18, 42), '#ffbf45', '#e0401c', { thin: true }), part(small(flame, 0.88, 44, 6), '#ffb13b', '#d93818'), mark(small(flameHeart, 0.88, 44, 6), '#fff4b8')] },
  boon_fireflies: { parts: [stroke(circle(64, 66, 48, 30), '#d8ff8a', 4, 0.5), ...[[18, 44, 22], [108, 58, 25], [24, 104, 20]].flatMap(([x, y, r]) => [glow(x, y, r * 1.9, '#d8ff8a', 0.85), part(circle(x, y, r * 0.52), '#fbffd0', '#b6e24a', { thin: true })]), part('M40 112c0-26 8-40 24-40s24 14 24 40z', '#4fae8e', '#1f6a5c', { thin: true }), part(circle(64, 52, 21), '#ffe9c2', '#c98a4c', { thin: true })] },
  boon_shockwave: { parts: [stroke(circle(64, 88, 58, 24), INK, 15), stroke(circle(64, 88, 58, 24), '#ffd66b', 7), stroke(circle(64, 88, 36, 14), INK, 13), stroke(circle(64, 88, 36, 14), '#fff3c4', 6), part('M50 2h28v44h18L64 90 32 46h18z', '#ffb35a', '#d2521c'), mark('M56 8h8v44h-8z', '#fff', 0.4)] },
  boon_frost: { parts: [glow(64, 64, 60, '#7ad0ff', 0.45), ...[INK, '#bfeaff'].map((c, i) => stroke('M64 8v112M15.500 36l97 56M112.500 36l-97 56M64 28l-13-12M64 28l13-12M64 100l-13 12M64 100l13 12M33 46l-17 2M33 46l-6-17M95 82l17-2M95 82l6 17M95 46l17 2M95 46l6-17M33 82l-17-2M33 82l-6 17', c, i ? 7 : 15)), part(star(64, 64, 20, 11, 6), '#ffffff', '#7cc8f5', { thin: true })] },
  boon_bark: { parts: [part('M64 4l48 16v42c0 30-18 50-48 62-30-12-48-32-48-62V20z', '#b57a45', '#5b3218'), stroke('M40 24c-6 28-4 56 10 82M56 16c-4 34 0 68 8 98M74 16c6 30 2 66-2 92M92 24c4 26 0 52-10 74', '#3a1e0e', 4, 0.55), part(small(leaf, 0.44, 38, 34), '#b6ec6a', '#3a8a3a', { thin: true })] },
  boon_sap: { parts: [part('M64 4c18 28 40 48 40 76 0 25-17 42-40 42S24 105 24 80C24 52 46 32 64 4z', '#c8f58a', '#3f9a44'), part('M64 104c-16-11-26-20-26-32 0-8 6-14 14-14 5 0 9 3 12 7 3-4 7-7 12-7 8 0 14 6 14 14 0 12-10 21-26 32z', '#ff8a7a', '#c01f45', { thin: true }), mark('M46 48c-8 12-12 20-12 30 4-12 12-22 18-30z', '#fff', 0.6)] },
  boon_lastbreath: { parts: [glow(64, 58, 60, '#ffd66b', 0.55), part('M64 118C34 96 14 76 14 50c0-18 13-32 30-32 9 0 16 5 20 12 4-7 11-12 20-12 17 0 30 14 30 32 0 26-20 46-50 68z', '#7a5a86', '#33203f'), part('M70 26L46 66h18l-8 34 34-44H70l10-26z', '#ffe58c', '#f0861a', { thin: true }), stroke('M16 24l-10-8M112 24l10-8M64 8V0', '#ffd66b', 6)] },
  boon_fox: { parts: [part('M12 10l30 20c14-6 30-6 44 0l30-20c4 26 2 44-6 60-8 20-26 38-46 50-20-12-38-30-46-50C10 54 8 36 12 10z', '#ff9a4c', '#c4481a'), mark('M18 20l18 13c-8 5-13 12-15 20-3-11-4-22-3-33zM110 20L92 33c8 5 13 12 15 20 3-11 4-22 3-33z', '#5a2410', 0.75), part('M22 66c16-2 30 6 42 24 12-18 26-26 42-24-8 22-24 40-42 52-18-12-34-30-42-52z', '#fff8ea', '#e6cfae', { thin: true }), mark(circle(44, 60, 6, 7), '#2a120a'), mark(circle(84, 60, 6, 7), '#2a120a'), mark(circle(46, 57.500, 2), '#fff'), mark(circle(86, 57.500, 2), '#fff'), mark('M55 100h18l-9 13z', '#2a120a')] },
  boon_longfury: { parts: [stroke(circle(64, 66, 52), INK, 17), stroke(circle(64, 66, 52), '#6b2a1a', 9), stroke('M64 14a52 52 0 1 1-50 38', '#ffc23d', 9), part(small(flame, 0.68, 20, 22), '#ff9a3b', '#d92c14'), mark(small(flameHeart, 0.68, 20, 22), '#fff4b8')] },
  boon_keeneye: { parts: [part('M2 64c16-28 36-42 62-42s46 14 62 42c-16 28-36 42-62 42S18 92 2 64z', '#fffaf0', '#d9c4a0'), part(circle(64, 64, 30), '#8fe6d3', '#1f7a78', { thin: true }), mark(circle(64, 64, 15), '#0f2426'), part(star(76, 52, 15, 5.500, 4), '#ffe27a', '#f0861a', { thin: true })] },
  boon_seeds: { parts: [glow(64, 66, 60, '#d8ff8a', 0.55), ...[0, 60, 120, 180, 240, 300].map(a => ({ ...part('M64 6c8 8 10 18 0 30-10-12-8-22 0-30z', '#e6ff9a', '#6fae2c', { thin: true }), turn: [a, 64, 64], group: [] })), part(circle(64, 64, 24), '#c6824a', '#5b3218'), stroke('M64 44c-6 12-6 28 0 40M50 52c8 6 20 6 28 0', '#3a1e0e', 3.500, 0.6), mark(circle(55, 55, 5), '#fff', 0.5)] },
  boon_magnet: { parts: [part('M14 14h30v48a20 20 0 0 0 40 0V14h30v48a50 50 0 0 1-100 0z', '#ff6f5c', '#a81a2a'), part(box(14, 8, 30, 24, 3), '#f2f6fa', '#9fb2c4', { thin: true }), part(box(84, 8, 30, 24, 3), '#f2f6fa', '#9fb2c4', { thin: true }), part(star(64, 30, 13, 5.500), '#ffe27a', '#e0861a', { thin: true }), stroke('M64 6v5M52 48l-3 5M76 48l3 5', '#ffd66b', 4)] },
  boon_storm: { parts: [glow(64, 76, 60, '#c59bff', 0.6), part('M34 66a22 22 0 0 1-1-44 32 32 0 0 1 60-5 25 25 0 0 1-2 49z', '#b9a6ff', '#4527a8'), part(small(bolt, 0.52, 8, 56), '#fff6b0', '#f59a14', { thin: true }), part(small(bolt, 0.6, 50, 50), '#ffffff', '#5ab4ff', { thin: true })] },
  boon_wisps: { parts: [glow(64, 64, 62, '#ff9a2e', 0.5), ...[0, 60, 120, 180, 240, 300].map(a => ({ ...part(small(flame, 0.27, 47, 0), '#ffe27a', '#e0401c', { thin: true }), turn: [a, 64, 64], group: [mark(small(flameHeart, 0.27, 47, 0), '#fff4b8')] })), part(circle(64, 64, 17), '#fffbe0', '#ffb63d', { thin: true })] },
  boon_avalanche: { parts: [part('M4 114L46 28c3-6 9-6 12 0l14 26 10-14c3-4 8-4 11 1l32 73z', '#9fb8cc', '#46607a'), part('M34 54L46 28c3-6 9-6 12 0l14 26-10 8-8-7-9 9z', '#ffffff', '#cfe6f5', { thin: true }), part(circle(34, 100, 18), '#d9b48a', '#7a5236'), part(circle(76, 92, 14), '#d9b48a', '#7a5236', { thin: true }), part(circle(104, 106, 16), '#d9b48a', '#7a5236', { thin: true }), stroke('M22 78l-12-8M92 74l10-10M60 76v-10', '#ffd66b', 5)] },
  boon_chainreaction: { parts: [glow(64, 64, 62, '#ffd66b', 0.5), stroke('M30 92L64 34l36 56z', '#ffd66b', 8, 0.9), ...[[64, 28, 26], [26, 94, 22], [102, 92, 24]].flatMap(([x, y, r]) => [part(star(x, y, r, r * 0.6, 9), '#e6ff9a', '#5f9e28', { thin: true }), part(circle(x, y, r * 0.4), '#fffbe0', '#ffb63d', { thin: true })])] },
  fury: { parts: [glow(64, 70, 62, '#ff6a2e', 0.5), part(flame, '#ff9a3b', '#c81e1e'), mark('M36 74l22 9-4 9c-10 0-17-7-18-18zM98 74l-22 9 4 9c10 0 17-7 18-18z', '#fff4b8'), stroke('M48 106c8-8 26-8 34 0', '#fff4b8', 6)] },
  ember: { parts: [glow(64, 64, 62, '#ff8a2e', 0.9), part(star(64, 64, 46, 20, 4), '#fff3b0', '#ff8a1e'), mark(circle(64, 64, 11), '#fffbe6')] },

  // ---- Subjects of ¿Qué prefieres? ---------------------------------------------------------------
  topic_all: { parts: [part(circle(38, 38, 25), '#8fe6d3', '#2f8f8a'), part(box(72, 14, 44, 44, 11), '#ffc873', '#d9631f'), part('M38 72c3 0 5 1 7 5l19 34c3 6 0 10-6 10H18c-6 0-9-4-6-10l19-34c2-4 4-5 7-5z', '#ff8fa6', '#b01e58'), part(star(94, 95, 29, 13), '#ffe27a', '#e0861a')] },
  topic_superpoderes: { parts: [part('M64 6c16 11 34 15 50 15 2 48-14 84-50 101C28 105 12 69 14 21 30 21 48 17 64 6z', '#7aa8ff', '#2b3fa8'), mark('M64 18c-12 8-25 12-39 13 1 38 13 64 39 79z', '#fff', 0.2), part('M74 24L38 70h22l-8 36 40-48H70z', '#fff07a', '#f59a14', { thin: true })] },
  topic_viajes: { parts: [part(circle(64, 64, 57), '#ffd98a', '#a85f20'), part(circle(64, 64, 45), '#eaf9ff', '#8cc4e6', { thin: true }), stroke('M64 25v8M64 95v8M25 64h8M95 64h8', '#2c5a7a', 5), part('M92 36L74 74 54 54z', '#ff7a5c', '#b3232c', { thin: true }), part('M36 92l18-38 20 20z', '#fffaf0', '#b9c6d2', { thin: true }), part(circle(64, 64, 7), '#ffe08a', '#c96a12', { thin: true })] },
  topic_comida: { parts: [stroke('M64 38c0-14 4-22 12-28', INK, 12), stroke('M64 38c0-14 4-22 12-28', '#8a5227', 6), part('M72 26c8-16 24-18 36-14-3 14-14 22-34 20z', '#a6dc5e', '#3a8a3a', { thin: true }), part('M64 40C52 30 14 28 14 66c0 28 18 56 34 56 7 0 10-3 16-3s9 3 16 3c16 0 34-28 34-56 0-38-38-36-50-26z', '#ff7a68', '#a81a2a'), mark('M30 50c-8 8-7 28 0 40 4-2 4-8 2-16-3-10-2-18 5-26-2-2-5 0-7 2z', '#fff', 0.6)] },
  topic_imposibles: { parts: [stroke('M64 64c-11-15-22-24-34-24a24 24 0 0 0 0 48c12 0 23-9 34-24s22-24 34-24a24 24 0 0 1 0 48c-12 0-23-9-34-24z', INK, 27), stroke('M64 64c-11-15-22-24-34-24a24 24 0 0 0 0 48c12 0 23-9 34-24s22-24 34-24a24 24 0 0 1 0 48c-12 0-23-9-34-24z', '#a06bff', 18), stroke('M64 64c-11 15-22 24-34 24a24 24 0 0 1-24-24', '#5a2fc4', 18, 0.75), stroke('M30 40c12 0 23 9 34 24s22 24 34 24', '#ff8ad8', 18, 0.75), stroke('M17 50c4-6 10-8 16-7M84 50c4-5 10-8 16-7', '#fff', 5, 0.7), mark(star(64, 26, 12, 4, 4), '#ffe27a'), mark(star(92, 112, 8, 3, 4), '#ffe27a'), mark(star(34, 110, 7, 2.600, 4), '#ffe27a')] },
  topic_vida: { parts: [stroke('M88 62h8a14 14 0 0 1 0 30h-12', INK, 18), stroke('M88 62h8a14 14 0 0 1 0 30h-12', '#d9e6ee', 9), part('M14 48h78v44c0 18-11 28-29 28H43c-18 0-29-10-29-28z', '#fffaf0', '#a9bfd0'), part(circle(53, 49, 39, 9), '#8a5227', '#4a2410', { thin: true }), mark(circle(53, 48, 27, 4.500), '#c98a4a', 0.7), mark('M53 104c-14-9-19-15-19-22 0-6 5-10 10-10 4 0 7 2 9 6 2-4 5-6 9-6 5 0 10 4 10 10 0 7-5 13-19 22z', '#ff6f5c'), stroke('M36 32c-5-7 5-10 0-18M54 30c-5-8 5-12 0-20M72 32c-5-7 5-10 0-18', '#fff', 5, 0.6)] },

  // ---- Faces of the medals -------------------------------------------------------------------------
  medal_won: { parts: [part(star(64, 64, 62, 54, 16), '#ffe890', '#d27a14'), part(circle(64, 64, 47), '#ffd766', '#f0a22a', { thin: true }), stroke(circle(64, 64, 41), '#fff7d0', 2.500, 0.8)] },
  medal_rest: { parts: [part(star(64, 64, 62, 54, 16), '#8d7a68', '#4a3b30', { clear: 0.55 }), part(circle(64, 64, 47), '#6b5a4b', '#3b2e25', { thin: true, clear: 0.7 }), stroke(circle(64, 64, 41), '#d8c6b0', 2.500, 0.25)] }
};

// ---- Drawing -------------------------------------------------------------------------------------
let ids = 0;
const outline = p => p.group ? turned(p, outline({ d: p.d })) : p.flat || p.glow ? '' : `<path d="${p.d}" fill="${INK}" stroke="${INK}" stroke-width="${p.thin ? 5 : 9}" stroke-linejoin="round" fill-rule="evenodd"${p.clear ? ` opacity="${p.clear}"` : ''}/>`;
const turned = (p, body) => `<g transform="rotate(${p.turn.join(' ')})">${body}</g>`;

function draw(p) {
  if (p.glow) {
    const id = 'g' + ids++, [x, y, r] = p.glow;
    return `<radialGradient id="${id}"><stop offset="0" stop-color="${p.color}" stop-opacity="${p.alpha}"/><stop offset=".45" stop-color="${p.color}" stop-opacity="${p.alpha * 0.45}"/><stop offset="1" stop-color="${p.color}" stop-opacity="0"/></radialGradient><circle cx="${x}" cy="${y}" r="${r}" fill="url(#${id})"/>`;
  }
  if (p.flat) return p.width ? `<path d="${p.d}" fill="none" stroke="${p.color}" stroke-width="${p.width}" stroke-linecap="round" stroke-linejoin="round" opacity="${p.alpha}"/>` : `<path d="${p.d}" fill="${p.color}" fill-rule="evenodd" opacity="${p.alpha}"/>`;
  const id = 'p' + ids++, edge = p.thin ? 3 : 6;
  const body = `<linearGradient id="${id}f" x1="0" y1="0" x2=".25" y2="1"><stop offset="0" stop-color="${p.top}"/><stop offset="1" stop-color="${p.bottom}"/></linearGradient>
    <clipPath id="${id}c"><path d="${p.d}" clip-rule="evenodd"/></clipPath>
    ${outline({ ...p, group: null })}
    <g${p.clear ? ` opacity="${p.clear}"` : ''}><path d="${p.d}" fill="url(#${id}f)" fill-rule="evenodd"/>
    <g clip-path="url(#${id}c)">
      <path d="${p.d}" fill="none" stroke="#1a0a20" stroke-opacity=".3" stroke-width="${edge * 2.4}" transform="translate(${-edge * 0.55} ${-edge * 0.75})"/>
      <path d="${p.d}" fill="none" stroke="#fff" stroke-opacity=".55" stroke-width="${edge * 1.1}" transform="translate(${edge * 0.4} ${edge * 0.5})"/>
    </g></g>`;
  const inside = p.group ? p.group.map(draw).join('') : '';
  return p.group ? turned(p, body + inside) : body;
}

function svg(picture) {
  ids = 0;
  const solids = picture.parts.filter(p => !p.flat && !p.glow), back = picture.parts.map(outline).join('');
  const shape = solids.map(p => p.group ? turned(p, `<path d="${p.d}"/>`) : `<path d="${p.d}" clip-rule="evenodd"/>`).join('');
  // A wide clear glaze over the upper half, as on glass, only where there is something under it.
  return `<svg xmlns="http://www.w3.org/2000/svg" width="${SIZE}" height="${SIZE}" viewBox="-8 -8 144 144">
    <defs><filter id="soft" x="-20%" y="-20%" width="140%" height="140%"><feGaussianBlur stdDeviation="3"/></filter>
    <mask id="glass" maskUnits="userSpaceOnUse" x="-8" y="-8" width="144" height="144"><g fill="#fff" fill-rule="evenodd">${shape}</g></mask>
    <linearGradient id="shine" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#fff" stop-opacity=".3"/><stop offset="1" stop-color="#fff" stop-opacity=".04"/></linearGradient></defs>
    <g filter="url(#soft)" opacity=".38" transform="translate(0 4)">${back}</g>${back}
    ${picture.parts.map(draw).join('')}
    <g mask="url(#glass)"><path d="M-10 -10h150v44C104 60 34 62-10 46z" fill="url(#shine)"/></g></svg>`;
}

(async () => {
  const wanted = process.argv.slice(2);
  const browser = await chromium.launch();
  const page = await browser.newPage({ viewport: { width: SIZE, height: SIZE } });
  let count = 0;
  for (const [name, picture] of Object.entries(pictures)) {
    if (wanted.length && !wanted.includes(name)) continue;
    // The boons, the powers and what belongs to Trivia are many and are seen small.
    const size = /^(boon_|power_|fury|ember|help_|subject_)/.test(name) ? SIZE / 2 : SIZE;
    await page.setViewportSize({ width: size, height: size });
    await page.setContent(`<body style="margin:0;background:transparent">${svg(picture).replace(`width="${SIZE}" height="${SIZE}"`, `width="${size}" height="${size}"`)}</body>`);
    await page.screenshot({ path: path.join(out, 'pic_' + name + '.png'), omitBackground: true });
    count++;
  }
  await browser.close();
  console.log(count + ' pictures written to ' + out);
})();
