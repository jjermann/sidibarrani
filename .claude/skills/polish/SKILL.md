---
name: polish
description: Thorough, holistic review of this branch's changes against the project's design, guidelines and documents - fit, convergence, naming, texts, tests, documentation drift - with every finding explained before → after, and the mechanical ones fixed on request. Use when the user asks to review, polish or clean up the branch, the pull request or "the changes", or says the quality needs another round. Complements the built-in /code-review (bugs) and /simplify (local simplification).
argument-hint: '[focus] [fix]'
---

# Polish

## The changes

Working tree: !`git status --short`

Commits since develop: !`git log --oneline develop..HEAD`

Files changed since develop: !`git diff --stat develop...HEAD`

## What to check

The standards are the project's documents, not this file: `CLAUDE.md` (conventions, the working agreement, the
mantra) and what it names — the coding guidelines, the glossary, the architecture documents for the areas touched,
the document on security where the diff comes near it. Read the relevant ones before judging. Code that looks odd
was usually meant: before calling it a defect, find its intent in the documents or in the commit that introduced it
(`git log -S`), and say it.

Then, over the whole diff and not file by file:

- A new concept or pattern introduced without being named — the first thing to report.
- A second way to do what already exists (a parallel service, a duplicated shape, a synonym next to a glossary
  term) where converging would do.
- Names outside the glossary; texts outside the texts files; generated files touched by hand.
- Behaviour that can be wrong without a spec; a spec that asserts internals instead of behaviour.
- Documentation drift: a statement in `docs/` or `CLAUDE.md` that the diff makes false, a rule the diff changes
  without changing its document, an entry of the plan that the diff finishes and leaves standing.
- Style the tools do not catch: what the guidelines call a review point (a method call in a template binding, a view
  query without a stated reason), comments that restate the code, logic in a place the documents assign to another.

## The report

Findings by weight. Each: where (file and line) · what the code does · which rule or document it strains · the fix
as before → after (a `diff` block of the real code) · whether it is mechanical or a design question (then options and
a recommendation). Say what you verified by running (lint, format, tests) and what you only read. Nothing is dropped
silently: a point considered and left as it is gets one line saying why.

With `fix`: apply the mechanical findings, run the checks `CLAUDE.md` → Commands names for what was touched — lint,
format, tests, and the end-to-end flows where the change can reach what they cover — and report what changed. Design
questions stay with the user.
