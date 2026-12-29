# nina-prometheus-exporter

NINA 3.x plugin exposing a Prometheus scrape endpoint. C# / .NET 8 / WPF.

## Documentation

- [README](README.md) — install, configure, security
- [CHANGELOG](CHANGELOG.md) — release history
- [Design spec (this implementation)](docs/background/specs/2026-05-15-nina-prometheus-plugin-design.md) — how the plugin is built (companion to the original problem-statement spec)
- [Implementation plan](docs/background/plans/2026-05-15-nina-prometheus-plugin.md) — task-by-task plan that produced the v0.1 implementation
- [Versioning + release flow](docs/background/specs/2026-05-18-versioning.md) — deviation from semver standard (4-segment), tag-triggered release, NINA plugin-manifest submission

## Build / test / install

```
make help                    # list targets
make check                   # default: test-env + build-release + test-unit + test-format + test-reachability + version-check
make install                 # build Release, copy DLLs to %LOCALAPPDATA%\NINA\Plugins\3.0.0\Prometheus Exporter\
make install-dev-nina        # kill NINA, install, relaunch (dev loop)
make build-package           # zip the ship-list DLLs for GitHub release
make version-check           # validate AssemblyInfo version format + sources match (+ bump vs $BASE_REF in CI)
make build-manifest          # emit manifest.json for NINA plugin-manifests submission
make test-manifest           # validate manifest.json against the vendored NINA schema (scripts/manifest.schema.json, npx ajv)
make publish-manifest        # push the release manifest to your fork, print the PR title, description and compare link
```

Build output lives at `bin\x64\Release\` (sln `Release|x64`). Scripts that read build output default there.

## Release

Auto-triggered. A bump is required only when a PR changes files the released plugin is built from (`make version-check` lists them); CI, tests and docs need none. Bump `AssemblyVersion` + `AssemblyFileVersion` in `Properties/AssemblyInfo.cs` (must match, format `X.Y.Z.0`). On push to `main`, `ci.yml`'s `release` job creates and pushes tag `X.Y.Z.0`, builds the package, generates `manifest.json`, and attaches both to a GitHub release. Skips silently if the tag already exists. See [versioning spec](docs/background/specs/2026-05-18-versioning.md).

Branch protection: require the `quality` job as a status check. `release` doesn't run on PRs, and `ci` is the workflow name (not a check).

Manifest submission to NINA's in-app plugin manager is driven from your workstation with `make publish-manifest` after the release lands. The target downloads the release's `manifest.json`, validates it against the vendored schema, drops it at `manifests/p/Prometheus Exporter/manifest.<X.Y.Z.0>.json` in your local clone of `<owner>/nina.plugin.manifests`, force-pushes the branch to your fork, then prints the compare link (`https://github.com/isbeorn/nina.plugin.manifests/compare/main...<fork-owner>:nina.plugin.manifests:<branch>?expand=1`), the PR title and the PR description. The PR is opened by hand: `gh pr create` from a fork failed on a real run. Every git, gh and make call runs under a timeout with a kill guard. Uses your existing `gh` CLI auth -- no broad-scope token in CI.

Prereqs: clone the manifests repo to `~/source/nina.plugin.manifests` (or pass `MANIFESTS_REPO_DIR=<path>`) with two remotes — one pointing at `isbeorn/nina.plugin.manifests` (upstream) and one pointing at `<your-user>/nina.plugin.manifests` (your fork). Remote names don't matter; the script discovers each by URL.

## Layout

- `Properties/AssemblyInfo.cs` — plugin manifest metadata read by NINA's PluginLoader
- `PrometheusExporterPlugin.cs` — MEF entry point, lifecycle, wiring
- `PrometheusExporterOptions.cs` — `IPluginOptionsAccessor`-backed view-model + Apply command
- `PrometheusServer.cs` — EmbedIO `HttpListenerMode.EmbedIO` HTTP transport
- `MetricFactory.cs` — default-label helper (profile_name, host_name)
- `Constants.cs` — option defaults, label keys, equipment-type values
- `Options.xaml(.cs)` — Options panel `DataTemplate`
- `Stream/*.cs` — one collector per metric family (camera, mount, focuser, ..., autofocus state machine, JSON parser)
- `tests/` — xUnit + Moq
- `scripts/` — PowerShell helpers (install, uninstall, run-nina, kill-nina, build-package, build-manifest, publish-manifest, ship-list, select-ship-dlls, test-env, version-check), `reachability.py`, vendored `manifest.schema.json` (copied unchanged from `isbeorn/nina.plugin.manifests` at commit `2ed38c8ea673719101d2213da8ab4f4ff8d9511f`)
- `assets/` — plugin icon: [icon.svg](assets/icon.svg) (source), [icon.png](assets/icon.png) (512x512, transparent; manifest `FeaturedImageURL`)
- `Makefile` — verb-[qualifier-]noun grammar; entry point for local + CI

## Conventions

- Personal coding standards live at `~/source/standards/`. Audit with `/jewzaam-reviews:standards`. Apply with `/jewzaam-reviews:apply-review`.
- Commits use Conventional Commits + an `Assisted-by: Claude Code (<model>)` footer.
- Single ship list in `scripts/ship-list.ps1`; both install and build-package read it. NINA framework DLLs are kept out of `bin/Release` via `PrivateAssets=all` on the `NINA.Plugin` reference.
