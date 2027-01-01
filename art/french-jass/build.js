// Builds the deck french-jass from the three pictures beside this file: node art/french-jass/build.js decks/french-jass
// Needs ffmpeg and Edge. The app shows a card at most 112 pixels wide, so 400 are enough for every screen.
const fs = require('fs'), os = require('os'), path = require('path');
const { execFileSync: run } = require('child_process');
const here = __dirname, out = path.resolve(process.argv[2]), tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'deck-'));
const EDGE = 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe';
const RED = '#d8121f', INK = '#111', SCALE = 1.44; // a card is drawn as 400 x 625 and saved as 576 x 900
const ffmpeg = (...a) => run('ffmpeg', ['-v', 'error', '-y', ...a], { maxBuffer: 1e9 });

// Name, picture, left, top and height of each half in its picture; all are 504 wide.
const FIGURES = [
  ['kh', 'kings', 28, 24, 408], ['ks', 'kings', 588, 24, 408], ['kd', 'kings', 27, 470, 408], ['kc', 'kings', 588, 470, 408],
  ['qh', 'queens', 28, 22, 408], ['qs', 'queens', 588, 17, 408], ['qd', 'queens', 31, 464, 418], ['qc', 'queens', 588, 466, 416],
  ['jh', 'jacks', 28, 22, 408], ['js', 'jacks', 588, 19, 408], ['jd', 'jacks', 28, 474, 408], ['jc', 'jacks', 587, 465, 417],
];
// Areas that get another colour than in the picture: the ribbon of the queen of spades, cuffs and belt of the jack of spades.
// range: how much lighter than black a spot has to be to get the full colour.
const js = (p) => p.map(([x, y]) => [x / 3 + 588, y / 3 + 266]);
const RECOLOUR = [
  ['queens', [255, 255, 255], 0.5, [[888, 150], [905, 145], [925, 150], [935, 190], [940, 250], [935, 285], [915, 294], [898, 288], [890, 262], [892, 200]]],
  ['jacks', [250, 214, 60], 0.7, js([[345, 290], [385, 342], [450, 377], [530, 432], [590, 486], [252, 486], [252, 440], [300, 360], [318, 308]])],
  ['jacks', [250, 214, 60], 0.7, js([[1288, 150], [1352, 140], [1358, 330], [1347, 424], [1318, 416], [1290, 422], [1250, 402], [1203, 362], [1203, 300], [1192, 274], [1250, 246], [1290, 195]])],
  ['jacks', [37, 126, 195], 0.26, js([[594, 486], [552, 438], [640, 394], [780, 374], [900, 384], [982, 420], [1052, 486]])],
];
const SUITS = {
  h: ['hearts', '<path d="M0 44C-8 24-48 10-48-15A24.5 24.5 0 0 1 0-22 24.5 24.5 0 0 1 48-15C48 10 8 24 0 44Z"/>'],
  s: ['spades', '<path d="M0-46C8-22 46-10 46 14A22 22 0 0 1 5 24Q6 38 14 46H-14Q-6 38-5 24A22 22 0 0 1-46 14C-46-10-8-22 0-46Z"/>'],
  d: ['diamonds', '<path d="M0-48Q17-19 44 0 17 19 0 48-17 19-44 0-17-19 0-48Z"/>'],
  c: ['clubs', '<circle cy="-25" r="20"/><circle cx="-26" cy="9" r="20"/><circle cx="26" cy="9" r="20"/><path d="M-9-12H9L8 2 14-2V16L6 12Q5 32 12 46H-12Q-5 32-6 12L-14 16V-2L-8 2Z"/>'],
};
// The large symbol on a court card keeps clear of hats, feathers, flowers and the shield.
const PLACE = { jh: [67, 100, 0.8], jd: [80, 124, 0.84], js: [74, 96, 0.84], qc: [74, 92, 0.84] };

