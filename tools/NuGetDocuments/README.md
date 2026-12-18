# NuGet original-document collector

The collector source is from `air-hand-org/jobdeck-ui` v1.9.1
(`c216643e314dfa49f7addc2c530ede0a628b6aeb`), with its upstream [license](LICENSE).
It builds with the SDK and target framework configured by this repository and
is intentionally outside the application solution.

`make licenses` restores and inventories only `src/Admin.csproj`, including
transitive packages, then runs the collector. It preserves original documents
from the restored archives. If a package has no bundled license, it checks
standard repository-root filenames at the nuspec commit, falling back only to
an unambiguous exact version tag. It records provenance and document hashes in
`manifest.json` and fails when original license collection is unresolved.

Public GitHub source requests work without credentials. To increase API quota,
optionally set `GITHUB_TOKEN`; it is never sent to the raw document host.
