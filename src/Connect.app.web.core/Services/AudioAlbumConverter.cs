using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using core.audiamus.aux;
using core.audiamus.aux.ex;
using core.audiamus.booksdb;
using core.audiamus.util;
using static core.audiamus.aux.Logging;

namespace core.audiamus.connect.app.web.Services {
  public record AudioChapterSlice (double StartSeconds, double EndSeconds, string Title);

  public record AudioProbeInfo (
    string AudioCodec,
    string AudioProfile,
    double DurationSeconds,
    bool HasAttachedPic,
    List<AudioChapterSlice> Chapters
  );

  public record AlbumConversionResult (
    bool Success,
    string OutputPath,
    int TrackCount,
    string ErrorMessage
  );

  public sealed class AudioAlbumConverter {
    private static readonly string[] _searchDirs = {
      "/opt/homebrew/bin",
      "/usr/local/bin",
      "/usr/bin"
    };

    private static readonly object _convertLock = new ();

    public string FfmpegPath { get; }
    public string FfprobePath { get; }
    public bool IsAvailable => !string.IsNullOrEmpty (FfmpegPath) && !string.IsNullOrEmpty (FfprobePath);

    public IBookLibrary BookLibrary { private get; set; }

    public AudioAlbumConverter () {
      FfmpegPath = findExecutable ("ffmpeg");
      FfprobePath = findExecutable ("ffprobe");
    }

    public string ResolveM4bFile (Conversion conv, string downloadDir) {
      if (conv is null)
        return null;

      string stub = conv.DownloadFileName;
      if (!string.IsNullOrWhiteSpace (stub)) {
        string[] directCandidates = {
          stub.EndsWith (".m4b", StringComparison.OrdinalIgnoreCase) ? stub : stub + ".m4b",
          stub,
          stub + "_Stereo.m4b",
          stub + "_Mono.m4b"
        };
        foreach (string c in directCandidates) {
          if (File.Exists (c))
            return c;
        }
      }

      if (!string.IsNullOrWhiteSpace (downloadDir) && Directory.Exists (downloadDir) && !string.IsNullOrWhiteSpace (conv.Asin)) {
        try {
          string match = Directory
            .EnumerateFiles (downloadDir, $"*{conv.Asin}*.m4b")
            .FirstOrDefault ();
          if (match is not null)
            return match;
        } catch (Exception) {
        }
      }

      return null;
    }

    public string ResolveExistingAlbumPath (Book book, DownloadSettings ds, AlbumExportSettings albumSettings) {
      if (book is null)
        return null;

      string dest = book.Conversion?.DestDirectory;
      if (string.IsNullOrWhiteSpace (dest) && book.Components.Count > 0)
        dest = book.Components.Select (c => c.Conversion?.DestDirectory).FirstOrDefault (d => !string.IsNullOrWhiteSpace (d));

      if (!string.IsNullOrWhiteSpace (dest)) {
        if (File.Exists (dest))
          return dest;
        if (Directory.Exists (dest) && hasAudioFiles (dest))
          return dest;
      }

      string baseDir = !string.IsNullOrWhiteSpace (albumSettings?.OutputDirectory)
        ? albumSettings.OutputDirectory
        : ds?.DownloadDirectory;
      if (string.IsNullOrWhiteSpace (baseDir) || string.IsNullOrWhiteSpace (book.Title))
        return null;

      string safeTitle = sanitizeFileName (book.Title);
      string albumDir = Path.Combine (baseDir, safeTitle);
      if (Directory.Exists (albumDir) && hasAudioFiles (albumDir))
        return albumDir;

      foreach (string ext in new[] { ".m4a", ".mp3" }) {
        string singleFile = Path.Combine (baseDir, safeTitle + ext);
        if (File.Exists (singleFile))
          return singleFile;
      }

      return null;
    }

