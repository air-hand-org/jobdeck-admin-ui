.PHONY: licenses
licenses:
	dotnet restore src/Admin.csproj
	@set -eu; inventory=$$(mktemp); trap 'rm -f "$$inventory"' EXIT; \
	    dotnet list src/Admin.csproj package --include-transitive --format json --no-restore > "$$inventory"; \
	    dotnet run --project tools/NuGetDocuments -- "$$inventory" \
	    "$${NUGET_PACKAGES:-$$HOME/.nuget/packages}" third_party/licenses/nuget