const inside = (p, u, v) => {
  let r = false;
  for (let i = 0, j = p.length - 1; i < p.length; j = i++) {
    const [xi, yi] = p[i], [xj, yj] = p[j];
    if (yi > v !== yj > v && u < ((xj - xi) * (v - yi)) / (yj - yi) + xi) r = !r;
  }
  return r;
};
const pictures = {};
for (const name of ['kings', 'queens', 'jacks']) {
  const file = path.join(here, `${name}.jpg`);
  const [w, h] = run('ffprobe', ['-v', 'error', '-show_entries', 'stream=width,height', '-of', 'csv=p=0', file]).toString().trim().split(',').map(Number);
  pictures[name] = { w, h, rgb: Buffer.from(ffmpeg('-i', file, '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-')) };
}
for (const [name, colour, range, area] of RECOLOUR) {
  const { w, h, rgb } = pictures[name];
  for (let v = 0; v < h; v++)
    for (let u = 0; u < w; u++) {
      if (!inside(area, u + 0.5, v + 0.5)) continue;
      const i = 3 * (v * w + u), light = (0.3 * rgb[i] + 0.59 * rgb[i + 1] + 0.11 * rgb[i + 2]) / 255;
      const t = Math.min(1, Math.max(0, (light - 0.12) / range));
      for (let k = 0; k < 3; k++) rgb[i + k] = Math.round(colour[k] * t + 12 * (1 - t));
    }
}

// Cuts a half out, makes the paper pure white and removes specks that lie free on it.
for (const [id, name, x, y, h] of FIGURES) {
  const w = 504, n = w * h, all = pictures[name], b = Buffer.alloc(3 * n, 255);
  for (let v = 0; v < h; v++) for (let u = 0; u < w; u++) if (y + v < all.h && x + u < all.w) all.rgb.copy(b, 3 * (v * w + u), 3 * ((y + v) * all.w + x + u), 3 * ((y + v) * all.w + x + u) + 3);
  const white = new Uint8Array(n), seen = new Uint8Array(n), paper = new Uint8Array(n);
  for (let i = 0; i < n; i++) if (Math.min(b[3 * i], b[3 * i + 1], b[3 * i + 2]) > 232) { white[i] = 1; b.fill(255, 3 * i, 3 * i + 3); }
  const beside = (i) => [i % w > 0 ? i - 1 : -1, i % w < w - 1 ? i + 1 : -1, i - w, i + w].filter((k) => k >= 0 && k < n);
  const grow = (start, ok, mark) => {
    const cells = [], open = [...start];
    for (const i of open) mark[i] = 1;
    while (open.length) { const i = open.pop(); cells.push(i); for (const k of beside(i)) if (!mark[k] && ok(k)) { mark[k] = 1; open.push(k); } }
    return cells;
  };
  grow([...Array(n).keys()].filter((i) => white[i] && (i < w || i % w === 0 || i % w === w - 1)), (k) => white[k], paper);
  for (let i = 0; i < n; i++) {
    if (white[i] || seen[i]) continue;
    const cells = grow([i], (k) => !white[k], seen);
    if (cells.length < 30 && cells.every((c) => beside(c).every((k) => !white[k] || paper[k]))) for (const c of cells) b.fill(255, 3 * c, 3 * c + 3);
  }
  fs.writeFileSync(path.join(tmp, 'figure.rgb'), b);
  ffmpeg('-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', `${w}x${h}`, '-i', path.join(tmp, 'figure.rgb'), '-frames:v', '1', path.join(tmp, `${id}.png`));
}

