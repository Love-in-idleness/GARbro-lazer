# Linux desktop

## Audio and video dependencies

- **Audio**: Linux uses the distribution SDL2 library (`libsdl2-2.0-0 >= 2.0.22` on Debian/Ubuntu). DEB packages declare this dependency; portable tarballs do not bundle SDL2.
- **Video**: Preview and conversion use the system `ffmpeg` / `ffprobe` binaries (declared by DEB; bundled inside Flatpak from pinned LGPL FFmpeg 8.0.3 sources).

## Wayland and X11 backend selection

GARbro prefers native Wayland (`app_id`: `org.garbro.GARbro`) and falls back automatically to X11 if no usable Wayland compositor is available.

- `GARBRO_LINUX_BACKEND=auto` (default): native Wayland first, X11 fallback.
- `GARBRO_LINUX_BACKEND=wayland`: require native Wayland and report initialization errors.
- `GARBRO_LINUX_BACKEND=x11`: force X11 (useful for display/compositor troubleshooting).

Native Wayland requires a compositor advertising `xdg_wm_base` version 3 or newer. Older compositors (such as the older Sway package in Ubuntu 24.04) fall back automatically to X11; Ubuntu 24.04 GNOME supports native Wayland directly.

Required native libraries on Debian/Ubuntu (in addition to `.NET 11 Runtime`, `libsdl2-2.0-0` and `ffmpeg`):

```text
libwayland-client0 libwayland-cursor0 libwayland-egl1 libegl1 libgles2 libxkbcommon0 libfontconfig1
```

X11 libraries are needed for the X11 fallback, and a compositor-appropriate `xdg-desktop-portal` backend supplies system file-picker dialogs.

## Input methods (`zwp_text_input_v3`)

Avalonia 12.1.4 binds `zwp_text_input_v3` when advertised by the compositor. GARbro's editable fields support preedit, commit, surrounding text, selection and caret geometry without XIM environment-variable workarounds.

Because Avalonia 12.1.4 enables the text-input session before initial surrounding text is populated — causing wlroots compositors to omit surrounding-text capability — GARbro uses a small public-API client-reset adapter after focus initialization to re-enable cached state.

## System cursors (`wp_cursor_shape_v1`)

GARbro ships a narrowly scoped `Avalonia.Wayland 12.1.4-garbro.1` compatibility package ([tools/patches/avalonia-wayland/README.md](../tools/patches/avalonia-wayland/README.md)) that uses `wp_cursor_shape_v1` when available.

- On KDE 6 (KWin) and other compositors supporting `wp_cursor_shape_v1`, the compositor supplies the user's cursor theme, size, scaling and animations, including live changes while GARbro is running.
- On older compositors without `wp_cursor_shape_v1`, `libwayland-cursor` loads themes lazily according to `XCURSOR_THEME` and `XCURSOR_SIZE`.

## Reproducible Linux regression tests

### Wayland text-input-v3 (headless Sway)

Install `sway libwayland-dev libxkbcommon-dev libgles2` and a C compiler, build the solution, then run:

```sh
python3 tools/smoke-wayland.py
```

The test starts an isolated headless Sway compositor with XWayland disabled, never touches the user's active desktop, and verifies preedit, Chinese commit, UTF-8 surrounding-text deletion, focus transfer to a second input with Japanese commit, window rendering and archive extraction. Protocol XML notices live under `tests/wayland/protocols`.

### KDE 6 compositor cursors (nested KWin)

Install `kwin-wayland kwin-common breeze-cursor-theme plasma-wayland-protocols python3-dbus libwayland-dev gcc xvfb`, build `tests/GARbro.Desktop.NativeSmoke`, then run:

```sh
dbus-run-session -- /usr/bin/python3 tools/smoke-kde-cursors.py --output artifacts/kde-cursors
```

This launches a disposable nested KWin session and checks `wp_cursor_shape_v1` protocol messages, caption hover/pressed screenshots, live cursor theme/size updates and popup/dialog pointer events. Test the fallback path separately with `--expect-fallback --cursor-size 24` and `--cursor-size 48`.
