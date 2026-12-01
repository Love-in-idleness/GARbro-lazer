# Install GARbro 1.2.0

Portable desktop archives, Debian/Ubuntu `.deb` packages and side-loaded Windows `.msix` packages require the external **.NET 11 Runtime** (the base .NET Runtime, not the Windows Desktop Runtime or SDK) matching your CPU architecture (`x64` or `arm64`).

**Microsoft Store** and **Flatpak** packages bundle their own .NET 11 runtime. Download `SHA256SUMS` from the same release to verify package integrity.

## Debian / Ubuntu (`.deb`)

Supported on **Debian 13** and **Ubuntu 24.04** (`linux-x64` and `linux-arm64`). Enable a `.NET 11` package source for your distribution if it is not already available, then install:

```sh
sudo apt install ./garbro-1.2.0-linux-x64.deb
```

Replace `linux-x64` with `linux-arm64` on ARM64. APT installs the declared runtime, `libsdl2-2.0-0` (>= 2.0.22) and `ffmpeg` dependencies.

- Launch GARbro from your application menu, `garbro-desktop`, or your file manager's **Open With** menu (the launcher does not open a terminal).
- Native Wayland is preferred, with automatic X11 fallback. See [linux-desktop.md](linux-desktop.md) for Wayland, IME and cursor diagnostics.
- Game-resource MIME associations are registered without changing existing default applications.
- Uninstall with `sudo apt remove garbro` (user settings remain in your profile).

## Other Linux distributions (`.tar.gz`)

Unpack `garbro-1.2.0-linux-x64.tar.gz` (or `linux-arm64`), install the matching `.NET 11 Runtime`, system `libsdl2-2.0-0` (>= 2.0.22) and `ffmpeg`, then run `app/GARbro.Desktop` (GUI) or `app/garbro` (CLI). Portable tarballs do not register file associations.

## Flatpak (`.flatpak`)

Release downloads include `.flatpak` bundles for `x64` and `arm64` with `.NET 11.0.0` and LGPL FFmpeg included inside the sandbox. Add the Flathub remote for the Freedesktop runtime, then install:

```sh
flatpak remote-add --user --if-not-exists flathub https://flathub.org/repo/flathub.flatpakrepo
flatpak install --user ./garbro-1.2.0-linux-x64.flatpak
flatpak run io.github.love_in_idleness.GARbro-lazer
```

Flathub catalog publication is pending; see [flathub.md](flathub.md) for offline build and submission details.

## Windows

### Microsoft Store (recommended)

Install directly from the [Microsoft Store](https://apps.microsoft.com/detail/9NP39X1TRVNM). The Store package bundles `.NET 11.0.0`, SDL2 and FFmpeg, requires no external runtime and exposes the `garbro` CLI command. (`store.msixupload` on GitHub Releases is for Partner Center submission; ordinary users do not need to download it.)

### Side-loaded MSIX (`.msix` + `.cer`)

Requires Windows 10 2004+ and the matching `x64` or `arm64` **.NET 11 Runtime**. Download both the `.msix` and its matching `.cer` certificate from the same release. The package is signed with a disposable per-release self-signed certificate (`CN=GARbro-no-wpf-Test`; private key discarded by CI). In an administrator PowerShell, trust the certificate and install:

```powershell
Import-Certificate -FilePath .\garbro-1.2.0-win-x64.cer -CertStoreLocation Cert:\LocalMachine\TrustedPeople
Add-AppxPackage .\garbro-1.2.0-win-x64.msix
```

Replace `win-x64` with `win-arm64` on ARM64. Trust the new release's certificate before upgrading. Remove the app from Windows Settings and remove the test certificate from `TrustedPeople` when no longer needed. Side-loaded MSIX uses a separate package identity from the Microsoft Store app and can coexist with it.

### Portable ZIP (`.zip`)

Needs no certificate trust (requires the matching `.NET 11 Runtime`). Unpack all files together and run `app\GARbro.Desktop.exe` (GUI) or `app\garbro.exe` (CLI). Portable ZIPs include SDL2 and FFmpeg and do not register file associations.

## macOS (`.dmg` / `.tar.gz`)

Supports **macOS 14+** on Apple silicon (`osx-arm64`) and Intel (`osx-x64`). Install the matching **.NET 11 Runtime**, open the DMG and copy the entire `GARbro` folder to `/Applications` or `~/Applications`.

- Launch `GARbro.app`; the CLI is `GARbro.app/Contents/Resources/app/garbro` (sharing the same libraries, SDL2 and FFmpeg).
- Packages use an ad-hoc local signature (not Apple Developer ID notarized). If Gatekeeper blocks launch, review the app and use **System Settings → Privacy & Security → Open Anyway** for GARbro rather than disabling Gatekeeper globally.
- Open With registrations preserve your existing default apps.

## Android 12+ development preview (`.apk`)

Choose `android-arm64-preview.apk` for most phones and tablets, or `android-x64-preview.apk` for x86 emulators. Install via Android's package installer and grant resource/output access through the system file picker. Development APKs use temporary CI signing keys and cannot upgrade in-place over an APK signed with a different key. See the user manuals (`manual.*.md`) for Android feature scope (built-in script codecs work; FFmpeg media conversion is unavailable).

## Settings and diagnostics

Preferences are stored in an atomic, versioned JSON file in your per-user application-data folder; decoding passwords and keys remain in memory for the current session only. **Help → Export logs** generates a local redacted diagnostic ZIP (never uploaded automatically). Offline manuals and troubleshooting guides are embedded in English, Simplified Chinese, Russian and Japanese.
