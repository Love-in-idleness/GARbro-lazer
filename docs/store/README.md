# Microsoft Store submission

- **Product ID**: `9NP39X1TRVNM`
- **Identity & Publisher**: [tools/installers/store-identity.json](../../tools/installers/store-identity.json)
- **App version / Store package version**: [release/version.txt](../../release/version.txt) (`v1.1.4`) / [release/store-version.txt](../../release/store-version.txt) (`1.1.4.0`, fourth component always `0`)

## Submission checklist

1. Open the existing **GARbro** product (`9NP39X1TRVNM`) in Partner Center and create a new submission.
2. Upload **`garbro-<version>-store.msixupload`** (e.g. `garbro-1.1.4-store.msixupload`). It contains self-contained `.NET 11.0.0` `x64` and `arm64` packages; Microsoft applies the Store signature.
   - **Do not** upload `win-x64.msix` or `win-arm64.msix` (those are side-loaded preview packages with a different identity and test certificate).
3. Use the localized listings in this directory (`listing.en-US.json`, `listing.zh-CN.json`, `listing.ru-RU.json`, `listing.ja-JP.json`), the 1440×810 screenshots, [privacy.md](../privacy.md), support URL and MIT license.
4. Provide the `runFullTrust` capability justification when prompted:
   > "GARbro is a desktop resource browser. Full trust is used to read user-selected local game resources, extract and convert files, and run local decoder and FFmpeg helper processes. The app runs as the signed-in user and does not install services or drivers or request administrator elevation."
5. Complete Partner Center pricing, availability, age-rating and certification declarations (these cannot be automated by CI).
6. **Certification notes**: open any local folder or archive; select media and click Play. No login, account or payment is required. Synthetic sample fixtures live in `tests/fixtures/generated` in the source repository; some game formats require user-supplied keys that are not bundled. Verify both `x64` and `arm64`.

---

## 中文说明

- 只上传 **`garbro-<版本号>-store.msixupload`**（例如 `garbro-1.1.4-store.msixupload`，单文件包含自包含 `.NET 11.0.0` 的 `x64` 与 `arm64`）。切勿上传侧载用的 `win-x64.msix` / `win-arm64.msix`。
- 商店包版本以 [release/store-version.txt](../../release/store-version.txt) 为准（当前 `1.1.4.0`），每次提交须递增且第四段为 `0`。
- 按本目录四语言 `listing.*.json`、截图与 [隐私说明](../privacy.md) 填写商店信息；若后台要求说明 `runFullTrust` 权限，可填写：
  > “GARbro 是桌面游戏资源浏览器，需要读取用户选择的本地资源、提取和转换文件，并启动本地解码器和 FFmpeg 辅助进程。程序以当前用户身份运行，不安装服务或驱动，不请求管理员提权。”
