# Microsoft Store delivery / 微软商店打包与提交

The registered Store identity lives in [tools/installers/store-identity.json](../tools/installers/store-identity.json); packaging verifies the Publisher hash against the PFN before creating packages:

- **Name**: `Love-in-idleness.GARbro`
- **Publisher**: `CN=B903DD43-CDD5-4EFE-9B2A-1AF2F3C210A8`
- **Publisher display name**: `Love-in-idleness`
- **PFN**: `Love-in-idleness.GARbro_j546ht2g1e7f4`
- **Store ID**: `9NP39X1TRVNM`

## Building Store packages

Run on Windows with **.NET 11 SDK**, **Python 3**, **Windows SDK** (`MakeAppx`) and MSYS2 tools installed:

```powershell
python tools/package-store.py --version 1.2.0
```

- Publishes `GARbro.Desktop`, `GARbro.Worker` and `GARbro.Cli` into one shared `app/` directory with a single self-contained **`.NET 11.0.0`** runtime (`x64` and `arm64`), bundled SDL2, LGPL FFmpeg 8.0.3 (with XZ-compressed corresponding source) and scheme database.
- Runs the build-only F# `tools/RuntimeCompactor` (`net11.0` + pinned ILLink) to strip regenerable ReadyToRun native code from selected framework assemblies while keeping all IL members, resources, reflection/COM/serialization capabilities and hot-path startup libraries intact. Every assembly's identity, members and embedded resources are verified before replacement; compaction reports (`store-size-win-*.json`) accompany the upload artifacts.
- Produces an unsigned `garbro-<version>-store.msixupload` (containing both `x64` and `arm64` in one bundle) for Partner Center signing.

## Versioning and identity rules

- Store package version is controlled by [release/store-version.txt](../release/store-version.txt) (currently `1.2.0.0`, fourth component always `0`). Increment it for **every** new Store submission — never reuse a previously submitted version.
- Never upload the side-loaded `win-x64.msix` / `win-arm64.msix` preview packages to Partner Center. Side-loaded MSIX keeps its separate preview identity and can coexist alongside the Store app.
- The **Microsoft Store packages** workflow (`.github/workflows/store.yml`) runs from `Release` or manual `workflow_dispatch` and smoke-tests the self-contained x64 CLI with `DOTNET_ROOT` disabled. Actual Partner Center upload and certification answers remain manual maintainer steps (see [docs/store/README.md](store/README.md)).

Historical package-size records: [1.0.5 baseline](package-size-1.0.5.md), [1.0.6 runtime compaction](package-size-1.0.6.md).

---

## 中文说明

- 商店包身份集中保存在 [tools/installers/store-identity.json](../tools/installers/store-identity.json)，打包前自动校验 Publisher 哈希与 PFN。
- 商店包将 GUI、Worker 和 CLI 放入同一个 `app/` 目录，共用一份自包含 **`.NET 11.0.0`** 运行时、格式数据库和媒体工具；用户无需另装运行时，安装后可直接运行 `garbro` 命令。
- `tools/RuntimeCompactor` 仅剔除部分框架库中可由 JIT 重新生成的 ReadyToRun 机器码，保留全部 IL 成员、资源、反射/序列化能力及常用启动库，并在替换前校验元数据一致性。
- 商店版本号由 [release/store-version.txt](../release/store-version.txt) 独立管理（第四段恒为 `0`），每次新提交都必须递增。侧载预览包与商店包使用不同身份，可共存且不可混用上传。提交步骤见 [docs/store/README.md](store/README.md)。
