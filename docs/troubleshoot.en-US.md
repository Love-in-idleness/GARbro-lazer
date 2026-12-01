# Troubleshooting

## Opening resources and encoding
Open the containing folder when a format needs sibling index or key files, or try **File → Open with format…** when automatic detection needs help. Select the matching game scheme in the decoder parameters; passwords and keys stay in memory for the current session only.

If filenames or text look garbled, change the encoding from **Advanced** in the top-right corner (changing UI language does not change decoding encoding); choose **Text** or **HEX (hexadecimal)** in **Preview mode** to inspect raw text or bytes. Fixed encodings required by a format or cipher keep their specification.

Unrecognized files can still be inspected as raw data. GARbro does not identify or unpack executable wrappers, and some game-specific encryption variants remain unsupported. Verify the source files are intact and attach a diagnostic log when reporting a problem.

## Open With and file associations
Install the matching DEB, MSIX or Flatpak package, or copy `GARbro.app` out of the macOS DMG to a permanent local folder; portable ZIP/TAR downloads do not register associations. Restart your file manager after upgrading if needed. Installation preserves existing default applications; choose GARbro manually if you want it as the default.

## Shortcuts, display and input methods
Resolve conflicts or restore defaults under **Settings → Keyboard shortcuts**; text boxes and IMEs always retain editing priority. Linux prefers native Wayland with X11 fallback — set `GARBRO_LINUX_BACKEND=x11` to diagnose display issues. Keep your IME service running for CJK input; on KDE 6 and other compositors supporting cursor-shape, the system supplies standard cursors.

## Audio, video and resource limits
Media plays only when you click **Play**. On Linux, ensure system `libsdl2-2.0-0` and `ffmpeg` are installed and check your audio device and volume; without an audio device, video plays muted. On Windows/macOS, reinstall or re-extract the complete package if video tools are missing.

Increase time or memory limits in **Settings** if a large archive hits a safeguard. Completed outputs are preserved after cancellation or failure; retry with the same source, or choose a new output folder if the source changed.

## Android storage and background tasks
Grant access to files or folders through the system picker, and re-select them if access expires. Optional shared-storage access can reduce temporary copies for large local folders. Choose another output folder if a document provider cannot safely replace existing files.

Android extraction and conversion run in a foreground service with a cancellable notification. The OS may stop the app under memory pressure or background time limits; interrupted jobs are reported on the next launch with completed files kept. Audio pauses automatically when audio focus is lost or headphones disconnect.

## Installation and diagnostics
Portable downloads, DEB and side-loaded MSIX require the matching **.NET 11 Runtime** and CPU architecture; Microsoft Store and Flatpak packages include their runtime. For side-loaded MSIX on Windows, trust the `.cer` certificate from the same release before installing (do not submit side-loaded MSIX to the Microsoft Store).

Use **Help → Export logs** to save a local diagnostic ZIP. Personal paths and key material are redacted, and logs are never uploaded automatically; review the archive before sharing it.
