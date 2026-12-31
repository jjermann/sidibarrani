# C# / .NET Coding Rules

Project-agnostic. Anything that names this product's aggregates, audiences or language policy belongs in
the project's own docs, not in this file.

## How to propose changes
When proposing edits (especially AI-assisted):
- If you provide a patch/diff, it must be directly applicable, avoid abstract instructions if possible

## Tooling (the enforced part)

- **`.editorconfig` (repo root) is the single source of truth** — Roslyn keys and `resharper_*`
  keys live there; there is no team DotSettings file and none should be added.
- Style analyzers run **in the build** (`EnforceCodeStyleInBuild` + `AnalysisLevel
  latest-recommended` + `TreatWarningsAsErrors`): never-`var`, file-scoped namespaces, namespace =
  folder, braces, accessibility modifiers, unused usings, whitespace (IDE0055),
  unused parameters, plus the CA quality rules. Every disabled rule sits in `.editorconfig` with a
  one-line reason — escalations/suppressions happen there, not via attributes or `#pragma`. The one
  local exception is `#pragma warning disable IDE0046` around a guard that returns before a fallback
  `return`: the analyzer would fold both into one conditional expression, and the guard reads better.
- ReSharper-only rules (argument/parameter wrapping `chop_if_long`, blank line before `return`,
  operators at line starts, max line length 140) are checked by ReSharper/`jb inspectcode`, not by
  `dotnet build` — Roslyn has no wrapping rules.
- `dotnet format <solution> --severity warn` auto-fixes the Roslyn-enforced part and sorts the
  `using` directives — their order is the one style rule the build does not check.
- A single test run can collect coverage via the referenced Microsoft.Testing coverage extension
  (`-- --coverage --coverage-output-format cobertura`); the quality-gate script runs all test
  projects inside one `dotnet-coverage collect` session (server mode, repo-local dotnet tool) and
  enforces ratchet thresholds on its line and branch rates. One
  session, because it measures the union directly: merging per-project reports afterwards loses
  the branch data of partially covered lines. Excluded is only unreachable-by-design code
  (generated code, hosting/tooling bootstrap) — the numbers are meant to be honest.
- A quality-gate script at the repo root runs the whole chain (build, tests, lint/format checks,
  and `jb inspectcode` when installed) — see the project docs for its name.

## Style & formatting
- 4-space indentation; max line length 140 (wrap, don't fight it).
- File-scoped namespaces (`namespace Foo.Bar;`).
- One type per file; folder structure mirrors the namespace.
- No `partial` classes. Prefer `private static readonly Regex Foo = new("...", RegexOptions.Compiled);` over `[GeneratedRegex]` (which forces `partial`).
- Extension methods always use the C# 14 `extension(...)` block syntax — never classic `this`-parameter extension methods (convention only — no analyzer checks this).
- Explicit `using` directives at the top (System first, then alphabetical); no unnecessary usings.
- Explicit types over `var` — always write the type (`List<FooEntity> foos = ...`).
- Primary constructors for classes with dependencies; assign them to private get-only properties:
  ```csharp
  public class FooHandler(IBarRepository barRepository)
  {
      private IBarRepository BarRepository { get; } = barRepository;
  }
  ```
- Newline before and after `return` when the method body has multiple statements.
- Target-typed `new()` where the type is obvious from context (e.g. in mappers returning a known type).
- Lambda/method call formatting mirrors the frontend rules: few/short args on one line, otherwise **every** arg on its own
  line (including `ct`), closing `);` on the last argument line — never a mixed form with several args per line.
- Blank line after any multiline statement before the next statement.

## Type safety & data shapes
- DTOs/resources are `sealed record` with `required` init-only properties:
  ```csharp
  public sealed record FooResource
  {
      public required string Id { get; init; }
      public required int Count { get; init; }
  }
  ```
- Options classes use `required` init properties with `[ConfigurationKeyName(...)]` bindings.
- Enums serialize as strings (global `JsonStringEnumConverter`); prefer enums over magic strings.
- Strings are ordered ordinally (`OrderBy(x => x.Name, StringComparer.Ordinal)`, `Order(StringComparer.Ordinal)`) —
  the default comparer follows the host's culture, so the same data would come out in a different order on
  another machine.
- Nullability annotations are respected everywhere; avoid `!` except for framework-guaranteed values (e.g. configuration reads validated at startup).
- Collection parameters: `ICollection<T>`/`List<T>` for materialized inputs; `IEnumerable<T>` only for genuinely deferred/LINQ-style pipelines.
- Resources: prefer explicit fields when the domain has fixed roles, not a generic list that the reader has to index into.

## Naming
- No abbreviations unless extremely obvious; `ct` for `CancellationToken` parameters is the established exception.
- Handlers: `<Verb><Thing>CommandHandler` / `Get<Thing>QueryHandler`; commands/queries mirror the name without `Handler`.
  If the codebase separates audiences, the audience is part of the **name**, not only of the namespace.
- Mappers: static `<Thing>Mapper` classes with `Map` methods.
- Tests: `Unit_Scenario_ShouldBehaviour` (`Order_Submit_WithoutItems_ShouldThrow`, the scenario left out where there is
  none), Arrange–Act–Assert with the phases marked `// Arrange`, `// Act`, `// Assert`, assertions with Shouldly.
- No method overloads — give each variant its own name (`Map` / `MapItem`, not two `Map`s).
- Names use only the established domain terms (ubiquitous language) — never a fresh synonym next to an existing term.
- A view that shows another audience's data **wraps** that audience's resource instead of duplicating its shape.
- New cross-cutting services/concepts (loaders, access helpers, …) are design decisions — propose them explicitly before
  introducing them; prefer extending an existing concept over adding a parallel one.

## Responsibilities
- Write declarative, functional-ish, compact code (LINQ chains over loops where readable).
- Validate early, fail fast; avoid duplicated defensive checks.
- Keep "ugly" logic concentrated in a single method with a clean signature.
- Constants at the top of the file with clear names; no magic numbers/strings inline.
- Domain extensions are the aggregates: intentional operations only (`Create`/`Rename`/`Complete`/… — no generic `Update` grab-bags), and business invariants (as thrown exceptions) live there. Handlers orchestrate (load → domain call → map) and only host checks that need repository queries.
- Handlers are short and simple — a handful of statements. Anything beyond load → domain/mapper call → return is a smell; move it to the domain or a mapper.
- Resource composition belongs in static mappers; a handler that builds a resource inline is a smell.

## Comments
- **English**, like the rest of the code — including where the product language differs. Product-language
  text belongs in *user-visible* strings only (exception messages, resource/UI strings) and may be quoted
  inside a comment. Domain terms follow the code language; never invent a second vocabulary.
- **Every comment must earn its place** — the default is none. Write one only when the code cannot carry the information: surprising external-system behavior, a rule that a future reader would otherwise "fix" (e.g. why an unknown key must look like "no access"), or a constraint that isn't visible locally (e.g. why a lookup must go through the change tracker).
- This includes `///` XML docs — they are **not** exempt. A `///` that restates the type or method name is noise; delete it.
- Never comment *what* the code does, only *why* it must be that way. Design rationale that a maintainer needs but the call site doesn't belongs in `docs/`, not above the method.
- `// Arrange` / `// Act` / `// Assert` in tests is fine.

## General guidelines
- No overengineering, converge coupled concepts.
- Avoid silent/hidden lossy conversions or hidden assumptions.
- Prefer throwing meaningful exceptions over returning nulls/defaults on unexpected states.
