# Updating dependencies

Dependabot opens one pull request a week for each kind (`.github/dependabot.yml`), and CI plays the end-to-end games on it. Its security
updates come at once. A rule that holds something back says there why.

**A red one** gets its fix where the cause is: a fault in the setup on `develop`, code that the update needs on the pull request itself. A version
is never corrected by hand in there, and none is closed by hand: Dependabot would skip that release from then on.

**By hand,** because a new version number is not enough:

| What | Where |
| --- | --- |
| .NET, a new major | `global.json`, `TargetFramework` in `Directory.Build.props`, the images in `Dockerfile` and `Dockerfile.offline` |
| Angular, a new major | `npx ng update @angular/cli @angular/core angular-eslint` in `app/`; it also changes the sources and TypeScript |
| Node, a new major | `.nvmrc`, `Dockerfile` and `Dockerfile.offline` |
| `MSTest.Sdk` | the first line of `SidiBarrani.Tests.csproj`: no package reference, so Dependabot does not see it |
| TorchSharp | all four packages together, then a short `learn` (`docs/ai.md`) |
| `YamlDotNet` | goes as soon as Aspire itself asks for a version without the vulnerability |
| `openapi-typescript` | gets no more updates: a successor is to be found |
