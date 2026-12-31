---
name: fresh-review
description: Has a reader who did not build the change review it - a fresh agent that gets what the branch is meant to do and its diff, not this session's reasoning - and then judges what comes back in this session, which knows the intent. Use before calling a branch finished, when the user asks for an independent or a second review, and from /implement.
argument-hint: '[what the branch is meant to do, where no ticket says it]'
---

# Fresh review

This session cannot see the blind spots of its own reasoning, so a reader who did not build the change goes first.

1. **What the branch is meant to do.** With a ticket, the plan in its description; without one, the task as the user
   stated it, in a few sentences: what was asked, not how it was built.
2. **The reader.** A fresh agent, one without this conversation, gets that text and the branch's diff
   (`git diff develop...HEAD`), not this session's summary, which it would tend to confirm. It looks for defects, for
   what the diff does beyond or against what was asked, and for a concept, a pattern or a second way of doing something
   that nobody agreed to; it reports with evidence and changes nothing.
3. **Judging.** This session, which knows the intent, judges what comes back: a defect is reproduced and fixed, with a
   spec that failed before the fix; what is intended is answered from the documents, which gain the sentence if it is
   missing; a design question goes into the report for the user.

How deep the review goes follows what could go wrong, not the size of the change. For a contained change the built-in
`/code-review`, which reads the diff in a context of its own, is usually enough. A new pattern or concept, a format that is stored or handed
to others, or a place where a mistake is costly is worth the agent, and a second round when the first found a real
defect. Tell the user what a round will cost before it starts (a deep one on a large branch has taken about half a
million tokens).