    public AlbumConversionResult ConvertBook (
      Book book,
      DownloadSettings downloadSettings,
      AlbumExportSettings albumSettings,
      IProgress<ProgressMessage> progress,
      CancellationToken cancellationToken,
      Action<Conversion> onNewStateCallback
    ) {
      if (albumSettings is null || albumSettings.Format == EAlbumOutputFormat.None)
        return new AlbumConversionResult (true, null, 0, null);

      if (!IsAvailable) {
        Log (1, this, () => "ffmpeg/ffprobe introuvable : conversion album impossible.");
        return new AlbumConversionResult (false, null, 0, "ffmpeg/ffprobe introuvable sur le système.");
      }

      string baseOutputDir = !string.IsNullOrWhiteSpace (albumSettings.OutputDirectory)
        ? albumSettings.OutputDirectory.Trim ()
        : downloadSettings?.DownloadDirectory?.Trim ();

      if (string.IsNullOrWhiteSpace (baseOutputDir))
        return new AlbumConversionResult (false, null, 0, "Aucun dossier de sortie configuré.");

      Directory.CreateDirectory (baseOutputDir);

      bool isMultiPart = (downloadSettings?.MultiPartDownload ?? false) && book.Components.Count > 0;
      var items = new List<(IBookCommon Item, int PartIndex, int TotalParts)> ();

      if (isMultiPart) {
        var comps = book.Components.OrderBy (c => c.PartNumber).ToList ();
        for (int i = 0; i < comps.Count; i++)
          items.Add ((comps[i], i + 1, comps.Count));
      } else {
        items.Add ((book, 1, 1));
      }

      string safeBookTitle = sanitizeFileName (book.Title ?? book.Asin ?? "Audiobook");
      bool isAlbumMode = albumSettings.Format is EAlbumOutputFormat.M4aAlbum or EAlbumOutputFormat.Mp3Album;
      string targetDir = isAlbumMode ? Path.Combine (baseOutputDir, safeBookTitle) : baseOutputDir;
      Directory.CreateDirectory (targetDir);

      string authors = !string.IsNullOrWhiteSpace (book.MultiAuthors) ? book.MultiAuthors : (book.Author ?? string.Empty);
      string year = book.ReleaseDate?.Year is int y && y != 2200 ? y.ToString (CultureInfo.InvariantCulture) : null;

      int totalTracksWritten = 0;
      string lastOutputPath = targetDir;

      lock (_convertLock) {
        foreach (var (item, partIndex, totalParts) in items) {
          cancellationToken.ThrowIfCancellationRequested ();

          var conv = item.Conversion;
          if (conv is null)
            continue;

          string m4bPath = ResolveM4bFile (conv, downloadSettings?.DownloadDirectory);
          if (string.IsNullOrWhiteSpace (m4bPath) || !File.Exists (m4bPath)) {
            Log (1, this, () => $"Fichier .m4b introuvable pour {item}");
            conv.State = EConversionState.conversion_error;
            onNewStateCallback?.Invoke (conv);
            return new AlbumConversionResult (false, null, totalTracksWritten, $"Fichier .m4b introuvable pour « {book.Title} ».");
          }

          conv.State = EConversionState.converting;
          onNewStateCallback?.Invoke (conv);

          List<AudioChapterSlice> fallbackChapters = loadDbChapters (item);

          var partResult = ConvertM4bFile (
            m4bPath: m4bPath,
            outputDir: targetDir,
            format: albumSettings.Format,
            bookTitle: book.Title ?? safeBookTitle,
            authors: authors,
            year: year,
            fallbackCoverPath: book.CoverImageFile,
            fallbackChapters: fallbackChapters,
            discNumber: totalParts > 1 ? partIndex : null,
            totalDiscs: totalParts > 1 ? totalParts : null,
            progress: progress,
            cancellationToken: cancellationToken
          );

          if (!partResult.Success) {
            conv.State = EConversionState.conversion_error;
            onNewStateCallback?.Invoke (conv);
            return partResult;
          }

          totalTracksWritten += partResult.TrackCount;
          lastOutputPath = partResult.OutputPath;

          conv.DestDirectory = isAlbumMode ? targetDir : partResult.OutputPath;
          BookLibrary?.SavePersistentState (conv, EConversionState.converted);
          onNewStateCallback?.Invoke (conv);
        }
      }

      if (albumSettings.AutoImportToMusicApp && OperatingSystem.IsMacOS ()) {
        MacSystemHelper.OpenInMusicApp (isAlbumMode ? targetDir : lastOutputPath);
      }

      return new AlbumConversionResult (true, isAlbumMode ? targetDir : lastOutputPath, totalTracksWritten, null);
    }

