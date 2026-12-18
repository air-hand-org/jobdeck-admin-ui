# jobdeck-admin-ui
Local Blazor static SSR editor for flagd JSON. Use the .NET SDK specified in [global.json](global.json).

```sh
cp -n flags.example.json flags.json
ASPNETCORE_ENVIRONMENT=Development FlagsPath="$PWD/flags.json" dotnet run --project src
```

Open http://127.0.0.1:5187/flags. Only enabled, untargeted flags with boolean `on` and `off` variants are editable. Changes replace the local file; use a single writer. Reload after a conflict.

No authentication: use only on a trusted development machine. Do not proxy this port publicly. Run `bash smoke.sh` with the app stopped to test against a temporary copy.
