// Prints a drawing of the image AI in the traditional colours of paint.js. Every line stays as it is drawn, only a little finer: a pixel is
// taken as a colour with more or less ink on it, and only that colour is replaced.
// In a few places paint.js also takes some of the ink away.
const fs = require('fs'), path = require('path');
const { execFileSync: run } = require('child_process');
const ffmpeg = (...a) => run('ffmpeg', ['-v', 'error', '-y', ...a], { maxBuffer: 1e9 });

// Where each half stands in its picture: left edge, top, waist. A picture has two by two, each WIDE pixels wide.
const WIDE = 505;
const WHERE = {
  kh: ['kings', 25, 12, 432], ks: ['kings', 585, 12, 432], kd: ['kings', 25, 459, 878], kc: ['kings', 585, 459, 878],
  qh: ['queens', 26, 12, 430], qs: ['queens', 586, 12, 425], qd: ['queens', 28, 459, 882], qc: ['queens', 585, 459, 882],
  jh: ['jacks', 26, 12, 430], js: ['jacks', 585, 12, 427], jd: ['jacks', 25, 459, 882], jc: ['jacks', 584, 459, 882],
};
// The colours of the drawings, roughly. In each picture they are measured anew, if something close to them is there; OWN has those that
// are further off. NAMED ones count only in the places that paint.js names.
const DRAWN = {
  white: [255, 254, 252], skin: [252, 226, 206], yellow: [249, 214, 78], red: [205, 42, 48], blue: [44, 104, 172],
  hair: [196, 180, 156], green: [52, 124, 70], lime: [110, 172, 84], steel: [188, 200, 206], pale: [160, 200, 216],
};
const OWN = { jacks: { hair: [217, 201, 174], red: [228, 90, 80] }, queens: { green: [76, 134, 75] }, kings: { green: [98, 142, 82], blue: [76, 122, 168] } };
const NAMED = ['hair', 'green', 'lime', 'steel', 'pale'], KINDS = Object.keys(DRAWN);
// As printed: the colour, and its darkest tone. Ink is no black, so a shadow in red cloth stays red.
const PRINT = {
  white: [[255, 255, 255], [44, 34, 32]], skin: [[252, 243, 224], [44, 28, 21]], yellow: [[250, 222, 24], [74, 54, 2]], red: [[226, 10, 20], [66, 0, 8]],
  blue: [[66, 110, 176], [12, 22, 60]], hair: [[205, 178, 147], [34, 20, 13]], green: [[16, 142, 60], [0, 42, 17]], lime: [[58, 160, 62], [0, 50, 20]],
  steel: [[222, 226, 234], [44, 42, 48]], pale: [[229, 235, 247], [46, 44, 54]], grey: [[204, 197, 195], [44, 38, 38]], wood: [[158, 132, 108], [44, 28, 20]],
  rays: [[255, 255, 255], [205, 20, 24]],
};
const FINER = 0.3, CLOTH = 1.2, HAIR = 0.6; // how much lines thin out, and the ink on cloth and on a head: smaller is darker
const CRUMB = 160; // pixels

const clamp = (x) => Math.min(1, Math.max(0, x)), lum = (p) => 0.3 * p[0] + 0.59 * p[1] + 0.11 * p[2];
const inside = (p, u, v) => {
  let r = false;
  for (let i = 0, j = p.length - 1; i < p.length; j = i++) { const [xi, yi] = p[i], [xj, yj] = p[j]; if (yi > v !== yj > v && u < ((xj - xi) * (v - yi)) / (yj - yi) + xi) r = !r; }
  return r;
};
/** A box blur, twice: close to a soft one. */
function blur(a, w, h, r) {
  const along = (src, count, lines, at) => { const out = new Float32Array(w * h); for (let l = 0; l < lines; l++) for (let i = 0, sum = 0; i < count + r; i++) { if (i < count) sum += src[at(i, l)]; if (i > 2 * r) sum -= src[at(i - 2 * r - 1, l)]; if (i >= r) out[at(i - r, l)] = sum / (2 * r + 1); } return out; };
  for (let n = 0; n < 2; n++) a = along(along(a, w, h, (i, l) => l * w + i), h, w, (i, l) => i * w + l);
  return a;
}

