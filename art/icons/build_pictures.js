// Draws the coloured pictures of the interface: the four games, the cards of Memory,
// the boons and the medals. 512 px, with their own light and a clear glaze.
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
  // A light horse in front and the dark king behind it, with the embers that are still alive.
  chess: { ground: '#4a2414', parts: [
    glow(88, 44, 46, '#ff8a3c', 0.5),
    part('M84 4h9v8h9v9h-9v8h-9v-8h-9v-9h9z', '#ffd873', '#e0721f', { thin: true }),
    part('M88 26c22-6 34 6 29 22-4 11-12 14-13 27l4 22H68l4-22c-1-13-9-16-13-27-5-16 7-28 29-22z', '#544a56', '#1b151c'),
    part('M60 92h58c5 0 8 4 8 9v17c0 4-3 6-7 6H62c-4 0-7-3-7-7V98c0-4 2-6 5-6z', '#4c434f', '#151016'),
    stroke('M60 101h62', '#ff9a3d', 5),
    part('M16 100c0-20 22-26 22-42-9 7-18 13-26 11-9-1-14-11-9-19l21-27 2-19 15 11c30 0 47 20 47 48 0 14-4 23-4 37z', '#fffaf0', '#d9c4a0'),
    stroke('M46 24c17 5 28 19 28 41 0 12-3 21-4 33', '#b98a5a', 7, 0.8),
    mark(circle(36, 36, 5), '#3a2116'), mark(circle(37.500, 34.500, 1.700), '#fff'), stroke('M10 57l6-3', '#8d6a4a', 3.500),
    part('M10 98h76c5 0 8 4 8 9v11c0 5-3 8-8 8H10c-5 0-8-3-8-8v-11c0-5 3-9 8-9z', '#fff3dd', '#cfb68c'),
    stroke('M4 108h88', '#d0683f', 5)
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
  power_bolt: { parts: [glow(64, 64, 62, '#7ad0ff', 0.6), part('M78 4L24 70h30l-12 54 62-72H70z', '#eafaff', '#4aa8f0'), mark('M72 18L38 62h20l12-1 4-14z', '#fff', 0.7), part(small(bolt, 0.3, 90, 78), '#fff07a', '#f59a14', { thin: true })] },
  boon_lastbreath: { parts: [glow(64, 58, 60, '#ffd66b', 0.55), part('M64 118C34 96 14 76 14 50c0-18 13-32 30-32 9 0 16 5 20 12 4-7 11-12 20-12 17 0 30 14 30 32 0 26-20 46-50 68z', '#7a5a86', '#33203f'), part('M70 26L46 66h18l-8 34 34-44H70l10-26z', '#ffe58c', '#f0861a', { thin: true }), stroke('M16 24l-10-8M112 24l10-8M64 8V0', '#ffd66b', 6)] },
  boon_fox: { parts: [part('M12 10l30 20c14-6 30-6 44 0l30-20c4 26 2 44-6 60-8 20-26 38-46 50-20-12-38-30-46-50C10 54 8 36 12 10z', '#ff9a4c', '#c4481a'), mark('M18 20l18 13c-8 5-13 12-15 20-3-11-4-22-3-33zM110 20L92 33c8 5 13 12 15 20 3-11 4-22 3-33z', '#5a2410', 0.75), part('M22 66c16-2 30 6 42 24 12-18 26-26 42-24-8 22-24 40-42 52-18-12-34-30-42-52z', '#fff8ea', '#e6cfae', { thin: true }), mark(circle(44, 60, 6, 7), '#2a120a'), mark(circle(84, 60, 6, 7), '#2a120a'), mark(circle(46, 57.500, 2), '#fff'), mark(circle(86, 57.500, 2), '#fff'), mark('M55 100h18l-9 13z', '#2a120a')] },
  boon_keeneye: { parts: [part('M2 64c16-28 36-42 62-42s46 14 62 42c-16 28-36 42-62 42S18 92 2 64z', '#fffaf0', '#d9c4a0'), part(circle(64, 64, 30), '#8fe6d3', '#1f7a78', { thin: true }), mark(circle(64, 64, 15), '#0f2426'), part(star(76, 52, 15, 5.500, 4), '#ffe27a', '#f0861a', { thin: true })] },
  boon_sureblow: { parts: [part(circle(56, 72, 50), '#fffaf0', '#d9c4a0'), part(circle(56, 72, 36), '#ff7a62', '#b3262a', { thin: true }), part(circle(56, 72, 21), '#fffaf0', '#e3cfae', { thin: true }), mark(circle(56, 72, 8.500), '#c22f2c'), stroke('M57 71L104 24', INK, 15), stroke('M57 71L104 24', '#d79a5b', 7), part('M96 32l2-20 18-14 2 14 14 2-14 18z', '#8fe6d3', '#2f8f8a', { thin: true })] },
  boon_caltrops: { parts: [part('M68 2l8 56 46 46-54-30-52 34 42-50z', '#f1f6fb', '#6f8496'), mark('M68 14l2 46-34 34 26-38z', '#fff', 0.55), part('M26 72l4 24 20 20-24-12-22 14 17-22z', '#d5dfe8', '#5c7081', { thin: true }), part('M108 6l3 20 16 17-19-10-18 11 14-18z', '#d5dfe8', '#5c7081', { thin: true })] },
  boon_cook: { parts: [stroke('M44 36c-8-8 8-14 0-26M64 36c-8-8 8-16 0-30M84 36c-8-8 8-14 0-26', '#fff6ea', 6, 0.75), part('M4 62h16v14H4zM108 62h16v14h-16z', '#8a97a4', '#4c5864', { thin: true }), part('M14 56h100v30c0 20-12 34-32 34H46c-20 0-32-14-32-34z', '#c3ced8', '#56646f'), part(box(8, 44, 112, 16, 8), '#e6edf3', '#8494a2', { thin: true }), mark('M24 66h12v34c-8-6-12-14-12-24z', '#fff', 0.35), part(circle(76, 90, 14), '#ff7a62', '#b3262a', { thin: true }), stroke('M76 77c0-5 3-8 8-9', '#6fae2c', 5)] },
  boon_shove: { parts: [stroke('M98 34c10 18 10 46 0 64M114 22c14 26 14 62 0 88', INK, 13), stroke('M98 34c10 18 10 46 0 64M114 22c14 26 14 62 0 88', '#ffd66b', 6), part('M30 124V92L8 66c-6-9 5-17 12-9l12 12V28c0-9 13-9 13 0v-10c0-10 14-10 14 0v10c0-10 14-10 14 0v12c0-9 13-9 13 1v47c0 16-4 26-10 36z', '#ffdcae', '#d08a4c'), stroke('M45 28v32M59 28v30M73 38v22', '#8f5426', 3.500, 0.6), part(box(24, 106, 58, 20, 6), '#8b3a2c', '#4d1d18', { thin: true })] },
  boon_legblow: { parts: [part('M56 2h44l-6 52 2 34H54l4-38z', '#6f8bb0', '#33476a'), stroke('M76 8l-3 40 1 36', '#22324f', 4, 0.5), part('M50 80h50v12l20 10c6 3 8 8 8 14v8H46z', '#a4683a', '#54301a'), part('M44 114h84v10H44z', '#4a2c1a', '#26150c', { thin: true }), part(star(38, 58, 34, 15, 8), '#ffe27a', '#f0761a', { thin: true }), mark(star(38, 58, 17, 8, 8), '#fffbe0')] },
  boon_thickclothes: { parts: [part('M42 8l22 10 22-10 34 20-10 44-14-6v56H32V66l-14 6L8 28z', '#d79a52', '#74441f'), mark('M42 8l22 44 22-44-22 10z', '#4a2a16', 0.7), stroke('M64 52v68', '#3a1e0e', 5, 0.7), stroke('M36 74h24M68 74h24M36 94h24M68 94h24', '#5a3318', 4, 0.6), part('M40 4l24 26L52 42 30 14zM88 4L64 30l12 12 22-28z', '#fff2dc', '#cdb48c', { thin: true })] },
  boon_firstaid: { parts: [{ ...part(box(2, 42, 124, 44, 22), '#ffd9b0', '#d29058'), turn: [-40, 64, 64], group: [part(box(42, 46, 44, 36, 7), '#fffaf0', '#ecd3b0', { thin: true }), ...[[18, 56], [30, 64], [18, 72], [110, 56], [98, 64], [110, 72]].map(([x, y]) => mark(circle(x, y, 3.200), '#9c5a2c', 0.65)), mark(box(52, 55, 24, 5, 2), '#d9b98e', 0.8), mark(box(52, 67, 24, 5, 2), '#d9b98e', 0.8)] }] },
  boon_adrenaline: { parts: [part('M64 118C28 92 6 70 6 43 6 23 20 9 38 9c12 0 21 6 26 16 5-10 14-16 26-16 18 0 32 14 32 34 0 27-22 49-58 75z', '#ff6f5c', '#a3142f'), mark('M20 42c1-11 8-18 18-18 5 0 8 2 8 5 0 5-8 5-13 10s-5 13-9 13c-4 0-5-5-4-10z', '#fff', 0.6), stroke('M6 68h26l10-20 16 42 16-58 12 36h36', INK, 13), stroke('M6 68h26l10-20 16 42 16-58 12 36h36', '#fff4b8', 6.500)] },
  boon_gatherer: { parts: [{ ...part(box(20, 24, 26, 60, 6), '#b57a45', '#5b3218', { thin: true }), turn: [-14, 33, 54], group: [] }, part(circle(66, 42, 24), '#c9d3dc', '#6a7884', { thin: true }), part(small(leaf, 0.5, 66, 6), '#c8f58a', '#4d8a34', { thin: true }), part('M6 58h116l-14 58c-1 5-4 8-9 8H29c-5 0-8-3-9-8z', '#d9a35c', '#7a4a20'), stroke('M10 76h108M15 96h98M36 60l8 62M64 60v62M92 60l-8 62', '#5a3216', 4, 0.55), part(box(2, 52, 124, 14, 7), '#eec07e', '#a06a30', { thin: true })] },
  boon_pickup: { parts: [part('M64 2l7 9 11-4 3 11 12 1-2 12 10 6-7 9 5 11-11 4 0 12-12-2-6 10-10-6-10 6-6-10-12 2 0-12-11-4 5-11-7-9 10-6-2-12 12-1 3-11 11 4z', '#c9d3dc', '#62717e'), mark(circle(64, 38, 13), '#2a1a12'), part('M2 88c18-16 36-16 54-7h24c12 0 12 15 0 15H60l26 1 22-15c10-6 18 5 10 13l-30 28c-4 4-8 5-13 5H2z', '#ffdcae', '#d08a4c'), stroke('M56 96h26', '#8f5426', 3.500, 0.55), stroke('M20 26v26M12 44l8 9 8-9M108 26v26M100 44l8 9 8-9', '#ffd66b', 6)] },
  boon_masterblow: { parts: [part(star(64, 64, 62, 38, 12), '#ffe27a', '#ee7a1a'), mark(star(64, 64, 42, 27, 12), '#fff7c8', 0.75), part(small('M112 6c6 30-6 58-34 80L54 62C70 40 86 18 112 6z', 0.92, 6, 4), '#f4fbff', '#7f9fb8'), part(small('M36 62l30 30-10 10-30-30z', 0.92, 6, 4), '#ff8a5c', '#b3362a', { thin: true }), part(small('M36 82l10 10-24 28-14-14z', 0.92, 6, 4), '#a86a3a', '#5a3018')] },
  boon_trapmaster: { parts: [part('M4 70a60 44 0 0 1 120 0l-12 4L100 52l-8 20-12-26-8 24-8-28-8 28-8-24-12 26-8-20-12 22z', '#d5dfe8', '#6a7e8f'), part('M4 78l12-4 12 22 8-20 12 26 8-24 8 28 8-28 8 24 12-26 8 20 12-22 12 4a60 44 0 0 1-120 0z', '#c3d0db', '#50636f'), part(circle(64, 74, 14, 9), '#ffd66b', '#c9741a', { thin: true })] },
  boon_bearstrength: { parts: [part(circle(26, 28, 20), '#8a5a38', '#4e2e1a'), part(circle(102, 28, 20), '#8a5a38', '#4e2e1a'), mark(circle(26, 29, 10), '#d99a6a'), mark(circle(102, 29, 10), '#d99a6a'), part('M64 12c34 0 54 22 54 52 0 34-24 58-54 58S10 98 10 64c0-30 20-52 54-52z', '#a26c44', '#55331e'), part(circle(64, 88, 30, 25), '#f0cfa4', '#c1905c', { thin: true }), mark(circle(42, 56, 6.500), '#241009'), mark(circle(86, 56, 6.500), '#241009'), mark(circle(44, 53.500, 2.200), '#fff'), mark(circle(88, 53.500, 2.200), '#fff'), mark('M50 74h28c0 9-6 15-14 15s-14-6-14-15z', '#2a120a'), stroke('M64 88v8M50 101c8 6 20 6 28 0M28 44l18-2M100 44l-18-2', '#2a120a', 4)] },
  boon_fieldmedic: { parts: [stroke('M44 38V24c0-6 4-10 10-10h20c6 0 10 4 10 10v14', INK, 17), stroke('M44 38V24c0-6 4-10 10-10h20c6 0 10 4 10 10v14', '#e6edf3', 8), part(box(6, 34, 116, 86, 14), '#8fd08a', '#2f6d45'), mark(box(6, 62, 116, 6), '#1f4a30', 0.4), part(circle(64, 80, 28), '#fffaf0', '#dcd2bc', { thin: true }), part(small('M64 118C28 92 6 70 6 43 6 23 20 9 38 9c12 0 21 6 26 16 5-10 14-16 26-16 18 0 32 14 32 34 0 27-22 49-58 75z', 0.3, 44.800, 62.500), '#ff8a7a', '#c01f45', { thin: true })] },
  fury: { parts: [stroke('M64 4v14M22 16l9 13M106 16l-9 13M4 48l14 4M124 48l-14 4', '#ffd66b', 8), part(box(38, 92, 54, 34, 8), '#8b3a2c', '#4d1d18'), part('M22 58c0-10 6-16 15-16h2c3-7 17-8 21-1 4-7 17-7 21 1 5-5 18-3 21 6 6 3 8 8 8 14v16c0 17-12 28-29 28H50c-17 0-28-11-28-28z', '#ffdcae', '#d08a4c'), stroke('M41 44v24M61 43v24M81 45v23', '#8f5426', 4, 0.6), part('M24 74c0-8 5-13 13-13h30c11 0 11 17 0 17H52c4 4 5 9 4 15l-22 2c-6-5-10-12-10-21z', '#ffe6c2', '#d99658', { thin: true })] },
  ember: { parts: [glow(64, 64, 62, '#ff8a2e', 0.9), part(star(64, 64, 46, 20, 4), '#fff3b0', '#ff8a1e'), mark(circle(64, 64, 11), '#fffbe6')] },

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
    // The improvements and the powers are many and are seen small.
    const size = /^(boon_|power_|fury|ember)/.test(name) ? SIZE / 2 : SIZE;
    await page.setViewportSize({ width: size, height: size });
    await page.setContent(`<body style="margin:0;background:transparent">${svg(picture).replace(`width="${SIZE}" height="${SIZE}"`, `width="${size}" height="${size}"`)}</body>`);
    await page.screenshot({ path: path.join(out, 'pic_' + name + '.png'), omitBackground: true });
    count++;
  }
  await browser.close();
  console.log(count + ' pictures written to ' + out);
})();
