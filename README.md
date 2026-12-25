# jobdeck-admin-ui
Local Blazor static SSR editor for flagd JSON. Use the .NET SDK specified in [global.json](global.json).

```sh
cp -n flags.example.json flags.json
ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://127.0.0.1:5187 FlagsPath="$PWD/flags.json" dotnet run --project src
```

Open http://127.0.0.1:5187/flags. Only enabled, untargeted flags with boolean `on` and `off` variants are editable. Changes replace the local file; use a single writer. Reload after a conflict.

For emulator-backed flags, start fake-gcs-server (tested with v1.56.1) before the app and set
`STORAGE_EMULATOR_HOST=http://host:port` to its client-reachable address and
`FLAGS_BUCKET=jobdeck-flags` (the default). No Google credentials are used.
At startup the app creates the bucket and seeds a missing `flags.json` from the
bundled example. On restart it adds only missing flag keys, preserving existing
definitions and local-only flags. If no keys are missing it skips the write.
Writes use the object generation to reject stale edits. Use persistent emulator storage if edits must
survive emulator restarts. Leave `STORAGE_EMULATOR_HOST` unset to use `FlagsPath`
instead; emulator errors do not fall back to the file.

Run `make test-gcs` with Docker to test initialization, concurrent edits, stored JSON and
app restart persistence against a disposable fake-gcs-server. CI runs this separately from `make test`.

Use `ASPNETCORE_HTTP_PORTS` for a port or `ASPNETCORE_URLS` for an explicit address. Keep the unauthenticated backend on a trusted development network behind a local proxy. Mount the parent directory of `FlagsPath` so atomic file replacement works. Run `make test` with the app stopped to test against a temporary copy.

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
tag. After both registries are updated, the workflow notifies `air-hand-org/jobdeck`
to propose an `admin-ui` version update in `environments/production.yaml`.
This does not deploy the application.
