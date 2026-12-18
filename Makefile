.PHONY: build lint test check-clean

build:
	dotnet build src -c Release

lint:
	dotnet format src/Admin.csproj --verify-no-changes
	@if [ -f smoke.sh ]; then shellcheck smoke.sh; fi

test:
	@if [ -f smoke.sh ]; then bash smoke.sh; else echo 'No smoke test yet.'; fi

check-clean:
	@git status --short
	@test -z "$$(git status --porcelain)"
