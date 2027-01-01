// Makes the pictures of the page anew, all but the QR code: its cards out of the deck, the app in a round that shows the same hand, bids and
// trick as the page, and last the preview of the page with these cards.
// Usage, after `npm ci` in app/: node site/take-pictures.mjs <folder with the built app>
import { readdirSync, readFileSync, writeFileSync } from 'node:fs';
import { createServer } from 'node:http';
import { createRequire } from 'node:module';
import { extname, join } from 'node:path';

const [app] = process.argv.slice(2);
const { chromium } = createRequire(join(import.meta.dirname, '../app/package.json'))('playwright');

// The round as the app keeps it: cards and answers are numbers (src/SidiBarrani.Game: Card, Answer). You sit at 0, Ruedi at 1, Rösli at 2 and
// Sepp at 3; that they are called so follows from the code of the table.
const CODE = 'SEPP23';
const SUITS = ['hearts', 'spades', 'diamonds', 'clubs'];
const RANKS = ['6', '7', '8', '9', '10', 'jack', 'queen', 'king', 'ace'];
const card = (suit, rank) => SUITS.indexOf(suit) * RANKS.length + RANKS.indexOf(rank);
const bid = (points, suit) => 64 + 32 * SUITS.indexOf(suit) + (points - 40) / 5;
const [nothing, sidi] = [37, 38];
const hands = [
  { hearts: '6 9 jack ace', diamonds: '7 10 king', clubs: '8 queen' },
  { hearts: 'king', spades: '6 7 9 jack queen ace', diamonds: '6', clubs: 'king' },
  { hearts: '7 queen', spades: '10', diamonds: '8', clubs: '7 9 10 jack ace' },
  { hearts: '8 10', spades: '8 king', diamonds: '9 jack queen ace', clubs: '6' },
].map((hand) => Object.entries(hand).flatMap(([suit, ranks]) => ranks.split(' ').map((rank) => 2 ** card(suit, rank))).reduce((a, b) => a + b));
const bidding = [[1, bid(70, 'spades')], [2, bid(80, 'clubs')], [3, bid(90, 'diamonds')]];
const trick = [[1, card('spades', 'ace')], [2, card('spades', '10')], [3, card('spades', 'king')]];
const playing = [...bidding, [0, bid(100, 'hearts')], [1, sidi], [0, nothing], [2, nothing], ...trick];

const types = { '.css': 'text/css', '.html': 'text/html', '.js': 'text/javascript', '.json': 'application/json', '.svg': 'image/svg+xml', '.wasm': 'application/wasm' };
const serve = async (folder) => {
  const server = createServer(({ url }, response) => {
    const name = new URL(url, 'http://localhost').pathname.slice(1) || 'index.html';

    try {
      response.setHeader('content-type', types[extname(name)] ?? 'application/octet-stream').end(readFileSync(join(folder, name)));
    } catch {
      response.writeHead(404).end();
    }
  });
  await new Promise((resolve) => server.listen(0, 'localhost', resolve));

  return { server, address: `http://localhost:${server.address().port}/` };
};
const pictures = join(import.meta.dirname, 'pictures');
const browser = await chromium.launch();

// Each card keeps the size it has on the page.
const desk = await browser.newPage();
for (const name of readdirSync(pictures).filter((file) => file.endsWith('.webp') && !file.startsWith('app-'))) {
  const [old, printed] = [join(pictures, name), join(import.meta.dirname, '../decks/french-jass', name)].map((file) => readFileSync(file, 'base64'));
  const smaller = await desk.evaluate(async ([before, card]) => {
    const load = async (data) => createImageBitmap(await (await fetch(`data:image/webp;base64,${data}`)).blob());
    const { width, height } = await load(before);
    const canvas = Object.assign(document.createElement('canvas'), { width, height });
    const context = canvas.getContext('2d');
    context.imageSmoothingQuality = 'high';
    context.drawImage(await load(card), 0, 0, width, height);

    return canvas.toDataURL('image/webp', 0.85).split(',')[1];
  }, [old, printed]);
  writeFileSync(join(pictures, name), Buffer.from(smaller, 'base64'));
}

const { server, address } = await serve(app);
const page = await browser.newPage({ viewport: { width: 390, height: 844 }, deviceScaleFactor: 560 / 390, hasTouch: true, isMobile: true });

// A phone without a frame: the clock above and the bar below need their room.
await (await page.context().newCDPSession(page)).send('Emulation.setSafeAreaInsetsOverride', { insets: { top: 34, bottom: 18 } });
await page.goto(address);
await page.getByRole('button', { name: 'Allein spielen' }).click();
await page.waitForFunction(() => localStorage['sidibarrani.kept'] !== undefined);

const take = async (name, steps, prepare = () => undefined) => {
  // From a page beside the app: in there the running game would be kept over this one.
  await page.goto(`${address}icon.svg`);
  await page.evaluate(([code, round]) => {
    const kept = { ...JSON.parse(localStorage['sidibarrani.kept']), code, rounds: [round], isTrickCleared: true };
    localStorage['sidibarrani.kept'] = JSON.stringify(kept);
  }, [CODE, { hands, opener: 1, steps }]);
  await page.goto(`${address}#/tisch/${CODE}`);
  await page.getByRole('button', { name: 'Herz Bauer' }).waitFor();
  await prepare();
  await page.waitForTimeout(1000);
  const shot = (await page.screenshot()).toString('base64');
  const picture = await page.evaluate(async (data) => {
    const image = await createImageBitmap(await (await fetch(`data:image/png;base64,${data}`)).blob());
    const canvas = Object.assign(document.createElement('canvas'), { width: image.width, height: image.height });
    canvas.getContext('2d').drawImage(image, 0, 0);

    return canvas.toDataURL('image/webp', 0.78).split(',')[1];
  }, shot);
  writeFileSync(join(pictures, `${name}.webp`), Buffer.from(picture, 'base64'));
};
await take('app-bidding', bidding);
await take('app-trick', playing, () => page.getByRole('button', { name: 'Herz Bauer' }).tap());

// What others show of a link: the first screen without its buttons. Some of them cut out the middle square, so the title has to fit in there.
const site = await serve(import.meta.dirname);
const preview = await browser.newPage({ viewport: { width: 1200, height: 630 } });
await preview.goto(site.address, { waitUntil: 'networkidle' });
await preview.addStyleTag({ content: '.welcome > :not(h1, .lead) { display: none } .welcome { zoom: 0.78 }' });
await preview.screenshot({ path: join(pictures, 'preview.jpg'), type: 'jpeg', quality: 88 });
await browser.close();
server.close();
site.server.close();
