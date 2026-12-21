#!/usr/bin/env bash
set -eu
dotnet build src -c Release
work=$(mktemp -d)
cp flags.example.json "$work/flags.json"
url=http://127.0.0.1:5187
ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS="$url" FlagsPath="$work/flags.json" dotnet src/bin/Release/net11.0/Admin.dll &
pid=$!
trap 'kill "$pid" || true' EXIT
curl -fsS --retry 5 --retry-connrefused -c "$work/cookies" "$url/flags" -o "$work/page"
grep -q cloudsql-retry-suppression "$work/page"
post() {
    curl -sS -b "$work/cookies" -o /dev/null -w '%{http_code}' -d key=cloudsql-retry-suppression "$@" "$url/flags/change"
}
test "$(post)" = 400
field() {
    grep -o "name=\"$1\" value=\"[^\"]*" "$work/page" | cut -d '"' -f4
}
token=$(field __RequestVerificationToken)
revision=$(field revision)
test -n "$token" && test -n "$revision"
change() {
    post -d "__RequestVerificationToken=$token" -d "revision=$revision"
}
test "$(change)" = 302
grep -Eq '"defaultVariant": *"on"' "$work/flags.json"
test "$(change)" = 409
