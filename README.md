# GARbro-lazer

**简体中文** · [English](README.en.md) · [Русский](README.ru.md) · [日本語](README.ja.md)

跨平台游戏资源浏览器与提取工具：打开游戏归档、预览图像/文本/十六进制/音视频与脚本、提取或转换所需文件，支持图形界面与命令行（中、英、俄、日四语言）。

![GARbro 当前桌面界面：中文、深色主题](docs/screenshots/desktop-zh-dark.png)

## 下载与启动

前往 [正式版下载页](https://github.com/Love-in-idleness/GARbro-lazer/releases/latest) 选择对应系统与架构的安装包：常规 Intel / AMD 电脑选 **x64**；Windows on ARM、ARM Linux 与 Apple 芯片选 **arm64**。GUI 与 CLI 共用同一个 `app` 目录，无需分开下载。

| 平台 | 下载包 | 启动方式 |
| --- | --- | --- |
| Windows（商店版） | [Microsoft Store](https://apps.microsoft.com/detail/9NP39X1TRVNM) | 自带运行时，安装后可直接使用界面和 `garbro` 命令 |
| Windows（便携版） | `win-x64.zip` / `win-arm64.zip` | 解压后运行 `app/GARbro.Desktop.exe` |
| Windows（侧载安装） | 对应架构的 `.msix` 和 `.cer` | 按 [安装说明](docs/install.md) 信任同版本测试证书后安装 |
| Debian 13 / Ubuntu 24.04 | 对应架构的 `.deb` | 安装后从应用菜单或 `garbro-desktop` 启动 |
| 其他 Linux | `linux-x64.tar.gz` / `linux-arm64.tar.gz` | 解压后运行 `app/GARbro.Desktop` |
| Flatpak | 对应架构的 `.flatpak` | 自带运行时与视频工具；软件中心打开或 `flatpak install --user 文件名.flatpak` |
| macOS 14+ | Apple 芯片选 `osx-arm64.dmg`，Intel 选 `osx-x64.dmg` | 打开映像，将整个 `GARbro` 文件夹复制到本机再启动 `GARbro.app` |
| Android 12+（开发预览） | 手机/平板选 `android-arm64-preview.apk`，x86 模拟器选 `android-x64-preview.apk` | 用系统安装器安装并通过系统文件选择器授权；功能限制见 [使用说明](docs/manual.zh-CN.md) |

除自带运行时的 **Microsoft Store** 与 **Flatpak** 外，桌面包需要先安装对应架构的 [.NET 11 Runtime](https://dotnet.microsoft.com/download/dotnet/11.0)。依赖库、证书和 Gatekeeper 提示见 [安装说明](docs/install.md)。`store.msixupload` 仅供商店后台提交，普通用户无需下载；Flathub 上架准备仍在进行中。

## 图形界面

所有资源在同一个主窗口中分标签页打开，重复启动或通过文件管理器“打开方式”启动也会转到已有窗口。

1. **打开资源**：将文件或目录拖入窗口，或从右上角“文件”菜单选择“打开文件”“打开目录”或“以指定格式打开…”。右键列表项或按鼠标中键可在新标签页中打开。
2. **浏览归档**：双击目录或归档即可进入，支持嵌套归档与目录树，使用后退、前进、上一级自由切换；加载过程中可随时取消、切换标签或打开其他资源。
3. **预览与查看**：支持图像（自适应 / 原尺寸）、预览模式切换（自动识别 / 文本 / 反编译文本 / 64 KiB 分页 **HEX** 与偏移跳转）、以及手动点击播放的音视频（不自动出声）。
4. **提取、封包与转换**：支持按所选或全部提取、递归展开子目录和子归档（可选清理成功输出中的子归档或原始媒体副本，绝不修改源文件）、22 种可写归档封包，以及图像（含无损 WebP 与画布偏移）、音频、视频和内置脚本导出/回编。

文件名或文本乱码时，可从右上角 **高级选项** 直接切换 GBK、Shift-JIS 等编码，同时管理游戏方案与 JSON 格式参数；语言、主题、默认输出目录、资源上限、格式专属参数与自定义快捷键均在设置中管理。

| 默认快捷键 | 操作 |
| --- | --- |
| `Ctrl+O` / `Ctrl+P` | 打开文件 / 设置 |
| `Ctrl+T` / `Ctrl+W` / `Ctrl+Tab` | 新建标签 / 关闭标签 / 切换标签 |
| `Enter` / `Backspace` | 打开所选项目 / 上一级 |
| `Alt+←` / `Alt+→` | 后退 / 前进 |
| `Ctrl+A` / `Ctrl+C` | 全选 / 复制文件名 |
| `F3` / `F4` / `F6` | 封包所选 / 提取所选 / 媒体与脚本转换 |
| `F5` / `Esc` | 刷新 / 取消当前任务 |

macOS 上可使用 `Command` 代替 `Ctrl`；所有快捷键均可在 **设置 → 快捷键** 中搜索和自定义。安装 DEB、MSIX、Flatpak 或 macOS 应用后会注册到“打开方式”而不改变现有默认应用；便携版不注册关联。更多细节见 [使用说明](docs/manual.zh-CN.md)。

## 命令行

CLI 位于下载包的 `app` 目录中（Windows PowerShell 请将 `./garbro` 改为 `.\garbro.exe`）：

```sh
# 查看中文帮助
./garbro --language zh-CN help

# 列出与提取未加密 XP3
./garbro list "data.xp3" --scheme none
./garbro extract "data.xp3" --scheme none -o "output"

# 递归处理整个目录并展开子归档（支持批量容错）
./garbro extract "game-data" --recursive --nested --scheme none -o "output"

# 媒体与脚本转换
./garbro convert "image.tlg" -o "image.png"
./garbro convert "image.png" -o "image.webp"
./garbro convert "voice.ogg" -o "voice.flac"
./garbro convert "movie.mpg" -o "movie.mp4"
./garbro convert "scene.gsc" -o "scene.tsc" --encoding shift_jis

# 创建归档与管理方案库
./garbro create "assets" -o "data.xfl"
./garbro schemes "Formats.json.gz"
```

常用参数：`--scheme none`（禁用加密方案）、`--options`（传入 JSON 参数）、`--format`（强制输入/输出格式）、`--encoding gbk|shift_jis`、`--overwrite fail|skip|replace`、`--json`（结构化输出）。运行 `./garbro <命令> --help` 查看完整参数。

## 反馈与文档

遇到问题请先查看软件内置的 **帮助 → 使用说明 / 故障排查**。提交 [Issue](https://github.com/Love-in-idleness/GARbro-lazer/issues/new/choose) 时请注明游戏名、文件格式、系统版本和复现步骤，并可通过 **帮助 → 日志导出** 附上脱敏诊断日志；切勿上传密码、密钥或无权分享的游戏文件。

- 用户文档：[使用说明](docs/manual.zh-CN.md) · [故障排查](docs/troubleshoot.zh-CN.md) · [安装说明](docs/install.md) · [隐私说明](docs/privacy.md)
- 技术与兼容：[兼容性说明](docs/compatibility.md) · [内置脚本编解码](docs/native-scripts.md) · [架构](docs/architecture.md) · [构建与测试](docs/testing.md) · [迁移状态](docs/migration-status.md)

本项目基于 [morkt 的 GARbro](https://github.com/morkt/GARbro) 及 [crskycode 的维护版本](https://github.com/crskycode/GARbro)，采用 [MIT 许可证](LICENSE)。第三方组件许可与源码声明见 [docs/third-party.md](docs/third-party.md)。