    public AlbumConversionResult ConvertM4bFile (
      string m4bPath,
      string outputDir,
      EAlbumOutputFormat format,
      string bookTitle,
      string authors,
      string year,
      string fallbackCoverPath,
      List<AudioChapterSlice> fallbackChapters,
      int? discNumber,
      int? totalDiscs,
      IProgress<ProgressMessage> progress,
      CancellationToken cancellationToken
    ) {
      if (!IsAvailable)
        return new AlbumConversionResult (false, null, 0, "ffmpeg/ffprobe introuvable.");
      if (!File.Exists (m4bPath))
        return new AlbumConversionResult (false, null, 0, $"Fichier source introuvable : {m4bPath}");

      Directory.CreateDirectory (outputDir);
      var probe = ProbeM4b (m4bPath);
      if (probe is null)
        return new AlbumConversionResult (false, null, 0, "Impossible d'analyser le fichier .m4b avec ffprobe.");

      bool canCopyAac = string.Equals (probe.AudioCodec, "aac", StringComparison.OrdinalIgnoreCase)
        && (string.IsNullOrWhiteSpace (probe.AudioProfile)
            || (!probe.AudioProfile.Contains ("USAC", StringComparison.OrdinalIgnoreCase)
                && !probe.AudioProfile.Contains ("xHE", StringComparison.OrdinalIgnoreCase)));

      string tmpCoverDir = Path.Combine (Path.GetTempPath (), "booklibconnect-cover-" + Guid.NewGuid ().ToString ("N"));
      string coverPath = null;

      try {
        if (probe.HasAttachedPic) {
          Directory.CreateDirectory (tmpCoverDir);
          string extracted = Path.Combine (tmpCoverDir, "cover.jpg");
          if (extractCoverImage (m4bPath, extracted, cancellationToken) && File.Exists (extracted) && new FileInfo (extracted).Length > 0)
            coverPath = extracted;
        }
        if (coverPath is null && !string.IsNullOrWhiteSpace (fallbackCoverPath) && File.Exists (fallbackCoverPath))
          coverPath = fallbackCoverPath;

        using var threadProgress = new ThreadProgressPerMille (pm => progress?.Report (pm));

        if (format is EAlbumOutputFormat.M4aSingle or EAlbumOutputFormat.Mp3Single) {
          bool isMp3 = format == EAlbumOutputFormat.Mp3Single;
          string ext = isMp3 ? ".mp3" : ".m4a";
          string fileStub = sanitizeFileName (bookTitle);
          if (discNumber.HasValue && totalDiscs > 1)
            fileStub = $"{fileStub} - Partie {discNumber.Value}";
          string outFile = Path.Combine (outputDir, fileStub + ext);

          var args = buildSingleFileArgs (m4bPath, coverPath, outFile, isMp3, canCopyAac, bookTitle, authors, year, discNumber, totalDiscs);
          bool ok = runFfmpeg (args, cancellationToken, out string err);
          if (!ok)
            return new AlbumConversionResult (false, null, 0, $"Erreur ffmpeg : {err}");

          threadProgress.Report (1.0);
          return new AlbumConversionResult (true, outFile, 1, null);
        }

        // Album mode: 1 track per chapter
        var chapters = resolveChapters (probe, fallbackChapters, bookTitle);
        bool mp3Album = format == EAlbumOutputFormat.Mp3Album;
        string trackExt = mp3Album ? ".mp3" : ".m4a";
        int totalTracks = chapters.Count;
        string numFmt = totalTracks >= 100 ? "D3" : "D2";

        for (int i = 0; i < totalTracks; i++) {
          cancellationToken.ThrowIfCancellationRequested ();

          var ch = chapters[i];
          int trackNum = i + 1;
          string chTitle = string.IsNullOrWhiteSpace (ch.Title) ? $"Chapitre {trackNum}" : ch.Title.Trim ();
          string safeChTitle = sanitizeFileName (chTitle);
          if (safeChTitle.Length > 100)
            safeChTitle = safeChTitle.Substring (0, 100).Trim ();

          string prefix = discNumber.HasValue && totalDiscs > 1
            ? $"{discNumber.Value}-{trackNum.ToString (numFmt, CultureInfo.InvariantCulture)}"
            : trackNum.ToString (numFmt, CultureInfo.InvariantCulture);

          string trackFile = Path.Combine (outputDir, $"{prefix} - {safeChTitle}{trackExt}");

          var args = buildChapterTrackArgs (
            m4bPath: m4bPath,
            coverPath: coverPath,
            outputFile: trackFile,
            startSeconds: ch.StartSeconds,
            endSeconds: ch.EndSeconds,
            isMp3: mp3Album,
            canCopyAac: canCopyAac,
            chapterTitle: chTitle,
            albumTitle: bookTitle,
            authors: authors,
            year: year,
            trackNum: trackNum,
            totalTracks: totalTracks,
            discNumber: discNumber,
            totalDiscs: totalDiscs
          );

          bool ok = runFfmpeg (args, cancellationToken, out string err);
          if (!ok)
            return new AlbumConversionResult (false, null, i, $"Erreur ffmpeg sur la piste {trackNum}/{totalTracks} : {err}");

          threadProgress.Report ((double)trackNum / totalTracks);
        }

        return new AlbumConversionResult (true, outputDir, totalTracks, null);
      } finally {
        try {
          if (Directory.Exists (tmpCoverDir))
            Directory.Delete (tmpCoverDir, recursive: true);
        } catch (Exception) {
        }
      }
    }

