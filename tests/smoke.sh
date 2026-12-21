#!/usr/bin/env bash
set -eu
dotnet build src -c Release
work=$(mktemp -d)
if [[ -z ${STORAGE_EMULATOR_HOST:-} ]]; then
    cp flags.example.json "$work/flags.json"
fi
url=http://127.0.0.1:5187
start() {
    ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS="$url" FlagsPath="$work/flags.json" dotnet src/bin/Release/net11.0/Admin.dll &
    pid=$!
}
start
cleanup() {
    kill "$pid" || true
    wait "$pid" || true
    rm -rf "$work"
}
trap cleanup EXIT
curl -fsS --max-time 10 --retry 5 --retry-connrefused -c "$work/cookies" "$url/flags" -o "$work/page"
grep -q cloudsql-retry-suppression "$work/page"
grep -q 'name="key" value="demo-hello-enabled"' "$work/page"
grep -q 'Turn on' "$work/page"
post() {
    curl -sS --max-time 10 -b "$work/cookies" -o /dev/null -w '%{http_code}' -d key=demo-hello-enabled "$@" "$url/flags/change"
}
test "$(post)" = 400
field() {
    grep -o "name=\"$1\" value=\"[^\"]*" "$work/page" | cut -d '"' -f4 | sed -n '1p'
}
token=$(field __RequestVerificationToken)
revision=$(field revision)
test -n "$token" && test -n "$revision"
change() {
    post -d "__RequestVerificationToken=$token" -d "revision=$revision"
}
if [[ -z ${STORAGE_EMULATOR_HOST:-} ]]; then
    test "$(change)" = 302
    grep -Eq '"defaultVariant": *"on"' "$work/flags.json"
else
    change > "$work/status-a" &
    first=$!
    change > "$work/status-b"
    wait "$first"
    test "$(< "$work/status-a")$(< "$work/status-b")" = 302409 ||
        test "$(< "$work/status-a")$(< "$work/status-b")" = 409302
fi
test "$(change)" = 409
if [[ -n ${STORAGE_EMULATOR_HOST:-} ]]; then
    test ! -e "$work/flags.json"
    curl -fsS "$STORAGE_EMULATOR_HOST/storage/v1/b/${FLAGS_BUCKET:-jobdeck-flags}/o/flags.json?alt=media" -o "$work/stored.json"
    grep -Eq '"defaultVariant": *"on"' "$work/stored.json"
    kill "$pid"
    wait "$pid" || true
    start
    curl -fsS --max-time 10 --retry 5 --retry-connrefused "$url/flags" -o "$work/page"
    grep -q 'Turn off' "$work/page"
fi
