---
name: dependabot
description: Handles a red Dependabot pull request the project's way, following docs/dependencies.md - the fix goes where the cause is, a fault in the setup to develop, code the update needs onto the pull request, never a version corrected by hand. Use when a Dependabot pull request fails CI, or the user mentions a red or stale Dependabot batch.
argument-hint: '[pull request number]'
arguments: [pr]
allowed-tools: Bash(gh pr list *) Bash(gh pr view *) Bash(gh pr diff *) Bash(gh pr checks *)
---

# Dependabot

Open Dependabot pull requests:

!`gh pr list --author app/dependabot --state open --json number,title,createdAt --template '{{range .}}#{{.number}}{{"\t"}}{{.title}}{{"\t"}}{{timeago .createdAt}}{{"\n"}}{{end}}'`

## How to work

- Read `docs/dependencies.md` first: the rules live there and are not repeated here. The two that are easiest to break:
  a version is never corrected by hand inside a Dependabot pull request, and none is closed by hand.
- Read the pull request (`$pr`, or ask which): `gh pr view <n>`, `gh pr checks <n>`, `gh pr diff <n>` — what moved,
  what failed. The failing check or test usually names it: a pair of versions that has to move together, or the
  package.
- Put the fix where the cause is. A fault in the setup — a version that lives in two files, a pin Dependabot cannot
  see — goes to `develop` through a branch, so that the next batch is green as well. Code that the update needs — a new
  lint rule, a changed API — is a commit onto the pull request's branch, and the batch is merged with it. An update that
  needs more than a commit gets an `ignore` entry with its reason on `develop`, whose push starts a fresh batch without
  it; the entry goes once the update is done by hand together with its code.

## The report

The cause (what broke, where) → the fix, before → after → what the user has to do or comment. Nothing is pushed and
no comment is posted without the user's word.
