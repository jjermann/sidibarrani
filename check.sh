#!/usr/bin/env bash
# Everything CI checks: ./check.sh, and with --e2e also the end-to-end tests against the container.
set -euo pipefail
cd "$(dirname "$0")"

echo "== C#: build and tests"
dotnet build SidiBarrani.slnx --nologo -v q
dotnet test --solution SidiBarrani.slnx --no-build

echo "== The app's types fit the server"
(cd app && npm run --silent types && git diff --exit-code -- openapi.json src/app/api/schema.ts)

echo "== App: format, lint, tests, build"
(cd app && npm run --silent format:check && npm run --silent lint && npm run --silent test -- --watch=false && npm run --silent build)

if [ "${1:-}" = "--e2e" ]; then
  echo "== End to end, against the container"
  docker build --quiet -t sidibarrani:local .
  docker rm --force sidibarrani-e2e > /dev/null 2>&1 || true
  # Short pauses: the tests should not wait for an AI that only pretends to think.
  docker run --detach --name sidibarrani-e2e -p 8090:8080 \
    -e Rooms__AiPause=00:00:00.100 -e Rooms__TrickPause=00:00:00.200 -e Rooms__SidiPause=00:00:01 sidibarrani:local > /dev/null
  trap 'docker rm --force sidibarrani-e2e > /dev/null' EXIT
  timeout 30 bash -c 'until curl --silent --fail http://localhost:8090/health; do sleep 0.2; done'
  (cd app && E2E_BASE_URL=http://localhost:8090 npm run --silent e2e)
fi

echo "all good"
