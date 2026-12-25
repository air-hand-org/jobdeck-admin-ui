#!/usr/bin/env bash
set -euo pipefail

container=$(docker run -d --rm -p 127.0.0.1::4443 fsouza/fake-gcs-server:1.56.1 -scheme http -backend memory)
trap 'docker rm -f "$container" >/dev/null' EXIT
address=$(docker port "$container" 4443/tcp)
export STORAGE_EMULATOR_HOST="http://$address"
export FLAGS_BUCKET=jobdeck-test
curl -fsS --retry 5 --retry-connrefused --max-time 5 "$STORAGE_EMULATOR_HOST/storage/v1/b" >/dev/null
bash tests/smoke.sh
bash tests/gcs-upgrade.sh