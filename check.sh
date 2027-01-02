#!/usr/bin/env bash
# All checks, the same here and on GitHub. Each part can be run by itself, and several together: ./check.sh app e2e
#
#   csharp   C#: build, tests, how much of it they reach, the description of the API
#   app      the app: types, format, lint, tests, build
#   e2e      whole games against the site as it runs in operation (deploy/), with both halves of the app; needs Docker
#   offline  builds the offline half into artifacts/offline, and plays it where there is no server; needs Docker
#   all      all four
#
# Without a name: csharp and app. One line for each step that is done; what it has written stands in artifacts/checks/.
set -uo pipefail
cd "$(dirname "$0")" || exit

LOGS=artifacts/checks
# What hangs ends by itself and says so: otherwise whoever waits for it waits for nothing.
LIMIT=20m
# Otherwise every build leaves one idle process for each processor behind, for a quarter of an hour.
export MSBUILDDISABLENODEREUSE=1

# At least 90 % of the methods are tested, not counting what is generated or only trains.
COVERAGE='/<class / { counts = !/[\\\/]obj[\\\/]|SidiBarrani\.Training/ }
  /<method / && counts { all++; tested += !/line-rate="0"/ }
  END { print tested " of " all " methods are tested"; exit !tested || tested < 0.9 * all }'

# One step of a part. If it fails, its last lines are shown at once, and the other steps are tried all the same.
step() {
  local name=$1 began=$SECONDS code=0 log="$LOGS/$part-${1// /-}.log"
  shift
  # Beside this script and waited for: otherwise Ctrl+C would only be noticed once the step is done.
  timeout --kill-after=30s "$LIMIT" "$@" > "$log" 2>&1 &
  wait $! || code=$?
  printf '%-7s %-7s %-14s %4d s\n' "$([ "$code" = 0 ] && echo ok || echo FAILED)" "$part" "$name" $((SECONDS - began))

  if [ "$code" != 0 ]; then
    [ "$code" != 124 ] && [ "$code" != 137 ] || echo "    Stopped after $LIMIT: something hangs."
    tail -n 60 "$log" | sed 's/^/    /'
    echo "    All of it: $log"
    failed=1
  fi

  # A package with a known hole stops nothing as long as it does not ship, but one has to see it.
  grep -ohE "warning NU190[0-4]: [^[]*[^[ ]" "$log" | sort -u | sed 's/^/    /'

  return "$code"
}

csharp() {
  step build dotnet build SidiBarrani.slnx --nologo -v q || return
  step tests dotnet test --solution SidiBarrani.slnx --no-build -- --coverage --coverage-output-format cobertura --coverage-output csharp.xml
  step coverage awk "$COVERAGE" TestResults/csharp.xml
  step "api is current" git diff --exit-code -- app/openapi.json
}

app() {
  # First, as long as the C# beside it still compiles: that writes the description anew.
  step types npm --prefix app run --silent types
  # Also a file that git does not know yet: every type has one of its own.
  step "types current" bash -c 'git diff --exit-code -- "$0" && ! git ls-files --others --exclude-standard -- "$0" | grep .' app/src/app/api/types
  step format npm --prefix app run --silent format:check
  step lint npm --prefix app run --silent lint
  step tests npm --prefix app run --silent test -- --watch=false
  step build npm --prefix app run --silent build
}

e2e() {
  # A name for each checkout and ports that are free: so several can play at the same time, whatever a deploy/.env says.
  local name
  name="sidibarrani-e2e-$(basename "$PWD" | tr '[:upper:]' '[:lower:]' | tr -c 'a-z0-9\n' '-')"
  export COMPOSE_FILE=deploy/compose.yaml COMPOSE_PROJECT_NAME="$name" IMAGE="$name" SITE=localhost HTTP_PORT=0 HTTPS_PORT=0
  export ASPNETCORE_ENVIRONMENT=EndToEnd E2E_BASE_URL
  step image docker build --progress=plain --tag "$IMAGE" . || return
  trap 'docker compose down --volumes > /dev/null 2>&1; docker image rm "$IMAGE" > /dev/null 2>&1' EXIT
  step site docker compose up --detach --wait || { docker compose logs --tail=40; return; }
  # Docker goes on adding network interfaces for a moment, and Chromium breaks off whatever it is loading when one appears.
  sleep 5
  E2E_BASE_URL="https://localhost:$(docker compose port web 443 | sed 's/.*://')"
  step games npm --prefix app run --silent e2e
}

offline() {
  # Whoever still has the version that was published first has to get this one. Its files stand on the branch gh-pages.
  step "first version" bash -c 'git fetch --quiet origin gh-pages && mkdir -p artifacts/first-version &&
    git archive FETCH_HEAD:app | tar x -C artifacts/first-version'
  rm -rf artifacts/offline
  step files docker build --progress=plain --target offline --output artifacts/offline . || return
  step games npm --prefix app run --silent e2e -- --project "*-offline"
}

# In braces, so that it is read as a whole: somebody may change this file while it runs.
{
parts=" ${*:-csharp app} "
parts=${parts/ all / csharp app e2e offline }

for part in $parts; do
  [[ " csharp app e2e offline " == *" $part "* ]] || { echo "There is no part \"$part\": csharp, app, e2e, offline or all." >&2; exit 2; }
done

# Each part is a process of its own, and ends with whether all of its steps went well.
run() {
  part=$1 failed=0
  trap 'kill $(jobs -p) 2> /dev/null; exit 130' INT TERM
  "$1"
  exit "$failed"
}

mkdir -p "$LOGS"
failed=0
running=()
trap 'kill $(jobs -p) 2> /dev/null; exit 130' INT TERM

# Side by side. If the description of the API has changed, the C# says so, and the next run checks the app against the new one.
for part in csharp app; do
  [[ "$parts" != *" $part "* ]] || { run "$part" & running+=($!); }
done

for each in "${running[@]}"; do
  wait "$each" || failed=1
done

# One after the other, and only on something that works: they take the longest.
for part in e2e offline; do
  [[ "$parts" == *" $part "* ]] || continue
  [ "$failed" = 0 ] || { echo "skipped $part: first what has failed"; continue; }
  (run "$part") || failed=1
done

[ "$failed" = 0 ] && echo "all good, $SECONDS s" || echo "FAILED, $SECONDS s"
exit "$failed"
}