const sheets = {};
function load(folder, name) {
  const file = path.join(folder, `${name}.jpg`);
  if (sheets[file]) return sheets[file];
  const [w, h] = run('ffprobe', ['-v', 'error', '-show_entries', 'stream=width,height', '-of', 'csv=p=0', file]).toString().trim().split(',').map(Number);
  const d = ffmpeg('-i', file, '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-'), fills = {}, unseen = [];
  for (const kind of KINDS) {
    let f = (OWN[name]?.[kind] ?? DRAWN[kind]).map((x) => x / 255);
    for (let round = 0; round < 3; round++) {
      const sum = [0, 0, 0, 0];
      for (let i = 0; i < w * h; i += 3) { const p = [d[3 * i] / 255, d[3 * i + 1] / 255, d[3 * i + 2] / 255]; if (Math.hypot(p[0] - f[0], p[1] - f[1], p[2] - f[2]) < (kind === 'hair' ? 0.06 : 0.1)) { for (let k = 0; k < 3; k++) sum[k] += p[k]; sum[3]++; } }
      if (sum[3] > 200) f = sum.slice(0, 3).map((x) => x / sum[3]);
    }
    if (f.every((x, k) => x === (OWN[name]?.[kind] ?? DRAWN[kind])[k] / 255)) unseen.push(kind);
    fills[kind] = f;
  }
  if (unseen.length) console.log(`${name}.jpg: not found, so the rough colour stays: ${unseen.join(', ')}. If the drawing has one of them, put its real colour into OWN.`);
  return (sheets[file] = { w, h, d, fills });
}

