# GARbro 使用说明

## 运行环境与安装

便携包、Linux DEB 和 Windows 侧载 MSIX 需要预先安装对应架构的 .NET 11 Runtime；Microsoft Store 包与 Flatpak 包已自带运行时。Linux DEB 依赖的原生库见 `linux-desktop.md`。Windows 侧载 MSIX 使用每次发行独立生成的测试证书，安装或升级前需先信任同版本附带的 `.cer` 证书；也可使用免证书的 ZIP 便携包。

安装 DEB、MSIX、Flatpak 或 macOS 应用后，GARbro 会注册到系统文件管理器的“打开方式”中，不会修改现有默认应用；ZIP/TAR 便携版不注册关联。

## 标签页与浏览资源

顶部菜单栏依次为 **文件、处理、选择、视图、设置、帮助**，右侧为 **高级选项**（窄屏自动收为图标）。地址栏下方的面包屑路径支持点击直达任意上级目录或归档，三栏分隔线支持拖动调宽（双击复位）。

- **单窗口多标签**：打开或拖入多个文件/目录时会分别创建标签页，再次打开已有资源会切换到对应标签；重复启动或通过“打开方式”启动也会转发到已有窗口。每个标签独立保存位置、导航历史、搜索、编码和选择状态。
- **打开与进入**：通过“文件 → 打开归档 / 打开目录”或直接拖放打开资源；双击目录或归档进入内部（支持嵌套归档），使用后退、前进、上一级返回。右键列表项或鼠标中键单击可在新标签页中打开，保留原标签位置。
- **以指定格式打开**：自动识别不适用时，可通过“文件 → 以指定格式打开…”或右键单个磁盘文件，按名称、格式标记或扩展名搜索并指定归档/图像解码器。指定格式随当前标签保留，子归档仍使用自动识别。
- **搜索、排序与操作**：搜索与加载均在后台执行，加载过程中可随时取消、切换标签或打开其他资源。支持按名称/类型/大小/原始顺序排序、全选、通配符选择（小键盘 `+`）、右键指定资源类型、在文件管理器中显示，以及确认后将磁盘文件移入系统回收站。

## 预览、HEX 与媒体播放

- **图像**：支持适应预览区与原始尺寸（`Ctrl+H` 适应窗口）。
- **文本与反编译脚本**：支持分页、换行与复制；在预览区右上角**预览模式**下拉框中可切换**自动识别**、**文本**（使用当前文字编码查看）或**反编译文本**（受支持的脚本）。如需更改文本或文件名解码编码，请从窗口右上角**高级选项**切换。
- **HEX（十六进制）**：在**预览模式**选择 **HEX（十六进制）** 可查看任意文件原始字节（每页 64 KiB，含偏移、字节与 ASCII），支持翻页、复制和**跳到偏移…**（支持带或不带 `0x` 前缀的十六进制地址）。
- **音频与视频**：选中后仅显示元数据或静态画面，点击**播放**才准备并播放，绝不自动出声。支持暂停、停止、进度定位与音量调节；切换文件或标签页会停止播放并清理临时缓存。Linux 使用系统 SDL2 与 FFmpeg，缺少视频工具时请安装 `ffmpeg`；Windows 与 macOS 包已内置。无音频设备时视频静音播放。

## 提取资源

选中项目按 `F4`（提取所选），或使用“全部提取”处理当前目录的所有项目（包括被搜索过滤隐藏的项目）。

- **递归解包**：在提取对话框勾选“递归解包”以扫描子目录与子归档；提取所选时递归不会扩大到未选中的同级项。普通文件直接写入输出目录，归档展开到同名 `.unpacked` 目录（单归档直接写入 `-o` 目标目录）。
- **输出清理选项**：“不保留子归档文件”在整项任务成功后清理输出中的子归档副本；“不保留原始多媒体格式”仅清理本任务成功转换后的输出副本。两者绝不修改源游戏文件，任务失败、跳过或触及深度上限时保留副本。
- **冲突与限额**：可设置覆盖策略（失败 / 跳过 / 替换）、资源类型过滤以及时间和内存上限。取消任务会保留已完成文件并清理未完成的临时文件。

## 封包（创建归档）

从工具栏、处理菜单或右键菜单选择**封包所选**（`F3`）或**全部封包**（均包含子目录）。选择 22 种可写归档格式之一及输出路径，需要时展开**归档格式参数**。

封包时可同时启用图像、音频、视频或脚本转换（默认“不转换脚本”）。勾选“不打包转换前的原文件”后，成功转换的条目仅将转换结果入包，源文件仍留在磁盘。条目重名或转换失败会中止整包并保留已有输出。

## 媒体与脚本转换

按 `F6` 或从菜单打开**格式转换**（提取与封包共用相同输出选项）：

