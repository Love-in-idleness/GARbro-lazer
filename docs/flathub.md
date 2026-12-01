# Flathub preparation / Flathub 发布准备

- **Application ID**: `io.github.love_in_idleness.GARbro-lazer`
- **Architectures**: `x86_64` and `aarch64`
- **Runtime**: `org.freedesktop.Platform//26.08` / `org.freedesktop.Sdk//26.08`
- **Self-contained .NET**: publishes with `.NET 11.0.0` (`SelfContained=true`, `RuntimeFrameworkVersion=11.0.0`) using a checksummed, build-only official `.NET SDK 11.0.100` archive inside the Freedesktop build sandbox (removed during cleanup; no separate `dotnet11` SDK extension is required). LGPL FFmpeg 8.0.3 helpers are built from pinned source inside the sandbox.

## Local build and validation

Run the **Flatpak** workflow (`.github/workflows/flatpak.yml`) on a reviewed commit, or run locally with `flatpak`, `org.flatpak.Builder` and `org.freedesktop.Sdk//26.08` installed:

```sh
python3 tools/prepare-flathub.py --in-sdk --revision FULL_REVIEWED_COMMIT
python3 tools/check-flatpak.py
appstreamcli validate --no-net packaging/flatpak/*.metainfo.xml
flatpak run --filesystem="$PWD" org.flatpak.Builder --user --install-deps-from=flathub \
  --compose-url-policy=full --mirror-screenshots-url=https://dl.flathub.org/media/ \
  --repo=artifacts/flatpak-repo build-flatpak artifacts/flathub/io.github.love_in_idleness.GARbro-lazer.json
```

`tools/prepare-flathub.py` resolves offline NuGet dependencies with SHA-512 hashes and architecture constraints inside the SDK, pins the exact Git commit, and runs the build with no network access.

## Sandbox permissions and behavior

- **Granted**: Wayland, fallback X11, GPU acceleration (`dri`), PulseAudio, and network access for explicit user-triggered update/scheme checks.
- **Not granted**: host home/filesystem access or broad D-Bus access. Authorize files and folders through the system file portal; select the containing folder when a format needs sibling index or key files.
- **Trash disabled**: host recycle-bin commands are disabled inside the Flatpak sandbox.
- **SDL2 & fonts**: uses the Freedesktop runtime's SDL2 (NuGet SDL binaries are stripped). Local fontconfig filters WOFF/WOFF2 web fonts from enumeration to avoid Skia startup hangs on malformed host cache entries; desktop TTF/OTF fonts work normally and host configuration is untouched.

## Submitting to Flathub

Each release produces `flathub-submission.zip` containing the pinned manifest (`io.github.love_in_idleness.GARbro-lazer.json`), offline `nuget-sources.json` (both architectures) and `flathub.json`.

1. Fork `https://github.com/flathub/flathub` including its `new-pr` branch.
2. Create a branch from `new-pr`, extract the three JSON files at the repository root (keep the pinned commit SHA — do not replace it with a moving branch), commit and push.
3. Open a PR targeting `flathub/flathub:new-pr` titled `Add io.github.love_in_idleness.GARbro-lazer`, noting the source build, LGPL FFmpeg helpers, build-only .NET 11 SDK and sandbox permissions above.
4. Before submission, verify both architectures, run the current Flathub linters, confirm publicly hosted screenshots, and manually test portal file/folder selection, drag-drop, extraction, SDL2 audio, Wayland IME, worker limits/cancellation and all four languages in light/dark themes without a host `.NET` installation.

CI prepares `flathub-submission.zip` and `.flatpak` bundles; it does not fork or submit PRs to Flathub automatically.

---

## 中文说明

- **应用 ID**：`io.github.love_in_idleness.GARbro-lazer`，支持 `x86_64` 与 `aarch64`。
- **运行时**：基于 `org.freedesktop.Platform//26.08`，沙箱内自带 `.NET 11.0.0` 运行时与 LGPL FFmpeg 8.0.3（构建阶段使用带校验的官方 `.NET SDK 11.0.100` 压缩包，清理阶段移除；构建时全程断网）。DEB 与 Windows 侧载包仍使用外部 `.NET 11` 运行时。
- **权限**：仅申请 Wayland、备用 X11、图形加速、PulseAudio 及用户主动检查更新所需的网络权限，不开放宿主主目录或完整 D-Bus。文件与输出目录通过系统文件门户授权；需要同目录索引或密钥时请选择整个文件夹。沙箱内禁用宿主回收站命令；SDL2 使用运行时自带库；字体配置过滤 WOFF/WOFF2 以避免 Skia 启动卡死（不影响桌面 TTF/OTF 字体）。
- **提交流程**：下载正式版附带的 `flathub-submission.zip`，将其中的 3 个 JSON 文件解压到基于 `flathub/flathub:new-pr` 的分支根目录并提交 PR。提交前需确认双架构构建、Flathub 检查器通过并完成无宿主 `.NET` 实机测试；CI 仅准备提交包，不自动向 Flathub 发 PR。
