#!/usr/bin/env bash
# Everything CI checks, in two parts that run beside each other there:
#   ./check.sh          C# and app; with --e2e also whole games against the site as it runs in operation, with both halves of the app
#   ./check.sh --alone  the half for playing alone by itself: builds it into artifacts/alone and plays it where there is no server
set -euo pipefail

# What hangs ends by itself and says so: otherwise whoever waits for it waits for nothing.
if [ -z "${HAS_LIMIT:-}" ]; then
  code=0
  HAS_LIMIT=1 timeout --kill-after=30s 20m "$0" "$@" || code=$?
  [ "$code" -ne 124 ] && [ "$code" -ne 137 ] || echo "Stopped after 20 minutes: something hangs." >&2
  exit "$code"
fi

cd "$(dirname "$0")"

if [ "${1:-}" = "--alone" ]; then
  echo "== The half for playing alone, by itself"
  # Whoever still has the version that was published first has to get this one. Its files stand on the branch gh-pages.
  git fetch --quiet origin gh-pages
  mkdir -p artifacts/first-version
  git archive FETCH_HEAD:app | tar x -C artifacts/first-version
  rm -rf artifacts/alone
  docker build --quiet --target alone --output artifacts/alone .
  (cd app && npm run --silent e2e -- offline)
  echo "all good"
  exit
fi

echo "== C#: build and tests"
dotnet build SidiBarrani.slnx --nologo -v q
dotnet test --solution SidiBarrani.slnx --no-build -- --coverage --coverage-output-format cobertura --coverage-output csharp.xml

echo "== C#: at least 90 % of the methods are tested, not counting what is generated or only trains"
awk '/<class / { counts = !/[\\\/]obj[\\\/]|SidiBarrani\.Training/ }
  /<method / && counts { all++; tested += !/line-rate="0"/ }
  END { print tested " of " all; exit !tested || tested < 0.9 * all }' TestResults/csharp.xml

echo "== The app's types fit the server"
(cd app && npm run --silent types && git diff --exit-code -- openapi.json src/app/api/schema.ts)

echo "== App: format, lint, tests, build"
(cd app && npm run --silent format:check && npm run --silent lint && npm run --silent test -- --watch=false && npm run --silent build)

if [ "${1:-}" = "--e2e" ]; then
  echo "== End to end, against the site as it runs in operation (deploy/)"
  # A project of its own, whatever a deploy/.env says.
  export COMPOSE_FILE=deploy/compose.yaml COMPOSE_PROJECT_NAME=sidibarrani-e2e COMPOSE_PROGRESS=quiet
  export SITE=localhost IMAGE=sidibarrani:local HTTP_PORT=8480 HTTPS_PORT=8481
  # Short pauses: the tests should not wait for an AI that only pretends to think.
  export Rooms__AiPause=00:00:00.100 Rooms__TrickPause=00:00:00.200 Rooms__SidiPause=00:00:01
  docker build --quiet -t "$IMAGE" .
  trap 'docker compose down --volumes' EXIT
  docker compose up --detach
  timeout 30 bash -c 'until curl --silent --insecure --fail "https://localhost:$HTTPS_PORT/health"; do sleep 0.2; done'
  # Docker goes on adding network interfaces for a moment, and Chromium breaks off whatever it is loading when one appears.
  sleep 5
  (cd app && E2E_BASE_URL="https://localhost:$HTTPS_PORT" npm run --silent e2e -- play)
fi

echo "all good"
