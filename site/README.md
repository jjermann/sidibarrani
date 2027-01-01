# The page

What stands at https://jjermann.github.io/sidibarrani/: what the game is, how it gets onto one's own device, and below it, in `app/`, the
game itself. Plain files for GitHub Pages, nothing is fetched from elsewhere.

```
docker build -f Dockerfile.offline --output artifacts/phone .
node site/build.mjs artifacts/phone <output folder, new or empty>
```

The output folder is what gets published. An app with other card pictures than those in `decks/` is refused: older builds carry some that must
not be passed on. To try it, serve the folder with any file server; over `http://localhost` Chrome and Edge offer installing as they will later.

## How installing works

- **One manifest.** The page links to the one of the app. Name, start address, scope and id are therefore those of `app/`, wherever somebody
  installs from.
- **Chrome, Edge and relatives** say with `beforeinstallprompt` that they could install. The gold button then opens their own question. On a
  computer they move this page into the window of the app, and `page.js` leads on to `app/`.
- **Safari** offers no such button, so the page shows the steps. It starts what the manifest names, also from an iPhone's home screen.
- **The words of the menus** are those of January 2027, from the German guides of Apple (iOS 27, iPadOS 27, macOS 27) and Google, and from the
  language files of Chrome 159 and Edge 159. They change about every year; "Teilen" in Safari moved with iOS 26 and again with iOS 27.

## How an update arrives

The next version goes to the same address, all of its files at once. Whoever has the app gets it without doing anything, see "Alone on the device" in
[docs/architecture.md](../docs/architecture.md); what must stay the same for that is there too. So nothing goes out but
the files that CI has built and played for that commit (`./check.sh --phone`): what is on a phone cannot be taken back.

## Origin

| File | From |
| --- | --- |
| `pictures/` cards and back | `decks/french-jass`, scaled down by `take-pictures.mjs`, which also makes the next two |
| `pictures/app-*.webp` | The app with that deck, 390 x 844. The round is laid out so that it shows the hand, the bids and the trick of the page |
| `pictures/preview.jpg` | The first screen of this page at 1200 x 630; without its buttons; the text stays within the middle square, which some apps cut out |
| `pictures/address.svg` | The address as a QR code, drawn by `app/src/app/room/qr-code.ts` |
| `lettering.woff2` | [Roboto Serif](https://github.com/googlefonts/RobotoSerif), condensed and bold, cut down to the letters needed; SIL Open Font License 1.1, named in the file |

The address itself stands in `index.html` (for the link preview), in `404.html` and in the QR code. Everything else is relative.
