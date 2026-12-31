# Angular Coding Rules

Project-agnostic: the same rules for every project. Anything that names a product's features, audiences or
language policy belongs in that project's own docs, not in this file.

## How to propose changes

When proposing edits (especially AI-assisted):

- If you provide a patch/diff, it must be directly applicable, avoid abstract instructions if possible

## Tooling (the enforced part)

Formatting and most style rules are **tool-enforced** — don't argue them by hand, run the tools:

- **Prettier owns all formatting** (`npm run format` / `format:check`): 2-space indent, single
  quotes, trailing commas, `printWidth` 140, semicolons. Width-driven breaking: a call/signature
  stays on one line if it fits, otherwise **every** argument goes on its own line with the closing
  `)` on its own line — never a mixed form. Don't hand-tune line breaks against the formatter.
- **ESLint** (`npm run lint`, type-aware): typescript-eslint `strictTypeChecked` +
  `stylisticTypeChecked`, angular-eslint recommended + template rules, plus
  `explicit-function-return-type`, `explicit-member-accessibility`, `switch-exhaustiveness-check`
  (a switch over a union names every case or has a `default`) and a blank line before `return`
  wherever a statement precedes it (`@stylistic/padding-line-between-statements`, the one layout
  rule Prettier leaves open). The config (`eslint.config.js`) documents every deliberate deviation
  with a comment.
- **tsconfig** is strict incl. `noUncheckedIndexedAccess` and `strictTemplates`.
- Generated code (e.g. a generated API client) is excluded from lint and format — never hand-edit
  it; the concrete paths live in the ignore lists of the tool configs.
- Spec files and shared testing helpers relax exactly three rules (`no-non-null-assertion`,
  `no-empty-function`, `require-await`): tests state assumptions and stub interfaces.
- Specs are also checked by `@vitest/eslint-plugin`: its recommended rules plus the form of the
  Testing section (`it` titles start with `should`, hooks first and in order, at most one `describe`
  between the unit and its tests).
- Inline `eslint-disable` needs a reason comment on the line above; prefer fixing over disabling.

## Style beyond the tools

- Prefer blank lines to group logical steps; keep a blank line before and after a multiline
  statement.
- One-line expressions can (no must) be grouped together without newlines.
- Minimize indentation depth where the formatter leaves a choice, e.g. prefer

  ```
  const foo: Bar = xyz
    .flatMap(...)
    .map(...);
  ```

  over introducing an extra indented continuation line.

## Type safety

- Prefer explicit types for variables and return types (return types and member accessibility are
  lint-enforced; local annotations are welcome even where inferrable — `no-inferrable-types` is off).
- No `any` (lint-enforced); `unknown` + narrowing at trust boundaries (JSON.parse, claims, DOM).
- Avoid `as const` unless there is a strong reason (non-empty tuple types like `[Foo, ...Foo[]]`
  for known-non-empty arrays are such a reason).
- Converge `undefined` and `null` to one of the two (try to avoid both for a type).
  Since optional arguments implicitly have `undefined` it would usually be
  `undefined` for those cases but otherwise (e.g. for input signals) `null` is fine.
- No non-null assertions (`!`) in production code — narrow with a guard and throw early instead
  (specs may use `!`).

## Naming

- No abbreviations like `el`, `ast`, `doc` unless extremely obvious.
- Prefer longer, descriptive names: `noteElement`, `measureDocument`, etc.
- Selectors: components are **elements** `app-…` (kebab-case), directives are **attributes** `app…`
  (camelCase) — both lint-enforced, so an attribute component is not an option.

## Responsibilities

- Try to write declarative, functional-ish, compact, elegant code
- Prefer to throw/validate early over defensive checks everywhere.
- Keep “ugly” logic concentrated in a single method with a clean signature.
- Prefer signals (`signal`/`computed`/`linkedSignal`) and `effect` over lifecycle hooks; prefer
  `inject()` over constructor parameters. A constructor body is fine for one-time wiring
  (`DestroyRef.onDestroy`, observers).
