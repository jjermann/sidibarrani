# Updating dependencies

Dependabot opens one pull request a week for each kind (`.github/dependabot.yml`), and CI plays the end-to-end games on it. Its security
updates come at once. A rule that holds something back says there why.

**A known hole** is nobody's work by hand as a rule. Dependabot proposes the version that mends it, for everything from npm and for the NuGet packages that
a project names. One that only comes in with another NuGet package it does not see: that is a warning in every build, and goes with an update of the
other one. Only in what ships (`Server`, `Offline` and all they use) a serious hole stops the build. If nothing is to be had and it cannot wait, a line in
`Directory.Packages.props` takes a newer version of the package behind it, with the reason beside it.

**A red one** gets its fix where the cause is: a fault in the setup on `develop`, code that the update needs on the pull request itself. A version
is never corrected by hand in there, and none is closed by hand: Dependabot would skip that release from then on.

**By hand,** because a new version number is not enough:

| What | Where |
| --- | --- |
| .NET, a new major | `global.json`, `TargetFramework` in `Directory.Build.props`, the images in `Dockerfile` |
| Angular, a new major | `npx ng update @angular/cli @angular/core angular-eslint` in `app/`; it also changes the sources and TypeScript |
| Node, a new major | `.nvmrc` and `Dockerfile` |
| `MSTest.Sdk` | the first line of `SidiBarrani.Tests.csproj`: no package reference, so Dependabot does not see it |
| TorchSharp | all four packages together, then a short `learn` (`docs/ai.md`) |
