.DEFAULT_GOAL := build
include ./mkfiles/cs.mk
include ./mkfiles/licenses.mk

.PHONY: image
image:
	docker build --load --tag jobdeck-admin-ui:ci .

.PHONY: build fmt lint test check-clean

build: cs-build

fmt: cs-fmt

lint: cs-lint
	@if [ -f smoke.sh ]; then shellcheck smoke.sh; fi

test: cs-test
	bash smoke.sh

check-clean:
	@git status --short
	@test -z "$$(git status --porcelain)"
