# HardSubEncoder

A .NET 10 console app that burns (hard-codes) UTF-8 subtitle files into videos using FFmpeg and exports three web-friendly MP4 versions: **1080p**, **720p**, and **480p**. Designed with Persian/Arabic (RTL) subtitles in mind, it works with any language supported by the configured font.

## Features

- **Three Qualities in One Command** — Encodes `1080p` (CRF 20), `720p` (CRF 21), and `480p` (CRF 22) sequentially via `libx264` (`-preset medium`).
- **Aspect-Ratio Safe Scaling** — Uses `scale=-2:<height>` so widths are calculated automatically and rounded to even numbers for H.264 compatibility.
- **RTL & UTF-8 Subtitle Support** — Burns `.srt` or `.ass` subtitles using FFmpeg's `subtitles` filter with `charenc=UTF-8`, customizable font/size, 1px outline, and no shadow.
- **Safe Path Handling** — Copies the subtitle file to a temporary directory under a short ASCII name (`sub.srt` / `sub.ass`) so spaces or special characters in paths do not break FFmpeg filter parsing; cleans up automatically on exit.
- **Stream-Copied Audio & Faststart MP4s** — Keeps original audio untouched (`-c:a copy`) and writes `yuv420p` MP4s with `-movflags +faststart`.
- **Live Progress & Full Logs** — Reads video duration via `ffprobe`, renders a 30-character console progress bar from FFmpeg `-progress pipe:1`, and writes exact commands and stderr output to `<name>_log.txt`.

Example console output:

```text
Encoding 1080p : [██████████████████████████████] 100.0% Encoded Successfully.
Encoding 720p  : [███████████░░░░░░░░░░░░░░░░░░░]  37.4%
```

## Requirements

- **.NET 10 SDK** (`TargetFramework: net10.0`)
- **FFmpeg & ffprobe** built with `libass` support (required for the `subtitles` filter)
- **macOS or Windows 10/11** (ships with Apple Silicon macOS defaults; Windows and Intel Macs require updating constants in `HardSubEncoder/Program.cs`)

## Installation

### macOS

1. Install the .NET 10 SDK and Homebrew `ffmpeg-full` (the standard `ffmpeg` formula may lack `libass`):

```bash
brew install --cask dotnet-sdk
brew install ffmpeg-full
ls /opt/homebrew/opt/ffmpeg-full/bin/ffmpeg /opt/homebrew/opt/ffmpeg-full/bin/ffprobe
```

*(On Intel Macs, Homebrew installs to `/usr/local` instead of `/opt/homebrew`; update `FfmpegPath` and `FfprobePath` in `HardSubEncoder/Program.cs` accordingly.)*

2. Clone and build:

```bash
git clone <repository-url>
cd HardSubEncoder
dotnet build -c Release
```

### Windows

1. Install the .NET 10 SDK, Git, and FFmpeg (the Gyan.dev build includes `libass`):

```powershell
winget install Microsoft.DotNet.SDK.10
winget install Git.Git
winget install Gyan.FFmpeg
```

Close and reopen your terminal, then verify `dotnet --version`, `ffmpeg -version`, and `ffprobe -version`.

2. Update the constants at the top of `HardSubEncoder/Program.cs` (because `Geeza Pro` does not exist on Windows):

```csharp
const string FfmpegPath = "ffmpeg";     // found through PATH
const string FfprobePath = "ffprobe";   // found through PATH
const string FontName = "Tahoma";       // supports Persian/Arabic; "Segoe UI" also works
```

3. Build:

```powershell
dotnet build -c Release
```

## Usage

```bash
dotnet run --project HardSubEncoder -- <video-path> <subtitle-path> [output-dir]
```