    public AudioProbeInfo ProbeM4b (string m4bPath) {
      try {
        using var process = new Process {
          StartInfo = new ProcessStartInfo {
            FileName = FfprobePath,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
          }
        };
        process.StartInfo.ArgumentList.Add ("-v");
        process.StartInfo.ArgumentList.Add ("quiet");
        process.StartInfo.ArgumentList.Add ("-print_format");
        process.StartInfo.ArgumentList.Add ("json");
        process.StartInfo.ArgumentList.Add ("-show_format");
        process.StartInfo.ArgumentList.Add ("-show_streams");
        process.StartInfo.ArgumentList.Add ("-show_chapters");
        process.StartInfo.ArgumentList.Add (m4bPath);

        if (!process.Start ())
          return null;

        string json = process.StandardOutput.ReadToEnd ();
        process.WaitForExit (15000);
        if (process.ExitCode != 0 || string.IsNullOrWhiteSpace (json))
          return null;

        using var doc = JsonDocument.Parse (json);
        var root = doc.RootElement;

        string audioCodec = null;
        string audioProfile = null;
        bool hasAttachedPic = false;

        if (root.TryGetProperty ("streams", out var streams) && streams.ValueKind == JsonValueKind.Array) {
          foreach (var s in streams.EnumerateArray ()) {
            string codecType = s.TryGetProperty ("codec_type", out var ct) ? ct.GetString () : null;
            if (codecType == "audio" && audioCodec is null) {
              audioCodec = s.TryGetProperty ("codec_name", out var cn) ? cn.GetString () : null;
              audioProfile = s.TryGetProperty ("profile", out var pr) ? pr.GetString () : null;
            } else if (codecType == "video") {
              if (s.TryGetProperty ("disposition", out var disp) &&
                  disp.TryGetProperty ("attached_pic", out var ap) &&
                  ap.GetInt32 () == 1) {
                hasAttachedPic = true;
              }
            }
          }
        }

        double duration = 0;
        if (root.TryGetProperty ("format", out var fmt) &&
            fmt.TryGetProperty ("duration", out var durEl) &&
            double.TryParse (durEl.GetString (), NumberStyles.Float, CultureInfo.InvariantCulture, out double d)) {
          duration = d;
        }

        var chapters = new List<AudioChapterSlice> ();
        if (root.TryGetProperty ("chapters", out var chArray) && chArray.ValueKind == JsonValueKind.Array) {
          int idx = 1;
          foreach (var ch in chArray.EnumerateArray ()) {
            double start = 0, end = 0;
            if (ch.TryGetProperty ("start_time", out var st))
              double.TryParse (st.GetString (), NumberStyles.Float, CultureInfo.InvariantCulture, out start);
            if (ch.TryGetProperty ("end_time", out var et))
              double.TryParse (et.GetString (), NumberStyles.Float, CultureInfo.InvariantCulture, out end);

            string title = null;
            if (ch.TryGetProperty ("tags", out var tags) && tags.TryGetProperty ("title", out var t))
              title = t.GetString ();

            if (end - start >= 0.25) {
              chapters.Add (new AudioChapterSlice (start, end, string.IsNullOrWhiteSpace (title) ? $"Chapitre {idx}" : title));
              idx++;
            }
          }
        }

        return new AudioProbeInfo (audioCodec, audioProfile, duration, hasAttachedPic, chapters);
      } catch (Exception exc) {
        Log (1, this, () => exc.Summary ());
        return null;
      }
    }

