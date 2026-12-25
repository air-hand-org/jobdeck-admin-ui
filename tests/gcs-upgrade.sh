#!/usr/bin/env bash
set -euo pipefail

# Use a separate bucket so an existing development object is never replaced.
export FLAGS_BUCKET="upgrade-$RANDOM-$RANDOM-$$"
api="${STORAGE_EMULATOR_HOST:?}/storage/v1/b"
object="$api/$FLAGS_BUCKET/o/flags.json"
curl -fsS -X POST "$api?project=jobdeck-local" -H 'Content-Type: application/json' \
    -d "{\"name\":\"$FLAGS_BUCKET\"}" >/dev/null
curl -fsS "$STORAGE_EMULATOR_HOST/upload/storage/v1/b/$FLAGS_BUCKET/o?uploadType=media&name=flags.json" \
    -H 'Content-Type: application/json' --data-binary @- >/dev/null <<'JSON'
{"metadata":{"owner":"local"},"flags":{"cloudsql-retry-suppression":{"state":"ENABLED","variants":{"off":false,"on":true},"defaultVariant":"on"},"local-only":{"state":"DISABLED"}}}
JSON

restart() {
    ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://127.0.0.1:5187 dotnet src/bin/Release/net11.0/Admin.dll &
    pid=$!
    trap 'kill "$pid" || true' EXIT
    curl -fsS --retry 5 --retry-connrefused --max-time 10 http://127.0.0.1:5187/flags >/dev/null
    kill "$pid"
    wait "$pid" || true
    trap - EXIT
}
restart
curl -fsS "$object?alt=media" | python3 -c '
import json, sys
data = json.load(sys.stdin)
assert data["metadata"]["owner"] == "local"
flags = data["flags"]
assert flags["local-only"]["state"] == "DISABLED"
assert flags["cloudsql-retry-suppression"]["defaultVariant"] == "on"
assert flags["demo-hello-enabled"]["defaultVariant"] == "off"'
generation() {
    curl -fsS "$object" | python3 -c 'import json,sys; print(json.load(sys.stdin)["generation"])'
}
before=$(generation)
restart
test "$before" = "$(generation)"
