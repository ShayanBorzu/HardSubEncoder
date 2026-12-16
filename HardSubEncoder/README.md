# HardSubEncoder

A small .NET console app that **burns (hard-codes) subtitles into a video** with FFmpeg and exports the result in three sizes: **1080p, 720p and 480p**.

It was built with Persian/Arabic subtitles in mind (right-to-left text, UTF-8, a font that supports the script), but it works with any language your chosen font supports.

## The idea

Soft subtitles (a separate `.srt` file or a track inside the video) depend on the player. Many players, TVs, phones and messaging apps don't show them, or render RTL text incorrectly. A *hard-subbed* video has the text drawn directly onto the picture, so it looks the same everywhere.

HardSubEncoder automates the whole process with one command:

1. You give it a video and a subtitle file.
2. It re-encodes the video three times (1080p, 720p, 480p) with the subtitles burned in.
3. You get three ready-to-share MP4 files, a live progress bar and a log file.

## Features

- **One command, three outputs**: 1080p, 720p and 480p MP4 files.
- **Supports `.srt` and `.ass`** subtitle files (anything FFmpeg's `subtitles` filter can read).
- **UTF-8 subtitles** with a configurable font and size (default: Geeza Pro, 18, suitable for Persian/Arabic).
- **Aspect ratio preserved**: only the height is set; the width is calculated automatically and kept even for H.264.
- **Audio is copied untouched** (no quality loss, faster encoding).
- **Live progress bar** per quality, based on the real video duration (read with `ffprobe`).
- **Safe handling of file names**: the subtitle is copied to a temporary folder under a simple name, so spaces and special characters in paths don't break the FFmpeg filter.
- **Log file** with the exact FFmpeg commands and full FFmpeg output, for debugging.
- **Clear errors**: if an encode fails, the last lines of FFmpeg's output are shown and the log path is printed.
- **Web-friendly MP4s**: `yuv420p` and `+faststart` for wide compatibility and quick playback start.
- **Automatic cleanup** of temporary files.

Example console output:

```
Encoding 1080p : [██████████████████████████████] 100.0% Encoded Successfully.
Encoding 720p  : [███████████░░░░░░░░░░░░░░░░░░░]  37.4%
```

## Requirements

- **macOS** or **Windows 10/11** (the code ships with macOS defaults; Windows needs two small edits, shown below)
- **.NET 10 SDK** (the project targets `net10.0`)
- **FFmpeg with libass support** (needed for the `subtitles` filter)
- **Git** (only if you clone the repo)

## Installation

### macOS

**1. Install Homebrew** (skip if you already have it): <https://brew.sh>

**2. Install the .NET SDK**

```bash
brew install --cask dotnet-sdk
dotnet --version
```

You can also download it from <https://dotnet.microsoft.com/download>.

**3. Install FFmpeg (full build)**

The standard `ffmpeg` formula may not include the `subtitles` filter, so use the full build:

```bash
brew install ffmpeg-full
```

Check that the binaries exist at the paths the app expects:

```bash
ls /opt/homebrew/opt/ffmpeg-full/bin/ffmpeg /opt/homebrew/opt/ffmpeg-full/bin/ffprobe
```

On Intel Macs Homebrew lives in `/usr/local` instead of `/opt/homebrew`, so change the paths in `Program.cs` accordingly.

**4. Get and build the project**

```bash
git clone <your-repo-url>
cd HardSubEncoder
dotnet build -c Release
```

No code changes are needed on Apple Silicon: the default paths and the `Geeza Pro` font already match.

### Windows

Use **PowerShell** or **Windows Terminal**. `winget` is included in current versions of Windows 10/11.

**1. Install the .NET SDK and Git**

```powershell
winget install Microsoft.DotNet.SDK.10
winget install Git.Git
```

Close and reopen the terminal, then check:

```powershell
dotnet --version
```

You can also download the SDK from <https://dotnet.microsoft.com/download>.

**2. Install FFmpeg**

```powershell
winget install Gyan.FFmpeg
```

This is the Gyan.dev build, which includes libass, so the `subtitles` filter works. Close and reopen the terminal, then check that both tools are on your `PATH`:

```powershell
ffmpeg -version
ffprobe -version
```

**3. Get the project**

```powershell
git clone <your-repo-url>
cd HardSubEncoder
```

**4. Edit `Program.cs` for Windows**

Change the three constants at the top of the file:

```csharp
const string FfmpegPath = "ffmpeg";     // found through PATH
const string FfprobePath = "ffprobe";   // found through PATH
const string FontName = "Tahoma";       // supports Persian/Arabic; "Segoe UI" also works
```

Using just `ffmpeg` and `ffprobe` works on macOS too, as long as they are on the `PATH`. `Geeza Pro` does not exist on Windows, so a different font is required.

**5. Build**

```powershell
dotnet build -c Release
```

### Quick check (both systems)

Run it on a short test clip first:

```bash
dotnet run --project HardSubEncoder -- <video-path> <subtitle-path>
```

If it fails, open the generated `<video-name>_log.txt` for the full FFmpeg output.

## Usage

```bash
dotnet run --project HardSubEncoder -- <video-path> <subtitle-path> [output-dir]
```

| Argument | Required | Description |
| --- | --- | --- |
| `video-path` | Yes | The source video file. |
| `subtitle-path` | Yes | The subtitle file (`.srt` or `.ass`), UTF-8 encoded. |
| `output-dir` | No | Where to write the results. Defaults to the video's folder. |

### Examples

```bash
# Output next to the video
dotnet run --project HardSubEncoder -- ~/Movies/lecture.mp4 ~/Movies/lecture.srt

# Output to a custom folder
dotnet run --project HardSubEncoder -- ~/Movies/lecture.mp4 ~/Movies/lecture.srt ~/Movies/out
```

Windows (PowerShell):

```powershell
dotnet run --project HardSubEncoder -- "C:\Videos\lecture.mp4" "C:\Videos\lecture.srt"
dotnet run --project HardSubEncoder -- "C:\Videos\lecture.mp4" "C:\Videos\lecture.srt" "C:\Videos\out"
```

Or run the published build directly:

```bash
dotnet publish HardSubEncoder -c Release -o publish
./publish/HardSubEncoder ~/Movies/lecture.mp4 ~/Movies/lecture.srt      # macOS
```

```powershell
dotnet publish HardSubEncoder -c Release -o publish
.\publish\HardSubEncoder.exe "C:\Videos\lecture.mp4" "C:\Videos\lecture.srt"   # Windows
```

### Output files

For an input called `lecture.mp4`:

```
lecture_1080p_hardsub.mp4
lecture_720p_hardsub.mp4
lecture_480p_hardsub.mp4
lecture_log.txt
```

## Configuration

All settings are constants at the top of `Program.cs`:

| Setting | Default | Purpose |
| --- | --- | --- |
| `FfmpegPath` | `/opt/homebrew/opt/ffmpeg-full/bin/ffmpeg` | Path to FFmpeg. |
| `FfprobePath` | `/opt/homebrew/opt/ffmpeg-full/bin/ffprobe` | Path to ffprobe. |
| `FontName` | `Geeza Pro` | Subtitle font (must be installed on your system). |
| `FontSize` | `18` | Subtitle font size. |
| `Qualities` | 1080p/CRF 20, 720p/CRF 21, 480p/CRF 22 | Output heights and x264 quality. |

**CRF** controls quality versus file size: lower means better quality and a bigger file. Values around 18-23 are typical.

To add or remove an output size, edit the `Qualities` array, for example:

```csharp
("1440p", 1440, 19),
```

## How it works

1. Validates the arguments and checks that both files exist.
2. Runs `ffprobe` to get the video duration.
3. Copies the subtitle into a temporary folder as `sub.srt` / `sub.ass`.
4. For each quality, runs FFmpeg with the filter chain
   `scale=-2:<height>,subtitles=sub.srt:charenc=UTF-8:force_style='...'`
   and encodes with `libx264` (`-preset medium`).
5. Reads FFmpeg's `-progress` output to update the progress bar.
6. Writes everything to the log file and deletes the temporary folder.

The video is scaled **before** the subtitles are drawn, so the text is rendered at the final resolution and looks consistent in every size.

## Troubleshooting

| Problem | Fix |
| --- | --- |
| `No such filter: 'subtitles'` in the log | Your FFmpeg lacks libass. Install `ffmpeg-full`. |
| `Could not read video duration.` | The video path is wrong, the file is corrupt, or `FfprobePath` is incorrect. |
| Garbled subtitle text | Save the subtitle file as **UTF-8**. |
| Wrong font or missing glyphs | Make sure `FontName` is installed and supports your script. |
| Permission or "not found" errors for FFmpeg | Check `FfmpegPath` and `FfprobePath`. |

When an encode fails, open `<video-name>_log.txt` in the output folder for the full FFmpeg output.

## Limitations

- FFmpeg paths and the default font are set for macOS with Homebrew; on Windows (or Intel Macs) change those constants as described in [Installation](#installation).
- Qualities are encoded sequentially, so long videos take a while (CPU-based `libx264`).
- Re-encoding is required to burn subtitles, so the video can't be "stream copied".
- Output files are overwritten if they already exist (`-y`).