| Argument | Required | Description |
| :--- | :--- | :--- |
| `<video-path>` | Yes | Source video file |
| `<subtitle-path>` | Yes | UTF-8 subtitle file (`.srt` or `.ass`) |
| `[output-dir]` | No | Output directory (defaults to the source video's folder) |

### Examples

```bash
# macOS
dotnet run --project HardSubEncoder -- ~/Movies/lecture.mp4 ~/Movies/lecture.srt
dotnet run --project HardSubEncoder -- ~/Movies/lecture.mp4 ~/Movies/lecture.srt ~/Movies/out
```

```powershell
# Windows (PowerShell)
dotnet run --project HardSubEncoder -- "C:\Videos\lecture.mp4" "C:\Videos\lecture.srt"
dotnet run --project HardSubEncoder -- "C:\Videos\lecture.mp4" "C:\Videos\lecture.srt" "C:\Videos\out"
```

Or run a published build directly:

```bash
dotnet publish HardSubEncoder -c Release -o publish
./publish/HardSubEncoder ~/Movies/lecture.mp4 ~/Movies/lecture.srt           # macOS
.\publish\HardSubEncoder.exe "C:\Videos\lecture.mp4" "C:\Videos\lecture.srt" # Windows
```

### Output Files

For an input named `lecture.mp4`:

- `lecture_1080p_hardsub.mp4`
- `lecture_720p_hardsub.mp4`
- `lecture_480p_hardsub.mp4`
- `lecture_log.txt`

## Configuration

Settings are defined as constants at the top of `HardSubEncoder/Program.cs`:

| Constant | Default Value | Description |
| :--- | :--- | :--- |
| `FfmpegPath` | `/opt/homebrew/opt/ffmpeg-full/bin/ffmpeg` | Path to the `ffmpeg` executable |
| `FfprobePath` | `/opt/homebrew/opt/ffmpeg-full/bin/ffprobe` | Path to the `ffprobe` executable |
| `FontName` | `Geeza Pro` | Subtitle font name (must be installed on your system) |
| `FontSize` | `18` | Subtitle font size |
| `Qualities` | `1080p/20`, `720p/21`, `480p/22` | Tuples of `(Name, Height, Crf)` |

Lower CRF values produce higher quality and larger files (18–23 is typical). To add an output size, append a tuple to `Qualities`, e.g., `("1440p", 1440, 19)`.

## How It Works

1. Validates arguments and checks that both input files exist.
2. Calls `ffprobe` to read the video duration in seconds.
3. Copies the subtitle file to a temporary folder as `sub.srt` or `sub.ass`.
4. Scales first, then burns subtitles (`scale=-2:<height>,subtitles=sub.srt:charenc=UTF-8:force_style='...'`) so font size stays visually consistent across qualities.
5. Parses FFmpeg `-progress pipe:1` output to update the console progress bar.
6. Writes the exact FFmpeg command lines and stderr output to `<name>_log.txt`, then removes the temporary directory.

## Troubleshooting

| Problem | Fix |
| :--- | :--- |
| `No such filter: 'subtitles'` | Install an FFmpeg build with `libass` support (e.g., `ffmpeg-full` on macOS). |
| `Could not read video duration.` | Verify the video path, file integrity, and `FfprobePath`. |
| Garbled subtitle text | Save the subtitle file with UTF-8 encoding. |
| Wrong font or missing glyphs | Confirm `FontName` is installed and supports your script. |
| FFmpeg permission / not found error | Double-check `FfmpegPath` and `FfprobePath`. |

## Limitations

- Ships with macOS Homebrew defaults; Windows and Intel Macs require updating constants in `Program.cs`.
- Encodes sequentially on CPU (`libx264`), so long videos take time.
- Burning subtitles requires re-encoding the video track (video cannot be stream-copied).
- Overwrites existing output files with matching names (`-y`).

## Project Structure

```text
HardSubEncoder/
├── .gitignore
├── HardSubEncoder.sln
├── README.md
└── HardSubEncoder/
    ├── HardSubEncoder.csproj
    ├── Program.cs
    └── data/
        └── Vazirmatn-VariableFont_wght.ttf
```

*(Note: `HardSubEncoder/data/Vazirmatn-VariableFont_wght.ttf` is bundled in the project folder but is not currently referenced by `Program.cs` or `HardSubEncoder.csproj`.)*