- **图像**：PNG、BMP、JPEG、TIFF、**WebP（无损，保留透明通道）**，可选“转换时将图像偏移应用到画布”。
- **音频 / 视频**：音频支持自动通用格式、WAV、FLAC、M4A（桌面端还支持 Ogg Vorbis、Opus、AIFF）；视频支持 MP4 与 MKV。
- **内置脚本导出与回编**（无需 Python / Ruby / 外部编译器，桌面与 Android 均可离线使用）：
  - `GSC` ↔ UTF-8 `TSC`
  - `BGI / Ethornell`（`._bs` 或无扩展名 / `._bp`）↔ `BSD` / `BPD`（外置 `#string_table` 需先合并为单文件）
  - `Artemis ASB` ↔ 结构化 JSON（`AST` 可导出 UTF-8）
  - `NScripter`（`nscript.dat`）与 `Unity Utage`（`data.dsm`）↔ `TXT`
  - `RPG Maker`（`Scripts.rxdata` / `.rvdata` / `.rvdata2`）↔ `.rgss.json`（也可仅导出 Ruby 源码）
  - `Luca System`（`SCRIPT.PAK`）↔ `.luca.json`（需选择对应游戏方案，如 `LOOPERS`）
  - `Ren'Py`（`.rpyc` / `.rpymc`）→ `RPY` / `RPYM`（仅导出）
  - `KiriKiri TJS2100` → 可读 `TJS`（通过内置 Furikiri Core，仅导出）

回编源文本需使用 UTF-8 或带 BOM 的 Unicode；自动目标编码对 GSC/BGI/NScripter 使用 CP932，对 ASB 使用 UTF-8，DSM 固定 UTF-8；无法编码的字符会报错并保留已有输出。请始终使用单独的输出目录。

## 设置、快捷键与帮助

- **高级选项与设置**（`Ctrl+P`）：窗口右上角**高级选项**提供文本/文件名编码、游戏方案与 JSON 格式参数的快捷调整；**设置**可配置界面语言（中/英/俄/日）、主题、动态取色、默认输出目录、时间与内存上限、格式专属参数与自定义快捷键。普通设置跨重启保存；解码口令/密钥仅保留在当前会话中。
- **默认快捷键**（macOS 可用 `Command` 代替 `Ctrl`）：`Ctrl+O` 打开、`Ctrl+P` 设置、`Ctrl+Q` 退出、`Ctrl+T`/`Ctrl+W`/`Ctrl+Tab` 标签操作、`F3` 封包、`F4` 提取、`F5` 刷新、`F6` 转换、`Enter` 进入、`Backspace`/`Ctrl+PageUp` 上一级、`Alt+←/→` 后退/前进、`Ctrl+A` 全选、`Ctrl+C` 复制文件名、`Esc` 取消、`Alt+Shift+T`/`S` 切换工具栏/状态栏。可在“设置 → 快捷键”搜索、录入并解决冲突。
- **帮助与离线方案库**：包含使用说明、故障排查、开源协议、关于（列出所有已注册格式，实际验证范围见 `compatibility.md`）、手动检查更新、**导入本地方案库…**（离线载入 SchemeTool 导出的 `.json` / `.json.gz`，校验通过后与内置方案库叠加生效）以及**日志导出**（本地脱敏 ZIP，绝不自动上传）。

## 命令行（CLI）

界面与 CLI 均支持 `--language zh-CN|en-US|ru-RU|ja-JP`（可置于子命令前或后），命令名与 JSON 字段保持不变；文件名以 `-` 开头时放在 `--` 之后。

```sh
garbro --language zh-CN help
garbro list "data.xp3" --scheme none
garbro extract "game-data" --recursive --nested --image-format webp --discard-child-archives -o "output"
garbro extract "scene.xfl" --format XFL --script-format EXPORT --adjust-offset -o "output"
garbro create "assets" -o "data.zip" --image-format webp --discard-original-media
garbro convert "scene.gsc" -o "scene.tsc" --encoding gbk
garbro convert "edited.tsc" -o "scene.gsc" --encoding shift_jis
garbro convert "Scripts.rvdata2" -o "Scripts.rvdata2.rgss.json"
garbro convert "Scripts.rvdata2.rgss.json" -o "Scripts.rvdata2" --to RGSS
garbro convert "SCRIPT.PAK" -o "SCRIPT.PAK.luca.json" --scheme LOOPERS
garbro convert "SCRIPT.PAK.luca.json" -o "SCRIPT.PAK" --to LUCA --scheme LOOPERS
garbro convert "scripts.rpa" --entry "game/script.rpyc" -o "script.rpy"
garbro schemes "Formats.json.gz"        # 保存外部方案库（--check 仅校验，--reset 恢复内置）
```

## 平台说明：Flatpak 与 Android

- **Flatpak**：通过系统文件选择器授权文件与输出目录；需要同目录索引或密钥时请选择整个文件夹。沙箱中不提供宿主回收站命令。
- **Android 12+ 开发预览**：主流设备选 ARM64 APK，x86 模拟器选 x64 APK。使用相同的标签页界面、后台解码服务与内置脚本编解码，音视频预览调用系统播放器；暂不支持依赖 FFmpeg 的媒体转换。开发 APK 使用临时签名，不能直接覆盖不同签名的安装。
