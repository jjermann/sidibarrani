// Builds the deck french-jass: node art/french-jass/build.js decks/french-jass
// Jacks, queens and kings are kings.jpg, queens.jpg and jacks.jpg: an image AI (Nano Banana) drew them from old black and white figures,
// engraving.js prints them in the colours of paint.js. Symbols, numbers, aces and back are drawn by code, in the layout of the printed cards.
// Needs ffmpeg, Edge, and the font Century Schoolbook, which comes with Office: without it the numbers come out in Times.
const fs = require('fs'), os = require('os'), path = require('path');
const { execFileSync: run } = require('child_process');
const { engrave, save } = require('./engraving.js'), PAINT = require('./paint.js'), SYMBOLS = require('./symbols.js');
const out = path.resolve(process.argv[2]), tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'deck-'));
const EDGE = 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe';
const ffmpeg = (...a) => run('ffmpeg', ['-v', 'error', '-y', ...a]);
const SCALE = 1.6; // a card is drawn as 400 x 625 and saved as 640 x 1000, a little more than the drawings have
const RED = '#e30613', INK = '#000';
const SUITS = { h: 'hearts', s: 'spades', d: 'diamonds', c: 'clubs' };

const both = (x) => x + `<g transform="rotate(180 200 312.5)">${x}</g>`;
/** A symbol by its middle and its width. */
const symbol = (s, x, y, wide) => `<g transform="translate(${x} ${y}) scale(${wide / 100})" fill="${s === 'h' || s === 'd' ? RED : INK}">${SYMBOLS[s]}</g>`;
/** A number by its middle. On the printed cards the 7 is a little taller than the others. */
const digits = (x, y, n, fill) => { const tall = n === 7 ? 1.07 : 1; return `<text transform="translate(${n === 10 ? x - 0.7 : x} ${y + 19.8 * tall}) scale(${n === 10 ? 0.86 : 0.96} ${tall})" font-size="58" text-anchor="middle" fill="${fill}" font-family="'Century Schoolbook','Times New Roman',serif" font-weight="700"${n === 10 ? ' letter-spacing="-2.5"' : ''}>${n}</text>`; };
const paper = '<rect width="400" height="625" fill="#fff"/>';

// Court cards: middle and width of the large symbol, and of the small one at the top right.
const LARGE = { h: [80, 121.7, 89], s: [83.6, 94.8, 85.3], d: [80.3, 127.1, 94.2], c: [86.5, 93, 90.1] }, SMALL = { h: [352.9, 47.1, 27.9], s: [354, 47, 26], d: [352.9, 46.5, 29], c: [356, 46, 25] };
const OWN = { jh: [77, 124, 84], jd: [80, 136, 92], jc: [82, 96, 88] }, OWN_SMALL = { js: [357, 45, 23], jd: [357, 45, 24], jc: [360, 44, 21] };
// How far the figure reaches: from frame to frame, except where hair or halberd would touch a symbol.
const REACH = { jh: [36, 374], jc: [21.5, 366] };
const court = (id, high) => {
  const s = id[1], [x0, x1] = REACH[id] ?? [26, 374], h = high * 0.655;
  const half = `<g clip-path="url(#${id})">${symbol(s, ...(OWN[id] ?? LARGE[s]))}${symbol(s, ...(OWN_SMALL[id] ?? SMALL[s]))}<image href="${id}.png" x="${x0}" y="${312.5 - h}" width="${x1 - x0}" height="${h}" preserveAspectRatio="none" style="mix-blend-mode:multiply"/></g>`;
  return `<clipPath id="${id}"><rect x="25.6" y="26.1" width="348.8" height="286.4"/></clipPath>${paper}${both(half)}<rect x="25.6" y="26.1" width="348.8" height="572.8" rx="17" fill="none" stroke="#111" stroke-width="1.7"/><path d="M25.6 312.5H374.4" stroke="#111" stroke-width="2"/>`;
};
// Number cards and aces as printed, suit by suit: how wide a symbol is, where the outer columns and the rows stand, what stands between the
// columns on the 7 and 8, the 10 and the 9, the middle of the digits and their height on the 10; the symbol of the ace and its small ones.
const LAYOUT = {
  h: { wide: 103.5, x: 87.6, top: 94.8, second: 240.1, waist: 315.3, eight: 200.7, ten: 165.8, nine: 319.9, digit: [87.5, 86.9, 87], ace: [314.7, 156], small: [53.7, 62.6, 39.7] },
  s: { wide: 102, x: 86.6, top: 94.9, second: 240.7, waist: 311.7, eight: 203.4, ten: 159.8, nine: 313.8, digit: [87.1, 87.4, 89.3], ace: [321.5, 150.5], small: [54, 63.7, 40] },
  d: { wide: 111.2, x: 88.3, top: 97.6, second: 241.7, waist: 312.6, eight: 205.6, ten: 169.7, nine: 314.4, digit: [87.3, 95.3, 94.3], ace: [313.8, 164.4], small: [53.6, 60.4, 39.1] },
  c: { wide: 98.8, x: 87.2, top: 94, second: 236.4, waist: 310.1, eight: 201.2, ten: 166.3, nine: 305.5, digit: [42.8, 42.4, 42.3], ace: [310.8, 158.2], small: [53.9, 62.3, 39.1] },
};
const number = (s, n) => {
  const { wide, x, top, second, waist, eight, ten, nine, digit: [x1, y1, y10] } = LAYOUT[s], fill = s === 'c' ? INK : '#fff';
  const at = (u, v) => symbol(s, u, v, wide), pair = (v) => at(x, v) + at(400 - x, v);
  const half = pair(top) + (n > 8 ? pair(second) : '') + (n === 8 ? at(200, eight) : n === 10 ? at(200, ten) : '') + digits(x1, n === 10 ? y10 : y1, n, fill) + digits(400 - x1, n === 10 ? y10 : y1, n, fill);
  return paper + both(half) + (n < 9 ? pair(waist) : '') + (n === 7 ? at(200, eight) : n === 9 ? at(200, nine) : '');
};
const ace = (s) => { const { ace: [y, wide], small: [u, v, narrow] } = LAYOUT[s]; return paper + symbol(s, 200, y, wide) + both(symbol(s, u, v, narrow) + symbol(s, 400 - u, v, narrow)); };

