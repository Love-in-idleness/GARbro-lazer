# GARbro-lazer

[简体中文](README.md) · [English](README.en.md) · [Русский](README.ru.md) · **日本語**

クロスプラットフォームのゲームリソース閲覧・展開ツールです。アーカイブ内の画像・テキスト・HEX・音声・動画・スクリプトをプレビューし、展開・作成・変換をデスクトップ／Android アプリまたはコマンドラインで行えます（日本語・英語・簡体中国語・ロシア語対応）。

![GARbro の日本語デスクトップ画面](docs/screenshots/desktop-ja-dark.png)

## ダウンロードと起動

[最新リリースページ](https://github.com/Love-in-idleness/GARbro-lazer/releases/latest)から環境に合ったパッケージを選んでください。一般的な Intel / AMD PC は **x64**、Windows on ARM・ARM Linux・Apple シリコンは **arm64** です。GUI と CLI は同じ `app` フォルダーを共有します。

| プラットフォーム | パッケージ | 起動方法 |
| --- | --- | --- |
| Windows（ストア版） | [Microsoft Store](https://apps.microsoft.com/detail/9NP39X1TRVNM) | ランタイム同梱。アプリ起動と `garbro` CLI の両方に対応 |
| Windows（ポータブル） | `win-x64.zip` / `win-arm64.zip` | 展開して `app/GARbro.Desktop.exe` を実行 |
| Windows（サイドロード） | CPU に合った `.msix` と `.cer` | [インストール手順](docs/install.md)に従ってテスト証明書を信頼し、MSIX をインストール |
| Debian 13 / Ubuntu 24.04 | CPU に合った `.deb` | `apt` でインストール後、アプリ一覧または `garbro-desktop` から起動 |
| その他の Linux | `linux-x64.tar.gz` / `linux-arm64.tar.gz` | 展開して `app/GARbro.Desktop` を実行 |
| Flatpak | CPU に合った `.flatpak` | ランタイム・FFmpeg 同梱。ソフトウェアセンターか `flatpak install --user <ファイル>.flatpak` |
| macOS 14 以降 | `osx-arm64.dmg`（Apple シリコン）/ `osx-x64.dmg`（Intel） | DMG を開き、`GARbro` フォルダー全体をローカルへコピーして `GARbro.app` を起動 |
| Android 12+（開発プレビュー） | `android-arm64-preview.apk`（端末）/ `android-x64-preview.apk`（x86 エミュレーター） | システムのインストーラーで導入し、ファイル選択画面で権限を付与。詳細は [使い方](docs/manual.ja-JP.md) |

**Microsoft Store** 版と **Flatpak** 版以外のデスクトップ版には、CPU に合った [.NET 11 Runtime](https://dotnet.microsoft.com/download/dotnet/11.0) が必要です。依存ライブラリーや証明書・Gatekeeper の案内は [docs/install.md](docs/install.md) を参照してください。`store.msixupload` はストア提出用で通常は不要です。Flathub 公開は準備中です。

## ウィンドウで使う

リソースは 1 つのウィンドウ内のタブで開かれ、再起動や「別のアプリで開く」も既存ウィンドウへ渡されます。

1. **開く**：ファイル／フォルダーをドラッグするか、**ファイル → 開く / フォルダーを開く / 形式を指定して開く…** を選びます。右クリックや中クリックで新しいタブに開けます。
2. **閲覧**：フォルダーや入れ子アーカイブをダブルクリックで移動し、戻る・進む・上の階層へで切り替えられます。読み込み中でもキャンセル・タブ切り替え・別ファイルを開く操作が可能です。
3. **プレビュー**：画像（画面に合わせる / 原寸）、表示モード切替（**自動判定**・**テキスト**・対応スクリプトの**逆コンパイルテキスト**・オフセット移動対応の 64 KiB ページ **HEX**）、および手動再生の音声・動画（自動再生なし）に対応します。
4. **抽出・作成・変換**：選択項目または全体の抽出、再帰展開（成功時のみ出力先コピーを削除するオプション付き、元ファイルは不変）、22 形式のアーカイブ作成、画像（可逆 WebP・オフセット適用）・音声・動画・内蔵スクリプト変換に対応します。

文字化けするときは右上の **詳細設定** から Shift-JIS や GBK などの文字コードを直接切り替えられ、ゲームスキームや JSON パラメーターもここで設定できます。言語・テーマ・出力先・上限設定・形式ごとの設定・ショートカットは設定画面で変更できます。

| 既定のショートカット | 操作 |
| --- | --- |
| `Ctrl+O` / `Ctrl+P` | ファイルを開く / 設定 |
| `Ctrl+T` / `Ctrl+W` / `Ctrl+Tab` | 新規タブ / タブを閉じる / タブ切替 |
| `Enter` / `Backspace` | 選択項目を開く / 上の階層へ |
| `Alt+←` / `Alt+→` | 戻る / 進む |
| `Ctrl+A` / `Ctrl+C` | すべて選択 / ファイル名をコピー |
| `F3` / `F4` / `F6` | 選択項目をパック / 選択項目を抽出 / 変換 |
| `F5` / `Esc` | 更新 / 処理をキャンセル |

macOS では `Ctrl` の代わりに `Command` を使用でき、**設定 → キーボードショートカット** で自由にカスタマイズできます。DEB・MSIX・Flatpak・macOS アプリは既定のアプリを変更せず「別のアプリで開く」に登録されます（ZIP/TAR は未登録）。詳細は [使い方](docs/manual.ja-JP.md) をご覧ください。

## コマンドラインで使う

CLI はパッケージ内の `app` フォルダーにあります（Windows PowerShell では `./garbro` を `.\garbro.exe` に置き換えてください）：

```sh
# 日本語ヘルプを表示
./garbro --language ja-JP help

# 非暗号化 XP3 の一覧表示と抽出
./garbro list "data.xp3" --scheme none
./garbro extract "data.xp3" --scheme none -o "output"

# フォルダーと入れ子アーカイブを再帰処理
./garbro extract "game-data" --recursive --nested --scheme none -o "output"

# メディアとスクリプトの変換
./garbro convert "image.tlg" -o "image.png"
./garbro convert "image.png" -o "image.webp"
./garbro convert "voice.ogg" -o "voice.flac"
./garbro convert "movie.mpg" -o "movie.mp4"
./garbro convert "scene.gsc" -o "scene.tsc" --encoding shift_jis

# アーカイブ作成とスキームデータベース管理
./garbro create "assets" -o "data.xfl"
./garbro schemes "Formats.json.gz"
```

主なオプション：`--scheme none`、`--options`、`--format`、`--encoding shift_jis|gbk`、`--overwrite fail|skip|replace`、`--json`。詳細は `./garbro <コマンド> --help` で確認できます。

## サポートとドキュメント

問題が起きたらまずアプリ内の **ヘルプ → 使い方 / トラブルシューティング** をご確認ください。[Issues](https://github.com/Love-in-idleness/GARbro-lazer/issues/new/choose) へ報告する際はゲーム名・形式・OS・再現手順と **ヘルプ → ログをエクスポート** の診断アーカイブを添えてください。パスワードや鍵、共有権限のないゲームファイルは公開しないでください。

- ユーザー向け：[詳しい使い方](docs/manual.ja-JP.md) · [トラブルシューティング](docs/troubleshoot.ja-JP.md) · [インストール](docs/install.md) · [プライバシー](docs/privacy.md)
- 技術・互換性：[対応状況と制限](docs/compatibility.md) · [内蔵スクリプト変換](docs/native-scripts.md) · [アーキテクチャ](docs/architecture.md) · [ビルドとテスト](docs/testing.md) · [移行状況](docs/migration-status.md)

[morkt の GARbro](https://github.com/morkt/GARbro) と [crskycode の保守版](https://github.com/crskycode/GARbro) を基にした [MIT ライセンス](LICENSE) プロジェクトです。サードパーティーのライセンスは [docs/third-party.md](docs/third-party.md) をご覧ください。
