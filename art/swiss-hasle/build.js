// Builds the deck swiss-hasle: node art/swiss-hasle/build.js decks/swiss-hasle <folder with hasle1.jpg and hasle2.jpg>
// Kings, Ober and Under come from the three pictures of the image AI beside this file, all other cards straight from the two photos of the
// museum, which are not here: README.md. Needs ffmpeg and Edge, and one to two minutes.
// The app shows a card at most 112 pixels wide, so 400 are enough for every screen. So many fine lines weigh: quality 90 would be 2 MB, and
// the eye sees no difference to 75.
const fs = require('fs'), os = require('os'), path = require('path');
const { execFileSync: run, execFile } = require('child_process');
// The photo cards are worked on by several copies of this script at once; a copy gets its cards and the folder from outside.
const mine = process.env.CARDS?.split(' ');
const here = __dirname, [out, photos] = process.argv.slice(2).map((p) => path.resolve(p)), tmp = process.env.CARDS_IN ?? fs.mkdtempSync(path.join(os.tmpdir(), 'deck-'));
const EDGE = 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe';
const SCALE = 1.44; // a card is drawn as 400 x 625 and saved as 576 x 900
const ffmpeg = (...a) => run('ffmpeg', ['-v', 'error', '-y', ...a], { maxBuffer: 1e9 });
const load = (f) => {
  const [w, h] = run('ffprobe', ['-v', 'error', '-show_entries', 'stream=width,height', '-of', 'csv=p=0', f]).toString().trim().split(',').map(Number);
  return { w, h, d: ffmpeg('-i', f, '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-') };
};