    private List<AudioChapterSlice> loadDbChapters (IBookCommon item) {
      var list = new List<AudioChapterSlice> ();
      if (BookLibrary is null || item is null)
        return list;

      try {
        if (item.ChapterInfo is null)
          BookLibrary.GetChapters (item);
        var flattened = BookLibrary.GetChaptersFlattened (item, new List<List<ChapterExtract>> ());
        if (flattened is null)
          return list;

        int idx = 1;
        foreach (var ch in flattened) {
          double start = ch.StartOffsetMs / 1000.0;
          double end = (ch.StartOffsetMs + ch.LengthMs) / 1000.0;
          if (end - start >= 0.25) {
            list.Add (new AudioChapterSlice (start, end, string.IsNullOrWhiteSpace (ch.Title) ? $"Chapitre {idx}" : ch.Title));
            idx++;
          }
        }
      } catch (Exception exc) {
        Log (1, this, () => exc.Summary ());
      }
      return list;
    }

    private static List<AudioChapterSlice> resolveChapters (
      AudioProbeInfo probe,
      List<AudioChapterSlice> fallbackChapters,
      string bookTitle
    ) {
      if (probe.Chapters.Count > 0)
        return probe.Chapters;
      if (fallbackChapters is not null && fallbackChapters.Count > 0)
        return fallbackChapters;
      double end = probe.DurationSeconds > 0 ? probe.DurationSeconds : 0;
      return new List<AudioChapterSlice> { new AudioChapterSlice (0, end, bookTitle ?? "Livre audio") };
    }

    private bool extractCoverImage (string m4bPath, string outputCoverPath, CancellationToken cancellationToken) {
      var args = new List<string> {
        "-y", "-v", "error",
        "-i", m4bPath,
        "-map", "0:v:0",
        "-c", "copy",
        outputCoverPath
      };
      return runFfmpeg (args, cancellationToken, out _);
    }

    private static List<string> buildChapterTrackArgs (
      string m4bPath,
      string coverPath,
      string outputFile,
      double startSeconds,
      double endSeconds,
      bool isMp3,
      bool canCopyAac,
      string chapterTitle,
      string albumTitle,
      string authors,
      string year,
      int trackNum,
      int totalTracks,
      int? discNumber,
      int? totalDiscs
    ) {
      var args = new List<string> { "-y", "-v", "error" };

      args.Add ("-ss");
      args.Add (startSeconds.ToString ("F6", CultureInfo.InvariantCulture));
      if (endSeconds > startSeconds) {
        args.Add ("-to");
        args.Add (endSeconds.ToString ("F6", CultureInfo.InvariantCulture));
      }
      args.Add ("-i");
      args.Add (m4bPath);

      bool hasCover = !string.IsNullOrWhiteSpace (coverPath) && File.Exists (coverPath);
      if (hasCover) {
        args.Add ("-i");
        args.Add (coverPath);
      }

      args.Add ("-map");
      args.Add ("0:a:0");
      if (hasCover) {
        args.Add ("-map");
        args.Add ("1:v:0");
      }

      args.Add ("-map_metadata");
      args.Add ("0");
      args.Add ("-map_chapters");
      args.Add ("-1");

      if (isMp3) {
        args.Add ("-c:a");
        args.Add ("libmp3lame");
        args.Add ("-q:a");
        args.Add ("2");
        args.Add ("-id3v2_version");
        args.Add ("3");
      } else if (canCopyAac) {
        args.Add ("-c:a");
        args.Add ("copy");
      } else {
        args.Add ("-c:a");
        args.Add (OperatingSystem.IsMacOS () ? "aac_at" : "aac");
        args.Add ("-b:a");
        args.Add ("128k");
      }

      if (hasCover) {
        args.Add ("-c:v");
        args.Add ("copy");
        args.Add ("-disposition:v:0");
        args.Add ("attached_pic");
      }

      addMetadata (args, "title", chapterTitle);
      addMetadata (args, "album", albumTitle);
      if (!string.IsNullOrWhiteSpace (authors)) {
        addMetadata (args, "artist", authors);
        addMetadata (args, "album_artist", authors);
      }
      addMetadata (args, "track", $"{trackNum}/{totalTracks}");
      if (discNumber.HasValue && totalDiscs > 1)
        addMetadata (args, "disc", $"{discNumber.Value}/{totalDiscs.Value}");
      addMetadata (args, "genre", "Audiobook");
      if (!string.IsNullOrWhiteSpace (year))
        addMetadata (args, "date", year);

      if (!isMp3) {
        addMetadata (args, "media_type", "1");
        args.Add ("-movflags");
        args.Add ("+faststart");
      }

      args.Add (outputFile);
      return args;
    }