- A component's effects run before the bindings of its own template are applied. An effect may read
  an element that a signal query found; what the template only binds onto it (an `[id]`, an
  attribute, a class) is not there yet. A spec that creates and refreshes a component in one step
  never sees the gap.
- A `linkedSignal` looks at its source when it is read; an effect runs whenever its dependencies
  changed. An effect that resets a flag when a condition turns false is therefore a latch, not a copy
  of state: as a `linkedSignal` it misses a change nobody read (true → false → true). Before an
  effect becomes derived state, a spec holds exactly what the effect does.
- A view query (`viewChild` and friends) is usually a symptom — ask who owns the thing first. A
  component that needs _an_ element makes it its own host and reads `inject(ElementRef)`; a child that
  needs data is handed it rather than told to fetch again. Two components loading the same data
  is the bug, and no amount of "reload now" between them fixes it.
- What survives that question is legitimate: a parent orchestrating the child it exists to wrap, a
  third-party mount point, a library trigger kept out of the callers. Say which in a comment, and
  prefer the type over a template-reference name.
- **No method calls in template bindings** — a binding reads signals, properties and literals; only
  event handlers call methods. This holds for every binding (interpolation, property, attribute,
  class and style bindings, `@if`/`@for`/`@switch`/`@let`, host bindings) and for calls on a value
  too (`names().join(', ')`, `link.startsWith('/')`). Not calls, and fine as they are: reading a
  signal (`count()`), indexing a constant lookup (`labels[row.mode]`) and a plain expression
  (`row.startedUtc === null`, `row.done ? 'done' : 'open'`). With `OnPush` a view refreshes when a
  signal it read changes, and a method hides what it reads: non-signal state behind it goes stale
  silently, the result is recomputed on every check instead of once per change, and a new object
  per call churns child inputs. The value comes from one of three places — ask in this order:
  1. Whoever already knows it delivers it: the data source (an API resource, a library's output), or the
     function that builds the data. A flag that restates a rule of the data source is delivered by it, never
     derived a second time.
  2. A value of the component is a `computed`.
  3. A value per list row belongs to the row: one `computed` maps the list to row views, or the row
     becomes a child component that derives from its input — never a method that takes the row as
     an argument. A row view that is only displayed extends the thing
     (`interface <Thing>View extends <Thing> { … }`); one whose thing is handed on to a child wraps
     it (`{ thing, … }`) — a copy is a new object every time the `computed` reruns, and a child
     that reacts to its input would react without cause. A view that replaces one of the thing's lists
     with views of its own (a parent with the views of its children) wraps it too, or it would carry both lists.

  The stock lint rule (`@angular-eslint/template/no-call-expression`) cannot enforce this: it has no
  type information and flags every signal read. It is a review point.

- With component input binding the router sets **all** inputs of a routed component and writes
  `undefined` for keys the route does not carry — input defaults do not survive routing. Route only
  to page components whose inputs are exactly the route's info; a reusable component (defaults,
  host-provided inputs) is embedded by such a page, never routed directly.
- A handler that changes an open dialog's state reads the dialog signal, never the `@if` alias handed
  in as a parameter: when two changes land before the next render, the alias is still the old object
  and the second change silently drops the first — one guarded `updateDialog(update)` per component.
- `track` decides which child components survive a reload. Tracked by a key, a child stays mounted
  when the data behind the key is rebuilt, and whatever it copied from its inputs once goes stale;
  keys that can repeat (one record listed under two parents) identify nothing. Where a reload must remount,
  track the rebuilt view objects.

## Testing

- Two spec kinds, both named `<name>.spec.ts` next to the source: **unit specs** call exported
  functions directly (no Angular, no DOM); **component specs** render via `TestBed` against the
  component's declared seams (ports, injected services) with real DOM interaction. A file gets a
  spec when it has behavior that can be wrong — no `should create` filler; when trivial code
  becomes non-trivial, its spec arrives in the same change.
