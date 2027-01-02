# The page

What stands at https://jjermann.github.io/sidibarrani/: what the game is, how it gets onto one's own device, and below it, in `app/`, the
game itself. Plain files for GitHub Pages, nothing is fetched from elsewhere.

```
docker build --target offline --output artifacts/offline .
node site/build.mjs artifacts/offline <output folder, new or empty>
```

The output folder is what gets published. An app with other card pictures than those in `decks/` is refused: older builds carry some that must
not be passed on. To try it, serve the folder with any file server; over `http://localhost` Chrome and Edge offer installing as they will later.

## How installing works

- **One manifest.** The page links to the one of the app. Name, start address and id are therefore those of `app/`, wherever somebody
  installs from. Its scope is the folder above, where a server has the online half; here that takes in this page.
- **Chrome, Edge and relatives** say with `beforeinstallprompt` that they could install. Then the gold button opens their own question, and
  the steps by hand are folded away under "Klappt es nicht?". On a computer installing moves this page into the window of the app, and
  `page.js` leads on to `app/`.
- **Without that word** the steps through the menu stand there from the start, and below them one sentence says where to find the app if it
  is installed already. Silence proves nothing: Chrome asks for a tap and some half a minute on the page first, and offers nothing twice. When
  the offer comes, the page changes to the button; steps that somebody is reading stay open and in place.
- **Safari** offers no such button, so the page shows the steps. It starts what the manifest names, also from an iPhone's home screen.
- **Firefox on a computer** installs nothing for this page: it says that one plays right there, also without internet after the first time.
- **The words of the menus** are those of January 2027, from the German guides of Apple (iOS 27, iPadOS 27, macOS 27) and Google, and from the
  language files of Chrome 159 and Edge 159. They change about every year; "Teilen" in Safari moved with iOS 26 and again with iOS 27.

## How an update arrives

The next version goes to the same address, all of its files at once. Whoever has the app gets it without doing anything, see "The offline half" in
[docs/architecture.md](../docs/architecture.md); what must stay the same for that is there too. So nothing goes out but
the files that CI has built and played for that commit (`./check.sh offline`): what is on a phone cannot be taken back.

## Origin

| File | From |
| --- | --- |
| `pictures/` cards and back | `decks/french-jass`, scaled down by `take-pictures.mjs`, which also makes the next two |
| `pictures/app-*.webp` | The app with that deck, 390 x 844. The round is laid out so that it shows the hand, the bids and the trick of the page |
| `pictures/preview.jpg` | The first screen of this page at 1200 x 630; without its buttons; the text stays within the middle square, which some apps cut out |
| `pictures/address.svg` | The address as a QR code, drawn by `app/src/app/invite/qr-code.ts` |
| `lettering.woff2` | [Roboto Serif](https://github.com/googlefonts/RobotoSerif), condensed and bold, cut down to the letters needed; SIL Open Font License 1.1, named in the file |

The address itself stands in `index.html` (for the link preview), in `404.html` and in the QR code. Everything else is relative.
