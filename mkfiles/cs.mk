CS_SLN := Jobdeck.slnx

.PHONY: cs-test
cs-test:
	dotnet test --solution $(CS_SLN) -c Release

.PHONY: cs-restore cs-build cs-lint cs-fmt

cs-restore:
	dotnet restore $(CS_SLN)

cs-build: cs-restore
	dotnet build $(CS_SLN) -c Release --no-restore --warnaserror

cs-lint:
	dotnet format $(CS_SLN) --verify-no-changes

cs-fmt:
	dotnet format $(CS_SLN)
