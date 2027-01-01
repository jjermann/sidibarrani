// Puts the page and the app together in one folder: what gets published.
// Usage: node site/build.mjs <folder with the built app> <output folder, new or empty>
import { cpSync, existsSync, readdirSync, readFileSync } from 'node:fs';
import { basename, join, relative } from 'node:path';

const [app, out] = process.argv.slice(2);

if (app === undefined || out === undefined || !existsSync(join(app, 'decks')) || (existsSync(out) && readdirSync(out).length > 0)) {
  throw new Error('Usage: node site/build.mjs <folder with the built app> <output folder, new or empty>');
}

// The cards once had pictures that must not be passed on. An app built before they were replaced would bring them back.
const pictures = readdirSync(join(app, 'decks'), { recursive: true }).filter((file) => file.endsWith('.webp'));
const others = pictures.filter((file) => {
  const ours = join(import.meta.dirname, '../decks', file);

  return !existsSync(ours) || !readFileSync(ours).equals(readFileSync(join(app, 'decks', file)));
});

if (others.length > 0) {
  throw new Error(`Build the app again: ${others.length} of its card pictures are not those of decks/, such as ${others[0]}`);
}

// A build that went into a folder with an older one leaves the files of that one there, and they would be published for ever.
const version = readFileSync(join(app, 'sw.js'), 'utf8');
const leftOver = readdirSync(app, { recursive: true, withFileTypes: true })
  .filter((entry) => entry.isFile() && entry.name !== 'sw.js' && !entry.name.endsWith('.txt'))
  .map((entry) => relative(app, join(entry.parentPath, entry.name)).replaceAll('\\', '/'))
  .filter((file) => !version.includes(`"${file}":`));

if (leftOver.length > 0) {
  throw new Error(`Empty ${app} and build the app again: ${leftOver.length} of its files are not of this version, such as ${leftOver[0]}`);
}

const notPublished = ['build.mjs', 'take-pictures.mjs', 'README.md'];
cpSync(import.meta.dirname, out, { recursive: true, filter: (file) => !notPublished.includes(basename(file)) });
cpSync(app, join(out, 'app'), { recursive: true });

// A link that leads nowhere is noticed here, and not by somebody who wants to play. The worker is what page.js asks for after installing.
const addresses = ['index.html', '404.html'].flatMap((page) =>
  [...readFileSync(join(out, page), 'utf8').matchAll(/(?:href|src)="([^"#:]+)"/g)].map(([, address]) => address),
);
const missing = ['app/sw.js', ...addresses].filter((address) => !existsSync(join(out, address)));

if (missing.length > 0) {
  throw new Error(`Missing in ${out}: ${missing.join(', ')}`);
}

console.log(`${out}: page and app`);