- A test shows what it depends on: the values its assertions rely on are stated in its body, arranged
  there or passed to the setup function, factory or named fixture it calls. Setup that the tests share
  and do not assert on (configuring `TestBed`, the component in its default state) goes into a
  `beforeEach`, or into a setup function where tests need different values; a little repetition is
  fine where it makes a test clearer, and a helper that has to clean up registers it with
  `onTestFinished`. Nesting stays shallow: at most one `describe` between the unit and its tests (a
  feature, or a scenario several tests share), and no hook reassigns what another one set. Arrange,
  act and assert are separated by a blank line.
- Names have three parts, the form xUnit-style suites write as `Unit_Scenario_ShouldBehaviour`:
  `describe('<unit>')` and `it('should <behaviour> when <scenario>')`, the scenario left out where
  there is none or where a `describe('when …')` names it. One behaviour per test, which may take
  several `expect`s; cases of one behaviour go into `it.each`.
- Shared test data comes from `testing/example-factories.ts` (`createExample<Thing>(overrides)`:
  minimal valid example + overrides partial, parents composed from child factories). Reusable
  seam fakes live next to them as `testing/<thing>.stub.ts`, and a helper that several specs share
  (a `render…` function, an action the standard API lacks) in `testing/` too. Extend these instead
  of inlining literals in specs.
- Component specs work the way a person does: they find elements by role, label or text
  (`page.getByRole`, `getByLabelText`, `getByText` from `vitest/browser`) and assert with the
  retrying `expect.element` and `expect.poll`. They act through `userEvent` where the input itself is
  under test (typing, keys, focus, pointer); a plain press clicks the found element directly, because
  a real click waits for the browser (about 50 ms against 2). A spec waits by hand
  (`fixture.whenStable()`) only before asserting that something did not happen, and such an assertion
  follows a positive one that proves the page is there. A selector is left for what has no accessible
  name (a drawing, a measured box, a hidden file input). They record calls in seam stubs and assert
  recorded calls plus what the page shows, not component internals. An input is found by its label,
  never by `input[name=…]`: a bound `[name]` next to `ngModel` feeds the directive and never reaches
  the DOM.
- Tests always run with coverage; the thresholds in `angular.json` are a **ratchet**: they sit at
  the achieved level, fail the build on regression, and are raised as coverage grows.
  Generated code and `testing/` helpers are excluded from the metric.
- E2e flows address elements the way a person does: by visible caption or accessible name. That keeps
  the test honest about the UI and doubles as an accessibility check, so a lost button label fails a
  test. A test id is a last resort for a structural anchor whose only alternative would be a styling
  class — never the default, and never a substitute for a caption that exists.
- E2e flows and cross-system contracts are separate later layers — component specs stub their
  seams and never talk to a real backend.

## Comments

- **English**, like the rest of the code — including `.scss` and template comments. Product-language text
  stays where it is _user-visible_: template text, labels, and quotes of such text inside a comment.
- No code comments unless absolutely needed: only when something is genuinely non-obvious and cannot be conveyed by good method/variable names. `// Arrange` / `// Act` / `// Assert` in tests is fine.
- Slightly more tolerance than for backend code for a short doc line on a component or a port — component contracts are read by people wiring them up — but the same test applies: it must say _why_, not restate the name.

## General guidelines

- Validate early, fail fast, avoid duplicated defensive programming steps
- No overengineering, converge coupled concepts; a cleanup has to leave the whole simpler, and
  removing one construct by adding indirection is not progress.
- Avoid silent/hidden lossy conversions or hidden assumptions
- Avoid magic numbers; gather constants at the top and name them clearly.
- A global util module holds only what is truly generic (date formatting, narrowing helpers). Domain logic stays
  with its domain: next to the component that uses it, or in a file beside the feature folder when several share
  it — never moved into a global util.