    private static List<string> buildSingleFileArgs (
      string m4bPath,
      string coverPath,
      string outputFile,
      bool isMp3,
      bool canCopyAac,
      string bookTitle,
      string authors,
      string year,
      int? discNumber,
      int? totalDiscs
    ) {
      var args = new List<string> { "-y", "-v", "error", "-i", m4bPath };

      bool hasCover = !string.IsNullOrWhiteSpace (coverPath) && File.Exists (coverPath);
      if (hasCover) {
        args.Add ("-i");
        args.Add (coverPath);
      }

      args.Add ("-map");
      args.Add ("0:a:0");
      if (hasCover) {
        args.Add ("-map");
        args.Add ("1:v:0");
      }

      args.Add ("-map_metadata");
      args.Add ("0");
      args.Add ("-map_chapters");
      args.Add (isMp3 ? "-1" : "0");

      if (isMp3) {
        args.Add ("-c:a");
        args.Add ("libmp3lame");
        args.Add ("-q:a");
        args.Add ("2");
        args.Add ("-id3v2_version");
        args.Add ("3");
      } else if (canCopyAac) {
        args.Add ("-c:a");
        args.Add ("copy");
      } else {
        args.Add ("-c:a");
        args.Add (OperatingSystem.IsMacOS () ? "aac_at" : "aac");
        args.Add ("-b:a");
        args.Add ("128k");
      }

      if (hasCover) {
        args.Add ("-c:v");
        args.Add ("copy");
        args.Add ("-disposition:v:0");
        args.Add ("attached_pic");
      }

      addMetadata (args, "title", bookTitle);
      addMetadata (args, "album", bookTitle);
      if (!string.IsNullOrWhiteSpace (authors)) {
        addMetadata (args, "artist", authors);
        addMetadata (args, "album_artist", authors);
      }
      if (discNumber.HasValue && totalDiscs > 1)
        addMetadata (args, "disc", $"{discNumber.Value}/{totalDiscs.Value}");
      addMetadata (args, "genre", "Audiobook");
      if (!string.IsNullOrWhiteSpace (year))
        addMetadata (args, "date", year);

      if (!isMp3) {
        addMetadata (args, "media_type", "1");
        args.Add ("-movflags");
        args.Add ("+faststart");
      }

      args.Add (outputFile);
      return args;
    }

    private static void addMetadata (List<string> args, string key, string value) {
      if (string.IsNullOrWhiteSpace (value))
        return;
      args.Add ("-metadata");
      args.Add ($"{key}={value}");
    }

    private bool runFfmpeg (List<string> arguments, CancellationToken cancellationToken, out string errorOutput) {
      errorOutput = string.Empty;
      using var process = new Process {
        StartInfo = new ProcessStartInfo {
          FileName = FfmpegPath,
          RedirectStandardOutput = true,
          RedirectStandardError = true,
          UseShellExecute = false,
          CreateNoWindow = true,
        }
      };

      foreach (string arg in arguments)
        process.StartInfo.ArgumentList.Add (arg);

      if (!process.Start ()) {
        errorOutput = "Impossible de démarrer ffmpeg.";
        return false;
      }

      using var reg = cancellationToken.Register (() => {
        try {
          if (!process.HasExited)
            process.Kill (entireProcessTree: true);
        } catch (Exception) {
        }
      });

      string stderr = process.StandardError.ReadToEnd ();
      process.WaitForExit ();

      if (cancellationToken.IsCancellationRequested)
        throw new OperationCanceledException (cancellationToken);

      errorOutput = stderr.Trim ();
      return process.ExitCode == 0;
    }

    private static string sanitizeFileName (string name) {
      string pruned = (name ?? string.Empty).Prune ()?.Trim ();
      return string.IsNullOrWhiteSpace (pruned) ? "Audiobook" : pruned;
    }

    private static bool hasAudioFiles (string dir) {
      try {
        return Directory.EnumerateFiles (dir)
          .Any (f => Path.GetExtension (f).ToLowerInvariant () is ".m4a" or ".mp3");
      } catch (Exception) {
        return false;
      }
    }

    private static string findExecutable (string name) {
      string pathEnv = Environment.GetEnvironmentVariable ("PATH") ?? string.Empty;
      var candidates = pathEnv
        .Split (Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
        .Concat (_searchDirs)
        .Distinct ();

      foreach (string dir in candidates) {
        string full = Path.Combine (dir, name);
        if (File.Exists (full))
          return full;
      }
      return null;
    }
  }
}
