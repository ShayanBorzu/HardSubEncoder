using System.Diagnostics;
using System.Globalization;
using System.Text;

/// <summary>
/// HardSubEncoder
/// --------------
/// Burns ("hard-codes") a subtitle file into a video using FFmpeg and produces
/// three MP4 versions: 1080p, 720p and 480p.
///
/// Usage:
///   HardSubEncoder &lt;video-path&gt; &lt;subtitle-path&gt; [output-dir]
///
/// Flow:
///   1. Validate the arguments and input files.
///   2. Ask ffprobe for the video duration (needed for the progress bar).
///   3. Copy the subtitle to a temp folder under a simple ASCII name
///      (avoids escaping problems with special characters in the FFmpeg filter).
///   4. For each quality: run FFmpeg, parse its progress output, draw a progress bar.
///   5. Write the full FFmpeg output to a log file and clean up the temp folder.
/// </summary>
class Program
{
    // ---- Configuration -----------------------------------------------------

    // Full paths to the FFmpeg binaries. The "ffmpeg-full" Homebrew build is used
    // because it includes libass, which the "subtitles" filter needs.
    // Change these if FFmpeg is installed somewhere else.
    const string FfmpegPath = "/opt/homebrew/opt/ffmpeg-full/bin/ffmpeg";
    const string FfprobePath = "/opt/homebrew/opt/ffmpeg-full/bin/ffprobe";

    // Subtitle font. "Geeza Pro" ships with macOS and supports Persian/Arabic script.
    const string FontName = "Geeza Pro";
    const int FontSize = 18;

    // Output qualities: label used in the file name, target height in pixels,
    // and the x264 CRF value (lower CRF = better quality and larger file).
    static readonly (string Name, int Height, int Crf)[] Qualities =
    {
        ("1080p", 1080, 20),
        ("720p", 720, 21),
        ("480p", 480, 22),
    };

    // ---- Entry point -------------------------------------------------------