// --- the cards from the photos -------------------------------------------------------------------------------------
// Frame corners (top left, top right, bottom left, bottom right) as read on a view 1600 wide, photo and first row of that view;
// t, l: this side is cut off in the photo.
const V = {
  'hearts-10': [1, 0, -16, 8, 250, 2, -6, 449, 264, 441, 'tl'], 'hearts-ace': [1, 0, 317, -20, 584, -12, 305, 419, 578, 432, 't'],
  'hearts-6': [1, 0, 627, -4, 899, 0, 614, 432, 888, 437, 't'], 'hearts-7': [1, 0, 961, 4, 1234, 12, 944, 432, 1213, 446, 't'],
  'hearts-8': [1, 0, 1283, -12, 1558, -4, 1266, 418, 1543, 431, 't'],
  'spades-10': [2, 0, -10, 8, 264, -6, 10, 434, 283, 416, 'tl'], 'spades-ace': [2, 0, 316, -12, 598, -14, 330, 428, 604, 426, 't'],
  'spades-6': [2, 0, 637, -10, 913, -8, 630, 426, 910, 428, 't'], 'spades-7': [2, 0, 957, -8, 1240, -8, 948, 428, 1234, 430, 't'],
  'spades-8': [2, 0, 1285, -4, 1572, -8, 1297, 433, 1574, 430, 't'],
  'diamonds-10': [1, 1200, 6, 12, 278, 15, -6, 463, 266, 468, 'l'], 'diamonds-ace': [1, 1200, 325, 22, 594, 30, 308, 465, 578, 470, ''],
  'diamonds-6': [1, 1200, 655, 25, 920, 33, 637, 466, 905, 474, ''], 'diamonds-7': [1, 1200, 985, 27, 1252, 40, 967, 470, 1237, 475, ''],
  'diamonds-8': [1, 1200, 1312, 14, 1582, 28, 1290, 466, 1567, 474, ''],
  'clubs-10': [2, 1200, 4, 54, 278, 51, 6, 498, 280, 491, 'l'], 'clubs-ace': [2, 1200, 312, 48, 585, 44, 318, 489, 590, 489, ''],
  'clubs-6': [2, 1200, 632, 48, 906, 53, 628, 491, 902, 499, ''], 'clubs-7': [2, 1200, 960, 46, 1233, 41, 958, 491, 1231, 493, ''],
  'clubs-8': [2, 1200, 1280, 54, 1553, 44, 1290, 493, 1565, 489, ''],
};
// The nines lie free; their outer corners were read on a preview 1150 high.
const NINES = {
  'hearts-9': [1, 53, 276, 237, 279, 54, 556, 237, 556], 'spades-9': [2, 50, 267, 233, 266, 48, 553, 230, 553],
  'clubs-9': [2, 76, 857, 257, 854, 80, 1140, 261, 1137], 'diamonds-9': [1, 51, 857, 236, 851, 58, 1138, 243, 1131],
};
const photo = { 1: load(path.join(photos, 'hasle1.jpg')), 2: load(path.join(photos, 'hasle2.jpg')) };
const light = (p, x, y) => {
  const u = Math.round(x), v = Math.round(y);
  if (u < 0 || v < 0 || u >= p.w || v >= p.h) return 255;
  const i = 3 * (v * p.w + u);
  return 0.3 * p.d[i] + 0.59 * p.d[i + 1] + 0.11 * p.d[i + 2];
};
// The frame is the darkest straight line near a-b, searched from..to along the inward normal n.
function line(p, a, b, n, from, to) {
  let best = [-1];
  const dark = [];
  for (let s = 0; s < 90; s++) {
    const t = 0.1 + (0.8 * s) / 89, x = a[0] + (b[0] - a[0]) * t, y = a[1] + (b[1] - a[1]) * t;
    if (x < 1 || y < 1 || x > p.w - 2 || y > p.h - 2) continue;
    const row = [];
    for (let d = from; d < to; d++) row.push(Math.max(0, 1 - light(p, x + n[0] * d, y + n[1] * d) / 150));
    dark.push([t, row]);
  }
  for (let i = 1; i < to - from - 1; i++)
    for (let j = Math.max(1, i - 14); j < Math.min(to - from - 1, i + 15); j++) {
      let sum = 0;
      for (const [t, row] of dark) { const q = Math.round(i + (j - i) * t); sum += Math.min(0.6, Math.max(row[q - 1] ?? 0, row[q] ?? 0, row[q + 1] ?? 0)); }
      if (sum > best[0]) best = [sum, i + from, j + from];
    }
  return { l: [[a[0] + n[0] * best[1], a[1] + n[1] * best[1]], [b[0] + n[0] * best[2], b[1] + n[1] * best[2]]], sure: best[0] / (0.6 * dark.length) };
}
const cross = ([a, b], [c, d]) => {
  const e = [b[0] - a[0], b[1] - a[1]], f = [d[0] - c[0], d[1] - c[1]], t = ((c[0] - a[0]) * f[1] - (c[1] - a[1]) * f[0]) / (e[0] * f[1] - e[1] * f[0]);
  return [a[0] + e[0] * t, a[1] + e[1] * t];
};
const unit = (a, b) => { const l = Math.hypot(b[0] - a[0], b[1] - a[1]); return [(b[0] - a[0]) / l, (b[1] - a[1]) / l]; };
const moved = ([a, b], [x, y], s) => [[a[0] + x * s, a[1] + y * s], [b[0] + x * s, b[1] + y * s]];
const FW = 346, FH = 568; // size of a frame in the photos
const found = {};
function frame(name, n, P, missing, from, to) {
  const p = photo[n], down = unit(P[0], P[2]), right = unit(P[0], P[1]), up = [-down[0], -down[1]], left = [-right[0], -right[1]];
  const side = (a, b, dir) => { const r = line(p, a, b, dir, from, to); (found[name] ??= []).push(r.sure.toFixed(2)); return r.l; };
  const B = side(P[2], P[3], up), R = side(P[1], P[3], left);
  const T = missing.includes('t') ? moved(B, up, FH) : side(P[0], P[1], down), L = missing.includes('l') ? moved(R, left, FW) : side(P[0], P[2], right);
  return [cross(T, L), cross(T, R), cross(B, L), cross(B, R)];
}
const W = 690, H = 1136; // twice the size of the photo: lines stay smooth when colours are snapped
const INK = [[255, 255, 255], [18, 16, 18], [252, 232, 40], [228, 34, 28], [62, 138, 206], [26, 112, 54]];
const SEEN = [[1, 1, 1], [0.08, 0.08, 0.08], [0.96, 0.84, 0.16], [0.8, 0.13, 0.08], [0.2, 0.42, 0.6], [0.06, 0.28, 0.14]];
function photoCard(name, n, q, file) {
  const p = photo[n], o = Buffer.alloc(3 * W * H), m = 0.015, my = 0.01, gone = new Uint8Array(W * H);
  for (let v = 0; v < H; v++)
    for (let u = 0; u < W; u++) {
      const s = m + ((u + 0.5) / W) * (1 - 2 * m), t = my + ((v + 0.5) / H) * (1 - 2 * my), at = (k) => (q[0][k] * (1 - s) + q[1][k] * s) * (1 - t) + (q[2][k] * (1 - s) + q[3][k] * s) * t;
      const x = at(0), y = at(1), x0 = Math.floor(x), y0 = Math.floor(y), fx = x - x0, fy = y - y0;
      if (x0 < 3 || y0 < 3 || x0 > p.w - 4 || y0 > p.h - 4) { gone[v * W + u] = 1; continue; }
      for (let k = 0; k < 3; k++) {
        const g = (a, b) => p.d[3 * ((y0 + b) * p.w + x0 + a) + k];
        o[3 * (v * W + u) + k] = Math.round((g(0, 0) * (1 - fx) + g(1, 0) * fx) * (1 - fy) + (g(0, 1) * (1 - fx) + g(1, 1) * fx) * fy);
      }
    }
  // what the photo cuts off is taken from the other half, turned around
  for (let i = 0; i < W * H; i++) if (gone[i]) { const j = W * H - 1 - i; for (let k = 0; k < 3; k++) o[3 * i + k] = gone[j] ? 235 : o[3 * j + k]; }
  const raw = path.join(tmp, `${name}.rgb`);
  if (/^(hearts|spades)-[678]$/.test(name)) for (let v = 0; v < H * (name.endsWith('6') ? 0.085 : 0.067); v++) for (let u = 0; u < W * 0.115; u++) o.copy(o, 3 * (v * W + u), 3 * (W * H - 1 - v * W - u), 3 * (W * H - 1 - v * W - u) + 3);
  // so is the tip of the top tulip
  if (name === 'hearts-8') for (let v = 0; v < H * 0.108; v++) for (let half = v < H * 0.06 ? 0.085 : v < H * 0.078 ? 0.07 : 0.045, u = Math.round(W * (0.5 - half)); u < W * (0.5 + half); u++) o.copy(o, 3 * (v * W + u), 3 * (W * H - 1 - v * W - u), 3 * (W * H - 1 - v * W - u) + 3);
  // the lower bell on the ace is stained
  if (name === 'diamonds-ace') for (let i = W * Math.ceil(H * 0.66); i < W * H; i++) o.copy(o, 3 * i, 3 * (W * H - 1 - i), 3 * (W * H - 1 - i) + 3);
  fs.writeFileSync(raw, o);
  const d = ffmpeg('-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', `${W}x${H}`, '-i', raw, '-vf', 'format=gbrp,bilateral=sigmaS=3:sigmaR=0.13:planes=7,format=rgb24', '-f', 'rawvideo', '-');
  const pale = [[], [], []];
  for (let i = 0; i < W * H; i += 11) if (d[3 * i] > 195 && d[3 * i + 2] > 125) for (let k = 0; k < 3; k++) pale[k].push(d[3 * i + k]);
  const paper = pale.map((a) => a.sort((x, y) => x - y)[Math.floor(a.length / 2)]);
  for (let i = 0; i < W * H; i++) {
    const a = [0, 1, 2].map((k) => Math.min(1, Math.max(0, (d[3 * i + k] / paper[k] - 0.13) / 0.78)));
    // nearest ink, mixed with the second nearest only where a pixel lies between two
    const far = SEEN.map((c) => Math.hypot((a[0] - c[0]) * 1.0, (a[1] - c[1]) * 1.2, (a[2] - c[2]) * 0.8));
    if (/^spades-[6789]$/.test(name) || Math.max(...a) - Math.min(...a) < 0.15) far.fill(9, 2);
    if (/^(spades|diamonds)/.test(name) || a[2] > a[1]) far[5] = 9; // green only where leaves and acorns are
    let b = 0, c = 1;
    for (let j = 0; j < far.length; j++) if (far[j] < far[b]) b = j;
    c = b === 0 ? 1 : 0;
    for (let j = 0; j < far.length; j++) if (j !== b && far[j] < far[c]) c = j;
    const mix = Math.max(0, Math.min(0.5, (far[b] / (far[b] + far[c] + 1e-6) - 0.34) * 3.1));
    for (let k = 0; k < 3; k++) o[3 * i + k] = Math.round(INK[b][k] * (1 - mix) + INK[c][k] * mix);
  }
  const rest = { 'hearts-ace': [0.03, 0.8], 'hearts-10': [0.035, 0.95] }[name]; // left of the old frame at the lower left
  if (rest) for (let v = Math.round(H * rest[1]); v < H; v++) o.fill(255, 3 * v * W, 3 * (v * W + Math.round(W * rest[0])));
  specks(o, W, H, 46, true);
  fs.writeFileSync(raw, o);
  ffmpeg('-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', `${W}x${H}`, '-i', raw, '-frames:v', '1', file);
}
// Small spots that lie free on the paper go.
function specks(o, w, h, size, stains) {
  const n = w * h, white = new Uint8Array(n), seen = new Uint8Array(n);
  for (let i = 0; i < n; i++) white[i] = Math.min(o[3 * i], o[3 * i + 1], o[3 * i + 2]) > 228 ? 1 : 0;
  for (let i = 0; i < n; i++) {
    if (white[i] || seen[i]) continue;
    const cells = [], open = [i]; seen[i] = 1;
    while (open.length) { const e = open.pop(); cells.push(e); for (const k of [e % w ? e - 1 : -1, (e + 1) % w ? e + 1 : -1, e - w, e + w]) if (k >= 0 && k < n && !seen[k] && !white[k]) { seen[k] = 1; open.push(k); } }
    let drop = cells.length < size;
    if (!drop && stains) {
      // stains are colour without a black line; what lies wholly in a corner is left of the old frame
      const dark = cells.length < 1500 && cells.filter((e) => o[3 * e] < 90 && o[3 * e + 1] < 90).length;
      const xs = cells.length < 1500 ? cells.map((e) => Math.min(e % w, w - 1 - (e % w))) : [99], ys = cells.length < 1500 ? cells.map((e) => Math.min(Math.floor(e / w), h - 1 - Math.floor(e / w))) : [99];
      drop = (cells.length < 1500 && dark < cells.length * 0.06) || (Math.max(...xs) < 30 && Math.max(...ys) < 30);
    }
    if (drop) for (const e of cells) o.fill(255, 3 * e, 3 * e + 3);
  }
}
if (mine) for (const [name, [n, row, ...c]] of Object.entries(V).filter(([name]) => mine.includes(name))) {
  const k = photo[n].w / 1600, P = [0, 1, 2, 3].map((i) => [c[2 * i] * k, c[2 * i + 1] * k + row]);
  photoCard(name, n, frame(name, n, P, c[8], -24, 27), path.join(tmp, `${name}.png`));
}
if (mine) for (const [name, [n, ...c]] of Object.entries(NINES).filter(([name]) => mine.includes(name))) {
  const k = 2500 / 1150, P = [0, 1, 2, 3].map((i) => [c[2 * i] * k, c[2 * i + 1] * k]);
  photoCard(name, n, frame(name, n, P, '', -2, 52), path.join(tmp, `${name}.png`));
}
if (mine) console.log(Object.entries(found).map(([k, v]) => `${k} ${v.join('/')}`).join('\n'));
else {
  const names = [...Object.keys(V), ...Object.keys(NINES)], hands = Math.max(2, Math.min(8, Math.floor(os.cpus().length / 2)));
  Promise.all([...Array(hands)].map((_, i) => new Promise((done, failed) => execFile(process.execPath, [__filename, out, photos], { env: { ...process.env, CARDS: names.filter((_, j) => j % hands === i).join(' '), CARDS_IN: tmp } },
    (error, text, errors) => (error ? failed(new Error(errors)) : done(text.trim()))))))
    .then((texts) => { console.log(texts.join('\n')); finish(); });
}