const star = (x, y) => `<path transform="translate(${x} ${y})" d="M0-7.200 2-2 7.200 0 2 2 0 7.200-2 2-7.200 0-2-2Z"/>`;
const ring = (count, r, rx, ry, fill) => [...Array(count)].map((_, i) => `<ellipse cy="${-r}" rx="${rx}" ry="${ry}" transform="rotate(${(i * 360) / count})" ${fill}/>`).join('');
const back = (() => {
  const line = 'fill="none" stroke="#fff" stroke-width="2"', field = [];
  for (let r = 0; r < 41; r++) for (let c = 0; c < 23; c++) field.push(star(47 + c * 13.9 + (r % 2 ? 6.95 : 0), 48 + r * 13.23));
  return `${paper}<rect x="14" y="14" width="372" height="597" rx="15" fill="#1f56a0"/><clipPath id="field"><rect x="44" y="44" width="312" height="537"/></clipPath><g fill="#fff" clip-path="url(#field)">${field.join('')}</g><rect x="23" y="23" width="354" height="579" rx="9" ${line}/><rect x="30" y="30" width="340" height="565" rx="5" ${line} stroke-dasharray="7 4"/><rect x="38" y="38" width="324" height="549" ${line}/><g transform="translate(200 312.5)"><circle r="86" fill="#1f56a0" stroke="#fff" stroke-width="3.500"/>${ring(24, 73, 5.5, 9, line)}<circle r="60" ${line}/>${ring(12, 39, 9, 20, 'fill="#fff"')}${ring(12, 41, 3.6, 12, 'fill="#1f56a0"')}<circle r="15" fill="#fff"/><circle r="8" fill="#1f56a0"/></g>`;
})();

const cards = [['back', back]];
for (const s of 'hsdc') {
  for (const n of [6, 7, 8, 9, 10]) cards.push([`${SUITS[s]}-${n}`, number(s, n)]);
  for (const [r, rank] of [['j', 'jack'], ['q', 'queen'], ['k', 'king']]) {
    const { rgb, w, h } = engrave(__dirname, r + s, PAINT[r + s]);
    save(rgb, w, h, path.join(tmp, `${r + s}.png`));
    cards.push([`${SUITS[s]}-${rank}`, court(r + s, h)]);
  }
  cards.push([`${SUITS[s]}-ace`, ace(s)]);
}
// One screenshot of all cards, cut into tiles. Fine lines weigh: the figures at quality 90, which no eye tells apart; the rest without loss.
const page = path.join(tmp, 'deck.html'), sheet = path.join(tmp, 'deck.png');
fs.writeFileSync(page, `<!doctype html><meta charset="utf-8"><style>body{margin:0;width:3600px;display:flex;flex-wrap:wrap}svg{width:400px;height:625px;display:block}</style>${cards.map((c) => `<svg viewBox="0 0 400 625">${c[1]}</svg>`).join('')}`);
run(EDGE, ['--headless=new', '--disable-gpu', '--no-first-run', '--allow-file-access-from-files', `--user-data-dir=${path.join(tmp, 'edge')}`, '--hide-scrollbars', `--force-device-scale-factor=${SCALE}`, '--window-size=3600,3125', `--screenshot=${sheet}`, `file:///${page.replaceAll('\\', '/')}`], { stdio: 'ignore' });
const cut = (name, ...how) => ffmpeg('-i', sheet, '-vf', 'format=rgb24,untile=9x5', '-fps_mode', 'passthrough', '-frames:v', String(cards.length), '-c:v', 'libwebp', ...how, path.join(tmp, `${name}-%02d.webp`));
cut('plain', '-lossless', '1', '-pix_fmt', 'bgra');
cut('figure', '-quality', '90', '-pix_fmt', 'yuv420p');
fs.mkdirSync(out, { recursive: true });
cards.forEach(([name], i) => fs.copyFileSync(path.join(tmp, `${/jack|queen|king/.test(name) ? 'figure' : 'plain'}-${String(i + 1).padStart(2, '0')}.webp`), path.join(out, `${name}.webp`)));
fs.rmSync(tmp, { recursive: true, force: true, maxRetries: 20, retryDelay: 200 });
console.log(`${cards.length} pictures in ${out}`);