    static async Task<int> Main(string[] args)
    {
        // At least the video and subtitle paths are required.
        if (args.Length < 2)
        {
            Console.WriteLine("Usage: HardSubEncoder <video-path> <subtitle-path> [output-dir]");
            return 1;
        }

        string video = Path.GetFullPath(args[0]);
        string sub = Path.GetFullPath(args[1]);
        // Output goes next to the source video unless a third argument is given.
        string outDir = args.Length > 2 ? Path.GetFullPath(args[2]) : Path.GetDirectoryName(video)!;

        if (!File.Exists(video))
        {
            Console.WriteLine("Video not found.");
            return 1;
        }

        if (!File.Exists(sub))
        {
            Console.WriteLine("Subtitle not found.");
            return 1;
        }

        Directory.CreateDirectory(outDir);

        // The total duration lets us turn FFmpeg's "current time" into a percentage.
        double totalSeconds = await GetDurationAsync(video);
        if (totalSeconds <= 0)
        {
            Console.WriteLine("Could not read video duration.");
            return 1;
        }

        // Work in a temporary folder and copy the subtitle there with a short,
        // safe name ("sub.srt" / "sub.ass"). FFmpeg's subtitles filter treats
        // characters like ':', ',', '\' and quotes specially, so a path with
        // spaces or unusual characters would otherwise need tricky escaping.
        // FFmpeg runs with this folder as its working directory, so the filter
        // can reference the file by its bare name.
        string tempDir = Path.Combine(Path.GetTempPath(), "hardsub_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        string tempSub = "sub" + Path.GetExtension(sub).ToLowerInvariant();
        File.Copy(sub, Path.Combine(tempDir, tempSub));

        try
        {
            string baseName = Path.GetFileNameWithoutExtension(video);

            // One log file per run, overwritten each time. It stores the exact
            // FFmpeg command lines and all of FFmpeg's stderr output.
            string logPath = Path.Combine(outDir, $"{baseName}_log.txt");
            using var log = new StreamWriter(logPath, append: false, Encoding.UTF8) { AutoFlush = true };

            // Encode the qualities one after another.
            foreach (var q in Qualities)
            {
                string output = Path.Combine(outDir, $"{baseName}_{q.Name}_hardsub.mp4");

                // Video filter chain:
                //   1. scale=-2:H  -> resize to height H; width is computed to keep the
                //                     aspect ratio and rounded to an even number (-2),
                //                     which H.264 requires.
                //   2. subtitles   -> burn the subtitle file into the picture, reading it
                //                     as UTF-8 and applying a custom style (font, size,
                //                     1px outline, no shadow).
                // Scaling comes first so the subtitles are drawn at the final resolution
                // and the font size looks consistent across all qualities.
                string vf = $"scale=-2:{q.Height}," +
                            $"subtitles={tempSub}:charenc=UTF-8:" +
                            $"force_style='FontName={FontName},FontSize={FontSize},Outline=1,Shadow=0'";

                var psi = new ProcessStartInfo(FfmpegPath)
                {
                    WorkingDirectory = tempDir,       // so "sub.srt" resolves correctly
                    RedirectStandardOutput = true,    // progress data arrives on stdout
                    RedirectStandardError = true,     // logs/errors arrive on stderr
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                // ArgumentList passes each argument as-is, so no manual quoting is needed.
                foreach (var a in new[]
                         {
                             "-y", "-nostdin", "-loglevel", "info",     // overwrite output, never wait for input
                             "-progress", "pipe:1", "-nostats",         // machine-readable progress on stdout
                             "-i", video,
                             "-vf", vf,
                             "-c:v", "libx264", "-preset", "medium", "-crf", q.Crf.ToString(),
                             "-pix_fmt", "yuv420p",                     // widest player compatibility
                             "-c:a", "copy",                            // keep the original audio untouched
                             "-movflags", "+faststart",                 // allow streaming/playback before full download
                             output
                         })
                    psi.ArgumentList.Add(a);

                // Record the command line in the log (handy for debugging/reproducing).
                lock (log)
                {
                    log.WriteLine($"===== {q.Name} =====");
                    log.WriteLine(FfmpegPath + " " + string.Join(" ", psi.ArgumentList.Select(a => $"\"{a}\"")));
                    log.WriteLine();
                }

                // Keeps the last few stderr lines so we can show them if FFmpeg fails.
                var tail = new Queue<string>();
                DrawBar(q.Name, 0, done: false);
                using var proc = Process.Start(psi)!;

                // stdout: "-progress" prints key=value lines. "out_time_us" is how much
                // of the output has been written so far (in microseconds), which we
                // compare with the total duration to get a percentage.
                proc.OutputDataReceived += (_, e) =>
                {
                    if (e.Data == null) return;
                    if (e.Data.StartsWith("out_time_us=") &&
                        long.TryParse(e.Data.AsSpan("out_time_us=".Length), out long us))
                    {
                        double percent = Math.Clamp(us / 1_000_000.0 / totalSeconds * 100, 0, 100);
                        DrawBar(q.Name, percent, done: false);
                    }
                };

                // stderr: write everything to the log and keep a rolling tail of 15 lines.
                proc.ErrorDataReceived += (_, e) =>
                {
                    if (e.Data == null) return;
                    lock (log) log.WriteLine(e.Data);
                    lock (tail)
                    {
                        tail.Enqueue(e.Data);
                        if (tail.Count > 15) tail.Dequeue();
                    }
                };

                proc.BeginOutputReadLine();
                proc.BeginErrorReadLine();
                await proc.WaitForExitAsync();

                // Stop at the first failure and show the last FFmpeg messages.
                if (proc.ExitCode != 0)
                {
                    Console.WriteLine();
                    Console.WriteLine($"Encoding {q.Name} FAILED (exit code {proc.ExitCode}).");
                    lock (tail) Console.WriteLine(string.Join(Environment.NewLine, tail));
                    Console.WriteLine($"Log saved to: {logPath}");
                    return proc.ExitCode;
                }

                DrawBar(q.Name, 100, done: true);
                Console.WriteLine();
            }
        }
        finally
        {
            // Always remove the temporary folder, even if encoding failed.
            try
            {
                Directory.Delete(tempDir, true);
            }
            catch
            {
                // Cleanup is best-effort; ignore errors.
            }
        }

        return 0;
    }

    // ---- Helpers -----------------------------------------------------------

    /// <summary>
    /// Draws a single-line progress bar. The leading '\r' returns the cursor to the
    /// start of the line so each call overwrites the previous one.
    /// </summary>
    static void DrawBar(string name, double percent, bool done)
    {
        const int width = 30;                              // bar width in characters
        int filled = (int)(percent / 100 * width);
        string bar = new string('█', filled) + new string('░', width - filled);
        string line = $"Encoding {name} : [{bar}] {percent,5:0.0}%";
        if (done) line += " Encoded Successfully.";
        Console.Write("\r" + line);
    }

    /// <summary>
    /// Uses ffprobe to read the container duration in seconds.
    /// Returns 0 if the duration cannot be determined.
    /// </summary>
    static async Task<double> GetDurationAsync(string file)
    {
        var psi = new ProcessStartInfo(FfprobePath)
        {
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        foreach (var a in new[]
                 {
                     "-v", "error",                                   // only print errors
                     "-show_entries", "format=duration",              // ask only for the duration
                     "-of", "default=noprint_wrappers=1:nokey=1",     // print the bare value, e.g. "123.456"
                     file
                 })
            psi.ArgumentList.Add(a);

        using var p = Process.Start(psi)!;
        string text = (await p.StandardOutput.ReadToEndAsync()).Trim();
        await p.WaitForExitAsync();

        // InvariantCulture ensures "." is read as the decimal separator on any system locale.
        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double d) ? d : 0;
    }
}