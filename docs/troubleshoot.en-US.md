# Troubleshooting

## Opening resources and encoding

Open the containing folder when a format needs sibling index or key files, or try **File → Open with format…** when automatic detection needs help. Set **Game scheme** or **Format parameters (JSON)** under **Advanced** in the top-right corner when decryption options are needed; passwords and keys stay in memory for the current session only.

If filenames or text look garbled, switch **Text & filename encoding** under **Advanced** (changing UI language does not change decoding encoding). To inspect raw text or bytes, select **Text** or **HEX** in **Preview mode**. Fixed encodings defined by a format or cipher always follow their specification.

Unrecognized files can still be inspected as raw data. GARbro does not detect or unpack executable wrappers, and some game-specific encryption variants remain unsupported. Verify that source files are intact and attach diagnostic logs when reporting an issue.

## Open With and file associations

Install the matching DEB, MSIX, or Flatpak package, or copy `GARbro.app` out of the macOS DMG into a permanent local folder; portable ZIP/TAR archives do not register associations. Restart your file manager after upgrading if the menu does not update. Installation never changes existing default apps; select GARbro manually in system settings if you want it as the default.

## Shortcuts, display, and input methods

Resolve conflicts or reset defaults under **Settings → Keyboard shortcuts**; text boxes and IMEs always keep editing priority. Linux prefers native Wayland with X11 fallback — set `GARBRO_LINUX_BACKEND=x11` when diagnosing display issues. Keep your IME service running for CJK input; on KDE 6 and other compositors supporting cursor shapes, the system supplies native cursors.

## Audio, video, and resource limits

Media plays only after you click **Play**. On Linux, verify that system `libsdl2-2.0-0` and `ffmpeg` are installed and check your audio device and volume; without an audio device, video plays muted. On Windows or macOS, re-extract or reinstall the complete package if video tools are missing.

Increase the time or memory limits in **Settings** if a large archive hits a safeguard. Completed outputs are kept after cancellation or failure: retry directly if the source did not change, or pick a new output folder if the source changed.

## Android storage and background tasks

Grant access to files or folders through the system file picker, and re-select them if access expires. Optional shared-storage access can reduce temporary copies for large local folders. Choose another output folder if a document provider cannot safely overwrite existing files.

Android extraction and conversion run in a foreground service with a cancellable notification. If the OS stops the app due to memory pressure or background limits, interrupted jobs are reported on the next launch with completed files kept. Audio pauses automatically when audio focus is lost or headphones disconnect.

## Installation and diagnostics

Portable downloads, DEB packages, and side-loaded Windows MSIX packages require the matching **.NET 11 Runtime** and CPU architecture; Microsoft Store and Flatpak packages include their runtime. For side-loaded MSIX on Windows, trust the `.cer` certificate from the same release before installing (do not submit side-loaded MSIX to the Microsoft Store).

Click **Copy system info** above to copy version and OS details, or use **Help → Export diagnostic logs…** to save a local diagnostic ZIP. Paths and keys are redacted automatically and logs are never uploaded on their own; review the archive before sharing it.
