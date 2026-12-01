# Publishing a release

Releases are built and published from the `modern` branch via [.github/workflows/release.yml](../.github/workflows/release.yml) on `.NET 11`.

## Version files and release notes

1. Write release notes in `docs/releases/vX.Y.Z.md` covering verified changes, runtime requirements, installation steps and known platform limits.
2. Update `release/version.txt` to `vX.Y.Z` (matching `<Version>` in [Directory.Build.props](../Directory.Build.props)).
3. Update `release/store-version.txt` (`X.Y.Z.0`, fourth component always `0`) whenever shipping a new Microsoft Store upload — never reuse a previously submitted Store version.
4. Keep user-facing version references in [docs/install.md](install.md) and [docs/store/README.md](store/README.md) consistent when needed.

## Triggering the Release workflow

- **Automatic trigger**: pushing changes to `release/version.txt` or `release/rebuild.txt` runs `Release`.
- **Manual dispatch**: run **Release** via `workflow_dispatch` with `tag` (e.g. `v1.1.4` or `v1.2.0-rc.1`; tags containing a prerelease suffix create a GitHub prerelease).
- A newer run on the same branch cancels an earlier in-progress release run. Assets upload to a draft release first and are published only after all uploads finish; existing releases are never overwritten.

## What the Release workflow builds

`release.yml` calls four reusable workflows in parallel after `plan` (`tools/release.py`):

| Workflow | Artifacts produced | Notes |
| --- | --- | --- |
| `portable.yml` | Windows `x64`/`arm64` (`.zip`, side-loaded `.msix` + `.cer`), Linux `x64`/`arm64` (`.tar.gz`, `.deb`), macOS `x64`/`arm64` (`.dmg`, `.tar.gz`) | External `.NET 11` runtime required; macOS builds packages only (no macOS tests); ad-hoc macOS signature |
| `flatpak.yml` | `linux-x64` / `linux-arm64` `.flatpak` bundles + `flathub-submission.zip` | Self-contained `.NET 11.0.0` + LGPL FFmpeg on Freedesktop `26.08` |
| `store.yml` | `garbro-<version>-store.msixupload` + listing/compaction reports | Self-contained `.NET 11.0.0` (`x64`+`arm64`) using `tools/installers/store-identity.json` for Partner Center upload |
| `android.yml` | `android-arm64-preview.apk`, `android-x64-preview.apk` (`smoke: false` during release) | Development preview APKs signed with temporary keys unless release signing secrets are provided |

The final `publish` job bundles `compatibility.json`, source/asset manifests and `SHA256SUMS` alongside the packages.

## Lean validation policy

Run focused regressions once for changed behavior before cutting a release; during packaging, run only short package checks rather than repeating full test suites across every architecture. macOS builds packages only. Post-release manual review and Partner Center / Flathub submission remain maintainer actions.
