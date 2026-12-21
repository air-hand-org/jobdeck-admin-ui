# jobdeck-admin-ui
Local Blazor static SSR editor for flagd JSON. Use the .NET SDK specified in [global.json](global.json).

```sh
cp -n flags.example.json flags.json
ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://127.0.0.1:5187 FlagsPath="$PWD/flags.json" dotnet run --project src
```

Open http://127.0.0.1:5187/flags. Only enabled, untargeted flags with boolean `on` and `off` variants are editable. Changes replace the local file; use a single writer. Reload after a conflict.

Use `ASPNETCORE_URLS` for an explicit address, `PORT` to listen on all IPv4 interfaces, or standard ASP.NET Core HTTP port settings. Keep the unauthenticated backend on a trusted development network behind a local proxy. Mount the parent directory of `FlagsPath` so atomic file replacement works. Run `bash smoke.sh` with the app stopped to test against a temporary copy.

Run `make licenses` to refresh the original NuGet license and notice documents
for `src/Admin.csproj` under [`third_party/licenses/nuget`](third_party/licenses/nuget).
Then run `make check-clean` to check that generation did not change the checkout.
This inventory excludes tests, tooling and the container base image.

`make image` builds `jobdeck-admin-ui:ci` in the local Docker daemon without
pushing it. The image includes the NuGet documents under
`/usr/share/licenses/jobdeck-admin-ui/third_party/nuget/`. CI checks startup
without network access. The application still rejects non-development startup.

Publishing a stable GitHub release (`vMAJOR.MINOR.PATCH`) publishes a
`linux/amd64` image to Artifact Registry and mirrors it to
`ghcr.io/air-hand-org/jobdeck-admin-ui:<tag>`. Retry the release workflow
to finish a missing mirror without replacing an existing Artifact Registry
tag. Image publication does not deploy the application.