const pip = (s, x, y, k, turned) => `<g transform="translate(${x} ${y})${turned ? ' rotate(180)' : ''} scale(${k})" fill="${s === 'h' || s === 'd' ? RED : INK}">${SUITS[s][1]}</g>`;
const both = (x) => x + `<g transform="rotate(180 200 312.5)">${x}</g>`;
const text = (x, y, t, size, fill) => `<text x="${x}" y="${y}" font-size="${size}" fill="${fill}" text-anchor="middle" font-family="'Times New Roman',serif" font-weight="700"${t === 10 ? ' letter-spacing="-3"' : ''}>${t}</text>`;
const paper = '<rect width="400" height="625" fill="#fff"/>';
const court = (id, h) => {
  const s = id[1], w = 504 / SCALE, high = h / SCALE;
  const half = `<g clip-path="url(#${id})">${pip(s, ...(PLACE[id] ?? [76, 98, 0.88]))}${pip(s, 364, 33, 0.19)}<image href="${id}.png" x="25" y="${312.5 - high}" width="${w}" height="${high}" style="mix-blend-mode:multiply"/></g>`;
  return `<clipPath id="${id}"><rect x="24" y="0" width="352" height="312.5"/></clipPath>${paper}${both(half)}<rect x="24" y="14" width="352" height="597" rx="18" fill="none" stroke="${INK}" stroke-width="2"/><path d="M24 312.5H376" stroke="${INK}" stroke-width="2.5"/>`;
};
const number = (s, n) => {
  const t = 96, m = 312.5, e = 529, spots = [];
  for (const y of n < 9 ? [t, m, e] : [t, t + (e - t) / 3, e - (e - t) / 3, e]) for (const x of [90, 310]) spots.push([x, y]);
  if (n === 7 || n === 8) spots.push([200, (t + m) / 2]);
  if (n === 8) spots.push([200, (m + e) / 2]);
  if (n === 9) spots.push([200, m]);
  if (n === 10) spots.push([200, t + (e - t) / 6], [200, e - (e - t) / 6]);
  const y = { h: 109, d: 114, s: 119 }[s], size = n === 10 ? 50 : 54;
  const label = s === 'c' ? text(34, 62, n, 58, INK) + text(366, 62, n, 58, INK) : text(90, y, n, size, '#fff') + text(310, y, n, size, '#fff');
  return paper + spots.map(([x, v]) => pip(s, x, v, 1.1, v > m + 1)).join('') + both(label);
};
const ace = (s) => paper + pip(s, 200, 312.5, 1.75) + both(pip(s, 54, 64, 0.42) + pip(s, 346, 64, 0.42));
const petals = [...Array(12)].map((_, i) => `<ellipse cy="-44" rx="11" ry="30" transform="rotate(${i * 30})" fill="none" stroke="#fff" stroke-width="4"/>`).join('');
const back = `<defs><pattern id="p" x="40" y="40.5" width="32" height="32" patternUnits="userSpaceOnUse"><path d="M16 2 30 16 16 30 2 16Z" fill="none" stroke="#fff" stroke-width="2.4"/><circle cx="16" cy="16" r="3.6" fill="#fff"/></pattern></defs>${paper}<rect x="16" y="16" width="368" height="593" rx="16" fill="#1d4f91"/><rect x="40" y="40.5" width="320" height="544" fill="url(#p)"/><rect x="31" y="31" width="338" height="563" rx="8" fill="none" stroke="#fff" stroke-width="4"/><g transform="translate(200 312.5)"><circle r="92" fill="#1d4f91" stroke="#fff" stroke-width="5"/>${petals}<circle r="12" fill="#fff"/></g>`;

const cards = [['back', back]];
for (const s of 'hsdc') {
  const suit = SUITS[s][0];
  for (const n of [6, 7, 8, 9, 10]) cards.push([`${suit}-${n}`, number(s, n)]);
  for (const [r, rank] of [['j', 'jack'], ['q', 'queen'], ['k', 'king']]) cards.push([`${suit}-${rank}`, court(r + s, FIGURES.find((f) => f[0] === r + s)[4])]);
  cards.push([`${suit}-ace`, ace(s)]);
}
// One screenshot of all cards, cut into tiles.
const page = path.join(tmp, 'deck.html'), sheet = path.join(tmp, 'deck.png');
fs.writeFileSync(page, `<!doctype html><meta charset="utf-8"><style>body{margin:0;width:3600px;display:flex;flex-wrap:wrap}svg{width:400px;height:625px;display:block}</style>${cards.map((c) => `<svg viewBox="0 0 400 625">${c[1]}</svg>`).join('')}`);
run(EDGE, ['--headless=new', '--disable-gpu', '--no-first-run', '--allow-file-access-from-files', `--user-data-dir=${path.join(tmp, 'edge')}`, '--hide-scrollbars', `--force-device-scale-factor=${SCALE}`, '--window-size=3600,3125', `--screenshot=${sheet}`, `file:///${page.replaceAll('\\', '/')}`], { stdio: 'ignore' });
ffmpeg('-i', sheet, '-vf', 'format=rgb24,untile=9x5,scale=400:625:flags=lanczos', '-fps_mode', 'passthrough', '-frames:v', String(cards.length), '-c:v', 'libwebp', '-quality', '90', '-pix_fmt', 'yuv420p', path.join(tmp, 'card-%02d.webp'));
fs.mkdirSync(out, { recursive: true });
cards.forEach(([name], i) => fs.copyFileSync(path.join(tmp, `card-${String(i + 1).padStart(2, '0')}.webp`), path.join(out, `${name}.webp`)));
console.log(`${cards.length} pictures in ${out}`);
