# Angular Coding Rules: this app

What holds only here, on top of `angular-style.md`, the general rules.

- **The app knows no rule of the game.** What may be done comes with the screen, together with the number that does it; what is missing there
  cannot be done. A condition that repeats a rule belongs into the server.
- **Every word a person reads or hears** is in `texts/texts.ts`: one text with placeholders, filled by name, never put together from pieces.
  ESLint refuses German letters anywhere else. Only `index*.html` has words of its own: they are there before the app is.
- **Class names** are camelCase BEM: `seatCard`, `seatCard__name`, `seatCard--mine`. Stylelint checks it.
- **No component library.** Dialogs and menus are the browser's own (`popover`, `details`).
- Specs get their screens from `testing/example-factories.ts`. A layout rule is held by measured positions at a given screen size, never by
  comparing pictures.
- End-to-end flows go through the page objects in `e2e/pages`, which find everything by its words, taken from `texts.ts`.
