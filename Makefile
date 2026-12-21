.DEFAULT_GOAL := build
include ./mkfiles/cs.mk
include ./mkfiles/licenses.mk

.PHONY: setup
setup:
	@aqua i && mise i

.PHONY: image
image:
	docker build --load --tag jobdeck-admin-ui:ci .

.PHONY: build fmt lint test check-clean

build: cs-build

fmt: cs-fmt

lint: cs-lint
	shellcheck tests/*.sh

test: cs-test
	STORAGE_EMULATOR_HOST= bash tests/smoke.sh

.PHONY: test-gcs
test-gcs:
	bash tests/gcs.sh

check-clean:
	@git status --short
	@test -z "$$(git status --porcelain)"
