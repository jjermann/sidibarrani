# Angular Coding Rules: this app

What holds only here, on top of `angular-style.md`, the general rules.

- **The app knows no rule of the game.** What may be done comes with the screen, together with the number that does it; what is missing there
  cannot be done. A condition that repeats a rule belongs into `Rooms`.
- **Every word a person reads or hears** is in `texts/texts.ts`: one text with placeholders, filled by name, never put together from pieces.
  ESLint refuses German letters anywhere else. Only `index*.html` has words of its own: they are there before the app is.
- **Class names** are camelCase BEM: `seatCard`, `seatCard__name`, `seatCard--mine`. Stylelint checks it.
- **No component library.** Menus, windows and the pages that a row opens are the browser's own (`popover`).
- Specs get their screens from `testing/example-factories.ts`. A layout rule is held by measured positions at a given screen size, never by
  comparing pictures.
- End-to-end flows go through the page objects in `e2e/pages`, which find everything by its words, taken from `texts.ts`.

## The look

`styles.scss` holds all of it, one way for each thing; a component only says where its own things lie. Nothing changes its size when it opens.
- **Page:** the title top left (26 px, white), before it ‹ as the way back; the start page alone has the large name. What a row opens is a page.
- **Box:** what belongs together, with a title (20 px, white) and a line below it. **Row** in a box (52 px, words of 16 px): it leads on, or sets
  something; on the right is a switch, or the value and ›, the only arrow. **Button:** it does something; red only gives up a game or a table.
- **Window:** over a page, closed with "Schliessen". The cards are chosen in one, because it leaves the own hand in sight.
- **Gold:** filled it is the one next step, at most once on a page; as an edge it is what counts right now: chosen, asked, typed in, winning.
- **Words:** white in titles, warm to read or touch, soft for values and explanations, never below 14 px. Bare words are never to be touched.
- **Hand:** what may not be played lies lower and dark, and only the card that was touched once stands up.
