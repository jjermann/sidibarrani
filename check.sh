#!/usr/bin/env bash
# Everything CI checks: ./check.sh, and with --e2e also the end-to-end tests against the site as it runs in operation.
# These play the version for the phone too, if it is there: docker build -f Dockerfile.offline --output artifacts/phone .
set -euo pipefail
cd "$(dirname "$0")"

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
  (cd app && E2E_BASE_URL="https://localhost:$HTTPS_PORT" npm run --silent e2e)
fi

echo "all good"
