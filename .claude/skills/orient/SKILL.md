---
name: orient
description: Gets Claude thoroughly and holistically acquainted with this project before any analysis or change - the start-here reading of CLAUDE.md, the documents it names, the code of the area at hand - and sets the standard for explanations. Use at the start of a session, after a compaction, when the user says "get acquainted" or "read the docs first", or before explaining how something works.
argument-hint: '[area or files to read in depth]'
---

# Orient

1. Do the start-here reading of `CLAUDE.md`, in its order and as completely as it asks: the file itself, the
   documents it lists, those it names for the task at hand, the last commits. The architecture overview is read in
   full each time: it is what keeps a change inside the design.
2. If an area was named — `$ARGUMENTS` — read its code and its tests, not the file names. An area with a `CLAUDE.md`
   of its own is a project of its own: its start-here reading comes first.
3. Say what you understood before proposing anything (CLAUDE.md asks for exactly this), in a reply the reader can
   review in one sitting: lead with the plan you carry over (from the docs, the area's own plan, earlier sessions) and
   the next step, and say where something contradicts it. The design in your own words, the rules that bind the task
   and what you looked for and did not find belong there as far as the task needs them; findings from the reading go
   where open topics are tracked, with a line each in the reply.

Explanations, now and afterwards, follow `CLAUDE.md` → Communication: layered (business → the concept today and
afterwards → the details), self-contained, before → after with a concrete example, a sketch where geometry or a flow
matters; a decision that blocks the next step is named as one, with options and a recommendation, and a choice within
the task's reach is made and named. Every proposal is measured against
the mantra: simple, elegant, converged, fitting the existing design and architecture — and a new concept or pattern
is called one.
