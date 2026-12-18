.DEFAULT_GOAL := build
include ./mkfiles/cs.mk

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
