.DEFAULT_GOAL := build
include ./mkfiles/cs.mk

.PHONY: build fmt lint test check-clean

build: cs-build

fmt: cs-fmt

lint: cs-lint
	@if [ -f smoke.sh ]; then shellcheck smoke.sh; fi

test:
	@if [ -f smoke.sh ]; then bash smoke.sh; else echo 'No smoke test yet.'; fi

check-clean:
	@git status --short
	@test -z "$$(git status --porcelain)"
