// Puts the half for playing alone together: the built app, the tables compiled for the page, the decks, the licences, and the list of all files.
// Usage: node offline/pack.mjs <folder with the published SidiBarrani.Offline> <folder with the decks>
import { createHash } from 'node:crypto';
import { cpSync, readdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';

const [tables, decks] = process.argv.slice(2);
const built = 'dist/offline';
const out = join(built, 'browser');
const wanted = (file) => !/\.(br|gz|map|symbols)$/.test(file);

// Not as `_framework`: some hosts leave out what begins with "_".
cpSync(join(tables, 'wwwroot/_framework'), join(out, 'tables'), { recursive: true, filter: wanted });
const names = readdirSync(decks).filter((name) => !name.endsWith('.local'));
names.forEach((name) => cpSync(join(decks, name), join(out, 'decks', name), { recursive: true }));

// Angular writes it beside what it builds: the licences of everything in the app that is not ours.
cpSync(join(built, '3rdpartylicenses.txt'), join(out, '3rdpartylicenses.txt'));

// What the server answers to /api/decks; the default comes first.
const list = names
  .map((key) => ({ key, suits: 'French', ...JSON.parse(readFileSync(join(decks, key, 'deck.json'), 'utf8')) }))
  .sort((a, b) => Number(b.key === 'french-jass') - Number(a.key === 'french-jass'));
writeFileSync(join(out, 'decks/decks.json'), JSON.stringify(list));

// The licences are published with the rest, but no phone has to keep them. Git would also change their line ends, and with them their checksums.
const files = readdirSync(out, { recursive: true, withFileTypes: true })
  .filter((entry) => entry.isFile() && entry.name !== 'sw.js' && !entry.name.endsWith('.txt'))
  .map((entry) =>
    join(entry.parentPath, entry.name)
      .replaceAll('\\', '/')
      .slice(out.length + 1),
  )
  .sort();
const sumOf = (content, encoding) => createHash('sha256').update(content).digest(encoding);
const sums = Object.fromEntries(files.map((file) => [file, `sha256-${sumOf(readFileSync(join(out, file)), 'base64')}`]));
const kept = JSON.stringify({ './': sums['index.html'], ...sums });
const worker = readFileSync('offline/sw.js', 'utf8').replace('__VERSION__', sumOf(kept, 'hex').slice(0, 12)).replace('__FILES__', kept);
writeFileSync(join(out, 'sw.js'), worker);
console.log(`${files.length} files in app/${out}`);
