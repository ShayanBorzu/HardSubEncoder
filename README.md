# HardSubEncoder

A .NET 10 console app that burns (hard-codes) UTF-8 subtitle files into videos using FFmpeg and exports three web-friendly MP4 versions: **1080p**, **720p**, and **480p**. Designed with Persian/Arabic (RTL) subtitles in mind, it works with any language supported by the configured font.

## Features

- **Three Qualities in One Command** — Encodes `1080p` (CRF 20), `720p` (CRF 21), and `480p` (CRF 22) sequentially via `libx264` (`-preset medium`).
- **Aspect-Ratio Safe Scaling** — Uses `scale=-2:<height>` so widths are calculated automatically and rounded to even numbers for H.264 compatibility.
- **RTL & UTF-8 Subtitle Support** — Burns `.srt` or `.ass` subtitles using FFmpeg's `subtitles` filter with `charenc=UTF-8`, customizable font/size, 1px outline, and no shadow.
- **Safe Path Handling** — Copies the subtitle file to a temporary directory under a short ASCII name (`sub.srt` / `sub.ass`) so spaces or special characters in paths do not break FFmpeg filter parsing; cleans up automatically on exit.
- **Stream-Copied Audio & Faststart MP4s** — Keeps original audio untouched (`-c:a copy`) and writes `yuv420p` MP4s with `-movflags +faststart`.
- **Live Progress & Full Logs** — Reads video duration via `ffprobe`, renders a 30-character console progress bar from FFmpeg `-progress pipe:1`, and writes exact commands and stderr output to `<name>_log.txt`.

## Requirements

- **.NET 10 SDK** (`TargetFramework: net10.0`)
- **FFmpeg & ffprobe** built with `libass` support (for the `subtitles` filter)
  - **macOS (default in code):** Homebrew `ffmpeg-full` (`/opt/homebrew/opt/ffmpeg-full/bin/ffmpeg` and `ffprobe`)
  - **Windows:** `Gyan.FFmpeg` (via `winget`) and update the binary paths and font constants in `HardSubEncoder/Program.cs`

## Build

```bash
dotnet build -c Release
```

## Usage

```bash
dotnet run --project HardSubEncoder -- <video-path> <subtitle-path> [output-dir]
```

- `<video-path>` — Required path to the source video file.
- `<subtitle-path>` — Required path to the UTF-8 subtitle file (`.srt` or `.ass`).
- `[output-dir]` — Optional output directory (defaults to the source video's folder).

### Output Files

For an input named `lecture.mp4`:

- `lecture_1080p_hardsub.mp4`
- `lecture_720p_hardsub.mp4`
- `lecture_480p_hardsub.mp4`
- `lecture_log.txt`

> **Note:** Existing output files with the same names are overwritten (`-y`).

## Configuration

Settings are defined as constants at the top of `HardSubEncoder/Program.cs`:

| Constant | Default Value | Description |
| :--- | :--- | :--- |
| `FfmpegPath` | `/opt/homebrew/opt/ffmpeg-full/bin/ffmpeg` | Path to the `ffmpeg` executable |
| `FfprobePath` | `/opt/homebrew/opt/ffmpeg-full/bin/ffprobe` | Path to the `ffprobe` executable |
| `FontName` | `Geeza Pro` | Subtitle font name (e.g., `Tahoma` or `Segoe UI` on Windows) |
| `FontSize` | `18` | Subtitle font size |
| `Qualities` | `1080p/20`, `720p/21`, `480p/22` | Tuples of `(Name, Height, Crf)` |

*(The repo also includes `HardSubEncoder/data/Vazirmatn-VariableFont_wght.ttf`, though it is not currently referenced by `Program.cs`.)*

## Additional Documentation

For platform-specific installation commands, troubleshooting tips, and step-by-step setup examples, see `HardSubEncoder/README.md`.