function finish() {

// --- kings, Ober and Under -----------------------------------------------------------------------------------------
const SUITS = ['hearts', 'spades', 'clubs', 'diamonds']; // Rosen, Schilten, Eicheln, Schellen: the order on the sheets
// Where the label began on the old card, in parts of the width, and its baseline in parts of the height.
const COURT = {
  king: ['kings', 'KÖNIG', [0.06, 0.03, 0.26, 0.375]], queen: ['ober', 'OBER', [0.115, 0.045, 0.045, 0.255]], jack: ['under', 'UNDER', [0.045, 0.045, 0.03, 0.14]],
};
for (const [rank, [file]] of Object.entries(COURT)) {
  const all = load(path.join(here, `${file}.jpg`)), k = all.w / 2520, w = Math.round(600 * k), h = Math.round(920 * k), y = Math.round(80 * k);
  SUITS.forEach((suit, i) => {
    const x = Math.round((15 + 630 * i) * k), b = Buffer.alloc(3 * w * h);
    for (let v = 0; v < h; v++) all.d.copy(b, 3 * v * w, 3 * ((y + v) * all.w + x), 3 * ((y + v) * all.w + x + w));
    for (let e = 0; e < w * h; e++) if (Math.min(b[3 * e], b[3 * e + 1], b[3 * e + 2]) > 232) b.fill(255, 3 * e, 3 * e + 3);
    if (rank === 'king' && suit === 'diamonds')
      // the template had cut the tips of the lower crown
      for (let v = Math.floor(h * 0.925); v < h; v++) for (let u = Math.floor(w * 0.05); u < w * 0.47; u++) {
        const e = 3 * (v * w + u), f = 3 * ((h - 1 - v) * w + (w - 1 - u));
        for (let c = 0; c < 3; c++) b[e + c] = Math.min(b[e + c], b[f + c]);
      }
    specks(b, w, h, 14);
    fs.writeFileSync(path.join(tmp, 'raw.rgb'), b);
    ffmpeg('-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', `${w}x${h}`, '-i', path.join(tmp, 'raw.rgb'), '-frames:v', '1', path.join(tmp, `${suit}-${rank}.png`));
  });
}

// --- the cards -----------------------------------------------------------------------------------------------------
const X = 24, FRAME = 352, HIGH = (FRAME * FH) / FW, Y = (625 - HIGH) / 2; // the frame keeps the proportions of the old one
const px = X + FRAME * 0.015, py = Y + HIGH * 0.01, pw = FRAME * 0.97, ph = HIGH * 0.98;
// Only the lower label: in the upper corner the app writes its own, and crumbs of this one would stick out below it.
const turned = (x) => `<g transform="rotate(180 200 312.5)">${x}</g>`;
const serif = "font-family=\"'Times New Roman',serif\" font-weight=\"700\" fill=\"#111\"";
const ring = `<rect x="${X}" y="${Y}" width="${FRAME}" height="${HIGH}" rx="17" fill="none" stroke="#111" stroke-width="2"/>`;
const card = (name, more = '') => `<rect width="400" height="625" fill="#fff"/><clipPath id="${name}"><rect x="${X}" y="${Y}" width="${FRAME}" height="${HIGH}" rx="17"/></clipPath><g clip-path="url(#${name})"><image href="${name}.png" x="${px}" y="${py}" width="${pw}" height="${ph}" preserveAspectRatio="none"/></g>${more}${ring}`;
// The name of the old factory gives way to that of the game.
const MORE = {
  'spades-ace': `<rect x="72" y="275" width="256" height="76" rx="30" fill="#fff"/><text x="200" y="326" font-size="40" text-anchor="middle" ${serif}>Sidi Barrani</text>`,
  'diamonds-ace': `<ellipse cx="197" cy="314" rx="134" ry="61" fill="#fff"/><text x="198" y="308" font-size="33" text-anchor="middle" ${serif}>SIDI</text><text x="198" y="342" font-size="33" text-anchor="middle" ${serif}>BARRANI</text>`,
};
const petals = [...Array(12)].map((_, i) => `<ellipse cy="-44" rx="11" ry="30" transform="rotate(${i * 30})" fill="none" stroke="#fff" stroke-width="4"/>`).join('');
const back = `<defs><pattern id="p" x="40" y="40.5" width="32" height="32" patternUnits="userSpaceOnUse"><path d="M16 2 30 16 16 30 2 16Z" fill="none" stroke="#fff" stroke-width="2.4"/><circle cx="16" cy="16" r="3.6" fill="#fff"/></pattern></defs><rect width="400" height="625" fill="#fff"/><rect x="16" y="16" width="368" height="593" rx="16" fill="#a51c26"/><rect x="40" y="40.5" width="320" height="544" fill="url(#p)"/><rect x="31" y="31" width="338" height="563" rx="8" fill="none" stroke="#fff" stroke-width="4"/><g transform="translate(200 312.5)"><circle r="92" fill="#a51c26" stroke="#fff" stroke-width="5"/>${petals}<circle r="12" fill="#fff"/></g>`;
const cards = [['back', back]];
for (const suit of ['hearts', 'spades', 'diamonds', 'clubs']) {
  for (const r of ['6', '7', '8', '9', '10', 'ace']) cards.push([`${suit}-${r}`, card(`${suit}-${r}`, MORE[`${suit}-${r}`])]);
  for (const [rank, [, label, at]] of Object.entries(COURT)) {
    const x = px + pw * at[SUITS.indexOf(suit)];
    cards.push([`${suit}-${rank}`, card(`${suit}-${rank}`, turned(`<text x="${x}" y="${Y + 28}" font-size="29" ${serif} textLength="${label.length * 17.5}" lengthAdjust="spacingAndGlyphs">${label}</text>`))]);
  }
}
const page = path.join(tmp, 'deck.html'), sheet = path.join(tmp, 'deck.png');
fs.writeFileSync(page, `<!doctype html><meta charset="utf-8"><style>body{margin:0;width:3600px;display:flex;flex-wrap:wrap}svg{width:400px;height:625px;display:block}</style>${cards.map((c) => `<svg viewBox="0 0 400 625">${c[1]}</svg>`).join('')}`);
run(EDGE, ['--headless=new', '--disable-gpu', '--no-first-run', '--allow-file-access-from-files', `--user-data-dir=${path.join(tmp, 'edge')}`, '--hide-scrollbars', `--force-device-scale-factor=${SCALE}`, '--window-size=3600,3125', `--screenshot=${sheet}`, `file:///${page.replaceAll('\\', '/')}`], { stdio: 'ignore' });
ffmpeg('-i', sheet, '-vf', 'format=rgb24,untile=9x5,scale=400:625:flags=lanczos', '-fps_mode', 'passthrough', '-frames:v', String(cards.length), '-c:v', 'libwebp', '-quality', '75', '-pix_fmt', 'yuv420p', path.join(tmp, 'card-%02d.webp'));
fs.mkdirSync(out, { recursive: true });
cards.forEach(([name], i) => fs.copyFileSync(path.join(tmp, `card-${String(i + 1).padStart(2, '0')}.webp`), path.join(out, `${name}.webp`)));
console.log(`${cards.length} pictures in ${out}`);
}
