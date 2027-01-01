---
name: security-audit
description: Audits the app as it is against docs/security.md - whether every layer still enforces what the document says, whether the event has come that changes an accepted risk, what has drifted - and writes the findings to work/security-audit-<date>.local.md. For the whole system, not a diff (a diff is /security-review). Use when the user asks for a security audit or a security check of the app. Read-only; it proposes changes to the document, the code and the plan and makes none.
disable-model-invocation: true
---

# Security audit

`docs/security.md` is the model: who is trusted with what, what each layer enforces, the risks we take with the event that would change each
of them, and what to settle before going online. This skill does not repeat it; it checks the app against it.

## How to work

- Read `docs/security.md` first. Then verify every statement about a layer against the file it names, and every risk against its event.
  Statements, not impressions: a finding names the file and line, what the document says and what the code does.
- Evidence first: tests already hold much of it — `ServerTests` (headers, broken requests), `RoomRegistryTests` and `WorkersTests` (the limits),
  `RoomTests`, `ScreenTests` and `GameTests` (what each seat may do and see), every end-to-end flow (the page policy, the cookie). Read them, run
  them when a doubt remains; a gap in them is a finding too.
- What usually drifts: an address in `RoomEndpoints.cs` that changes a table without `Room.Do`, a command there that does not ask what stands
  against it, a field in `RoomScreen` that tells more than the seat knows, something new that is written to disk or to a log, a page that
  loads from elsewhere.
- Stay in this thread. No agent fan-out without telling the user what it costs first.
- A weakness is reported, not fixed.

## Evidence beyond the code

- **Known vulnerabilities:** `npm audit` in `app/`, `dotnet list package --vulnerable --include-transitive`, and the open Dependabot alerts
  (`gh api "repos/{owner}/{repo}/dependabot/alerts?state=open"`, which asks). Judge whether it is reachable: a lint tool is not the shipped app.
- **Age of the image:** `gh run list --workflow docker-publish.yml`. A fix in .NET only reaches the server with the next image.
- **The history:** secrets in any commit, not only in the working tree.
- **The site as in operation,** locally: the way `check.sh --e2e` starts it, with names and ports of its own, removed again afterwards.
  `docker inspect` says which user each container runs as, which ports are open and what its environment holds.
- **The site itself:** only on the user's word, and read-only: GET and HEAD, for the headers, the certificate and the way from HTTP to HTTPS.
  Never open a table there.

## The report

`work/security-audit-<yyyy-mm-dd>.local.md` (git ignores it), written for the user:

1. **Verdict:** does the app match its document; the three findings that matter most.
2. **Findings,** each: where (file and line) · what the document says · what the code does · fix now, fix soon, or accept and write down · the
   proposed change · how to verify it.
3. **Drift:** statements that no longer hold, and risks whose event has come.
4. **Not covered:** what could not be verified, and what it would take.