/** One half in print colours. */
function engrave(folder, id, { only, paint }) {
  const [name, x0, y0, y1] = WHERE[id], { w: all, h: down, d, fills } = load(folder, name), w = WIDE, h = y1 - y0, n = w * h;
  const at = (u, v) => { const i = 3 * (Math.min(down - 1, Math.max(0, y0 + v)) * all + Math.min(all - 1, Math.max(0, x0 + u))); return [d[i] / 255, d[i + 1] / 255, d[i + 2] / 255]; };
  // Paper is what can be reached from the edge without crossing a line: it stays white, whatever is painted around it.
  const beside = (i) => { const u = i % w; return [u ? i - 1 : -1, u < w - 1 ? i + 1 : -1, i - w, i + w].filter((k) => k >= 0 && k < n); };
  const paper = new Uint8Array(n), open = [], pale = (i, least) => { const c = at(i % w, Math.floor(i / w)); return Math.min(...c) > least && Math.max(...c) - Math.min(...c) < 0.07; };
  for (let i = 0; i < n; i++) if ((i < w || i % w === 0 || i % w === w - 1) && pale(i, 0.93)) { paper[i] = 1; open.push(i); }
  while (open.length) for (const k of beside(open.pop())) if (!paper[k] && pale(k, 0.84)) { paper[k] = 1; open.push(k); }

  // Which colour a pixel belongs to, the neighbourhood tells: a line is too thin to have one, and a crumb of another colour is none.
  const share = Object.fromEntries(KINDS.map((k) => [k, new Float32Array(n)])), around = new Float32Array(n);
  for (let i = 0; i < n; i++) {
    if (paper[i]) continue;
    const u = i % w, v = Math.floor(i / w), q = [0, 0, 0];
    let sum = 0;
    for (let e = -2; e < 3; e++) for (let f = -2; f < 3; f++) { const c = at(u + e, v + f), x = Math.exp(-(e * e + f * f) / 2.6) * (0.04 + lum(c)); for (let k = 0; k < 3; k++) q[k] += c[k] * x; sum += x; }
    for (let k = 0; k < 3; k++) q[k] /= sum;
    around[i] = lum(q);
    let total = 0;
    for (const kind of KINDS) {
      if (NAMED.includes(kind) && !only[kind]?.some((p) => inside(p, u + 0.5, v + 0.5))) continue;
      const f = fills[kind], a = clamp(1 - (q[0] * f[0] + q[1] * f[1] + q[2] * f[2]) / (f[0] ** 2 + f[1] ** 2 + f[2] ** 2)), far = Math.hypot(...q.map((x, k) => x - (1 - a) * f[k]));
      total += share[kind][i] = Math.exp(-((far / 0.055) ** 2) - 1.2 * a) + 1e-9;
    }
    for (const kind of KINDS) share[kind][i] *= (0.1 + lum(q)) / total;
  }
  for (const kind of KINDS) share[kind] = blur(share[kind], w, h, 1);
  // In deep shadow no colour can be told: a small dark crumb takes that of the area around it.
  const first = Int8Array.from(paper, (is, i) => (is ? -1 : KINDS.reduce((best, k, x) => (share[k][i] > share[KINDS[best]][i] ? x : best), 0))), seen = new Uint8Array(n);
  for (let i = 0; i < n; i++) {
    if (seen[i] || first[i] < 0) continue;
    const own = first[i], cells = [i], touch = KINDS.map(() => 0);
    let ink = 0;
    seen[i] = 1;
    for (const c of cells) {
      ink += clamp(1 - around[c] / lum(fills[KINDS[own]]));
      for (const k of beside(c)) if (first[k] !== own) { if (first[k] >= 0) touch[first[k]]++; } else if (!seen[k]) { seen[k] = 1; cells.push(k); }
    }
    const next = touch.indexOf(Math.max(...touch));
    if (cells.length < CRUMB && ink > 0.3 * cells.length && touch[next]) for (const c of cells) { first[c] = next; for (const k of KINDS) share[k][c] = k === KINDS[next] ? 1 : 0; }
  }

  const rgb = Buffer.alloc(3 * n, 255);
  for (let i = 0; i < n; i++) {
    if (paper[i]) continue;
    const u = i % w, v = Math.floor(i / w), marks = paint.filter((m) => inside(m[1], u + 0.5, v + 0.5)), light = [0, 0, 0], deep = [0, 0, 0];
    // finer lines: each pixel leans towards its brightest neighbour
    let p = at(u, v), best = p, total = 0, ink = 0;
    for (const [e, f] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const q = at(u + e, v + f); if (lum(q) > lum(best)) best = q; }
    p = p.map((x, k) => x + (best[k] - x) * FINER);
    for (const kind of KINDS) {
      const x = share[kind][i] ** 2, to = marks.filter((m) => (!m[2] || m[2].includes(kind)) && !(m[4] === 'cloth' && around[i] > 0.8)).at(-1), [fill, dark] = PRINT[to?.[0] ?? kind];
      for (let k = 0; k < 3; k++) { light[k] += x * fill[k]; deep[k] += x * dark[k]; }
      total += x; ink += x * clamp(1 - lum(p) / lum(fills[kind])) * (to?.[3] ?? 1);
    }
    const a = clamp(ink / total) ** (only.hair.some((m) => inside(m, u + 0.5, v + 0.5)) ? HAIR : CLOTH);
    for (let k = 0; k < 3; k++) rgb[3 * i + k] = Math.round((light[k] * (1 - a) + deep[k] * a) / total);
  }
  return { rgb, w, h };
}

const save = (rgb, w, h, file) => { const raw = `${file}.rgb`; fs.writeFileSync(raw, rgb); ffmpeg('-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', `${w}x${h}`, '-i', raw, '-frames:v', '1', file); fs.unlinkSync(raw); };
module.exports = { engrave, save };
