# UX review, 2026-12-31

Findings, ordered by effect for players. The finished ones (1, 2, 4 to 8, 12) are taken out; the numbers stay.

- **Played on:** iPhone 15 (WebKit) and Pixel 7 (Chromium), upright and in landscape; a computer at 1280 px; two people on
  two phones; in addition the size of an iPhone SE.
- **State:** `localhost:5092` served a build from 10:54, older than the code. Findings 1, 2, 3 and 6 to 8 were therefore
  repeated on a build of `a4e0a24`, the others on `541962b`, whose code for them is the same. Seconds refer to the shipped
  pauses.
- **Screenshots:** `C:/Users/jjerm/AppData/Local/Temp/claude/s/862327265636/scratchpad/ux/<name>.png`, a temporary folder.
  The CSS tried out for findings 2 and 4 lies beside it: `uxscripts/panel.css`.
- **"Planned"** means: already in `work/plan.md`; here stands only what is missing there.

## 3. One swipe back and the game is gone

Screen: `60-after-back-iphone`

**Problem.** The back gesture (the first card lies 12 px from the edge where it starts) leads to the lobby without a
question, and so does opening the app again after closing the tab. The lobby says "Im Moment ist kein Tisch offen",
although the server still holds game and seat. A solo game is never listed, a table for friends vanishes from the list
once nobody is there. Only the browser's forward button or the exact address leads back. `product.md` promises that a
lost connection does not lose the seat.

**Fix.** Remember the last table in the browser (`stored('sidibarrani.table', '')`). The lobby asks
`GET /api/rooms/{code}` and, if `isSeated`, shows "Weiterspielen" as its first, golden button.

## 9. Joining by link has three dead ends

Screens: `33-share-home-network-pixel`, `31-guest-arrives-pixel`, `32-guest-cancelled-name-pixel`,
`61-late-visitor-pixel`

**Problem.** (a) In the home network, over `http://192.168…`, "Link teilen" does nothing: browsers offer neither sharing
nor the clipboard there, and the click ends in an error (`table-setup.component.ts:108`). For the same reason the screen
does not stay on. (b) A guest sees "Tisch 539R36" and four boxes, but neither the name of the game nor who invites;
"Hier sitzen" opens a bare browser dialog for the name. (c) Whoever comes during a game reads "Wähle zuerst einen
Platz", and there is none.

**Fix.** (a) Always open a sheet with the link and a QR code (promised in `product.md`), copying as an extra; HTTPS at
home too. (b) Without a seat: "Anna lädt dich zu Sidi Barrani ein" and the name field of the lobby above the seats. (c)
"Spiel läuft" and "Platz übernehmen" at the AI seats: `Room.Sit` already allows it, only `CanSit`
(`RoomScreenMapper.cs:54`) does not.

## 10. The default deck is too small for a phone

Screens: `59-hand-french-jass` against `59-hand-french-bellot`, `91-slow-blank-card-pixel-1`

**Problem.** On an iPhone 15 the digits are 7.5 px high, that is 1.2 mm. Bauer, Dame and König carry no letter and show
half a picture in the fan. The second deck has digits about twice as high and letters, but it can only be chosen in the
menu of a running game. On a slow mobile network (150 ms, 1.6 Mbit/s) the first hand stays white for about 1 s, played
cards for up to 0.5 s.

**Fix.** The app draws number or letter (B, D, K, A) and suit into the upper left corner, at least 14 px high, for decks
with `"index": false` in `deck.json`. Offer the deck in the lobby too. Load all 36 pictures when the table opens.

## 11. Waiting: for whom, and why?

Screens: `46-waiting-after-round-iphone`, `41-beat-gone-iphone`, `36-guest-after-rule-change-pixel`,
`71-dead-line-banner-pixel`

**Problem.** If the host changes a rule, the guest's
"Bereit" disappears silently, and each waits for the other. When a connection dies without notice, the player sees
nothing for up to 45 s, and a played card falls back without a message. If the attempt to reconnect hangs, nothing tries
again: the banner was still there 90 s after the line was back.

**Fix.** For everybody: "Anna hat die Regeln geändert:
Zielpunkte 500. Nochmals bereit?" On the own turn, besides the planned sound, the page title "Du bist an der Reihe". In
`live.ts`, start the silence timer in `open()`, not only with the first message, and react to the browser's `offline`
event.

## 13. Rules and words cannot be looked up

Screens: `81-menu-desktop`, `20-speakFirst-iphone`, `02-lobby-noname-iphone`

**Problem.** `product.md`: "The rules in force are visible at any time during the game." The menu holds pace, sounds, deck
and "Spiel verlassen". Whoever plays for the first time meets Sidi and Barrani without a word. And without a name,
the first tap shows a narrow notice at the top edge instead of leading to the field.

**Fix.** "Regeln" in the menu: `app-rule-editor` with `isEditable` off, above it five lines on bidding, ▲ Obenabe, ▼
Undenufe, Sidi ×2 and Barrani ×4. Without a name: focus the field, message
right below it.

## 15. With a screen reader one does not learn what the others do

Screens: `80-keyboard-focus-desktop`, `81-menu-desktop`

**Problem.** Own cards and buttons have good names, but bids and cards of the others are never announced, and a card in
the trick does not say whose it is. The result gets no focus.

**Fix.** One hidden line with `aria-live="polite"`: "Köbi bietet 60 Schaufel", "Trudi spielt Herz 8", "Stich für euch".
Result as `<dialog>`: focus and Escape then come with the browser. (The menu is a `popover` already.)

## 16. From a second review of the new table (2026-12-31)

Ordered by effect; the rest of that review is worked in.

- **Phone on its side:** while cards are played the table keeps the left half, the cards of a trick are only 42 px wide, and
  the right half holds one sentence. Give the table the full width after the bidding.
- **Names jump during the bidding:** with a first bid a name moves up by 17 px, at the end both side names drop by about
  100 px. Reserve the lines for bid and "spielt aus" from the start.
- **The question "Sidi?" to somebody else** is now named ("Sagt Anna Sidi?"), but the others do not see how long it stays.
- **"schnell":** the announcement still covers the first card. Its length should follow the pace.
- **The open last trick changes** when somebody puts the next one away. Keep showing the one that was opened.
- **Smaller:** from 100 on, "100 ♣ bieten" breaks into two lines on iPhones; "Französische Jasskarten" is cut off in the menu;
  a "Weiter" from before a raise looks like a new one; reloading during "Barrani?" shows "0" in the panel; "Zielpunkte 500" in
  the rules is "Ziel 50" at the table.

## Worth keeping

From the start page to the cards in about a second; two taps for a card; large buttons; text contrast of at least 4.7:1;
reloading leads straight back to the seat; the layout on the computer.
