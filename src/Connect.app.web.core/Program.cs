using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using core.audiamus.aux;
using core.audiamus.aux.ex;
using core.audiamus.booksdb;
using core.audiamus.connect.app.web.Models;
using core.audiamus.connect.app.web.Services;
using core.audiamus.sysmgmt;
using core.audiamus.util;
using static core.audiamus.aux.Logging;

namespace core.audiamus.connect.app.web {
  internal record InstanceInfo (int Pid, string Url, DateTime StartedUtc);

  public static class Program {
    private const int DEFAULT_PORT = 17840;
    private const string CSRF_HEADER = "X-BookLib-Client";

    public static async Task<int> Main (string[] args) {
      CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;

      bool noBrowser = args.Any (a => string.Equals (a, "--no-browser", StringComparison.OrdinalIgnoreCase));
      bool selfTest = args.Any (a => string.Equals (a, "--self-test", StringComparison.OrdinalIgnoreCase));
      int? explicitPort = parsePortArg (args);

      if (selfTest)
        return await runSelfTestAsync ();

      configureLogging (args);

      string instanceFile = Path.Combine (ApplEnv.LocalApplDirectory, "web-instance.json");
      bool manageInstanceFile = !explicitPort.HasValue;

      if (manageInstanceFile) {
        string existingUrl = await tryFindRunningInstanceAsync (instanceFile);
        if (existingUrl is not null) {
          Console.WriteLine ($"Book Lib Connect est déjà en cours d'exécution sur {existingUrl}");
          if (!noBrowser)
            MacSystemHelper.OpenInBrowser (existingUrl);
          return 0;
        }
      }

      int port = choosePort (explicitPort);

      var builder = WebApplication.CreateBuilder (new WebApplicationOptions {
        Args = args,
        ContentRootPath = AppContext.BaseDirectory,
        WebRootPath = Path.Combine (AppContext.BaseDirectory, "wwwroot")
      });

      builder.Logging.ClearProviders ();
      builder.Logging.AddConsole ();
      builder.Logging.SetMinimumLevel (LogLevel.Warning);

      builder.WebHost.ConfigureKestrel (options => {
        options.Listen (IPAddress.Loopback, port);
      });

      builder.Services.ConfigureHttpJsonOptions (opts => {
        opts.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
      });

      builder.Services.AddSingleton<SseHub> ();
      builder.Services.AddSingleton<BookLibCoordinator> ();

      var app = builder.Build ();

      // Local CSRF & loopback protection for state-changing API requests
      app.Use (async (context, next) => {
        string path = context.Request.Path.Value ?? string.Empty;
        if (path.StartsWith ("/api/", StringComparison.OrdinalIgnoreCase)) {
          string method = context.Request.Method;
          bool isMutating = HttpMethods.IsPost (method) || HttpMethods.IsPut (method) || HttpMethods.IsDelete (method);
          if (isMutating) {
            if (!string.Equals (context.Request.Headers[CSRF_HEADER], "1", StringComparison.Ordinal)) {
              context.Response.StatusCode = StatusCodes.Status403Forbidden;
              await context.Response.WriteAsJsonAsync (new { error = "En-tête client manquant (protection CSRF locale)." });
              return;
            }

            if (context.Request.Headers.TryGetValue ("Origin", out var originValues)) {
              string origin = originValues.FirstOrDefault ();
              if (!string.IsNullOrEmpty (origin) &&
                  Uri.TryCreate (origin, UriKind.Absolute, out var originUri) &&
                  !isLoopbackHost (originUri.Host)) {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync (new { error = "Origine non autorisée." });
                return;
              }
            }
          }
        }
        await next ();
      });

      app.UseDefaultFiles ();
      app.UseStaticFiles ();

      mapEndpoints (app);

      var coordinator = app.Services.GetRequiredService<BookLibCoordinator> ();
      var lifetime = app.Services.GetRequiredService<IHostApplicationLifetime> ();

      // Start Kestrel first so the UI loads immediately while DB/Audible initialize
      await app.StartAsync ();

      var server = app.Services.GetRequiredService<IServer> ();
      var addressesFeature = server.Features.Get<IServerAddressesFeature> ();
      string boundUrl = addressesFeature?.Addresses.FirstOrDefault () ?? $"http://127.0.0.1:{port}";

      if (manageInstanceFile)
        writeInstanceFile (instanceFile, boundUrl);

      Log (1, typeof (Program), () =>
        $"{ApplEnv.ApplName} {ApplEnv.AssemblyVersion} ({RuntimeInformation.ProcessArchitecture}) listening on {boundUrl}");
      Console.WriteLine ($"Book Lib Connect disponible sur : {boundUrl}");

      // Trigger asynchronous initialization in background
      _ = Task.Run (() => coordinator.InitializeAsync (lifetime.ApplicationStopping));

      if (!noBrowser)
        MacSystemHelper.OpenInBrowser (boundUrl);

      lifetime.ApplicationStopping.Register (() => {
        coordinator.Shutdown ();
        if (manageInstanceFile)
          deleteInstanceFile (instanceFile);
      });

      await app.WaitForShutdownAsync ();
      return 0;
    }

    private static void mapEndpoints (WebApplication app) {
      app.MapGet ("/api/ping", () => Results.Ok (new {
        app = "BookLibConnect",
        version = ApplEnv.AssemblyVersion?.ToString (3) ?? "0.14.1",
        pid = Environment.ProcessId
      }));

      app.MapGet ("/api/state", (BookLibCoordinator coord) => Results.Ok (coord.GetState ()));

      app.MapGet ("/api/events", async (HttpContext ctx, SseHub hub, BookLibCoordinator coord, CancellationToken ct) => {
        ctx.Response.Headers.CacheControl = "no-cache";
        ctx.Response.Headers.Connection = "keep-alive";
        ctx.Response.ContentType = "text/event-stream; charset=utf-8";

        var jsonOpts = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        string initial = JsonSerializer.Serialize (coord.GetState (), jsonOpts);
        await ctx.Response.WriteAsync ($"event: state\ndata: {initial}\n\n", ct);
        await ctx.Response.Body.FlushAsync (ct);

        await foreach (var msg in hub.SubscribeAsync (ct)) {
          await ctx.Response.WriteAsync ($"event: {msg.Event}\ndata: {msg.Data}\n\n", ct);
          await ctx.Response.Body.FlushAsync (ct);
        }
      });

      app.MapPut ("/api/settings", async (UpdateSettingsRequest req, BookLibCoordinator coord) => {
        try {
          var state = await coord.UpdateSettingsAsync (req);
          return Results.Ok (state);
        } catch (Exception exc) {
          return Results.BadRequest (new { error = exc.Message });
        }
      });

      app.MapGet ("/api/profiles", (BookLibCoordinator coord) => {
        var state = coord.GetState ();
        return Results.Ok (new {
          profiles = state.Profiles,
          activeProfile = state.ActiveProfile,
          encryptConfiguration = state.EncryptConfiguration
        });
      });

      app.MapPost ("/api/profiles/auth-url", (AuthUrlRequest req, BookLibCoordinator coord) => {
        try {
          return Results.Ok (coord.BuildAuthUrl (req));
        } catch (Exception exc) {
          return Results.BadRequest (new { error = exc.Message });
        }
      });

      app.MapPost ("/api/profiles/complete-login", async (CompleteLoginRequest req, BookLibCoordinator coord) => {
        var result = await coord.CompleteLoginAsync (req);
        return Results.Ok (result);
      });

      app.MapPost ("/api/profiles/select", async (SelectProfileRequest req, BookLibCoordinator coord) => {
        try {
          return Results.Ok (await coord.SelectProfileAsync (req.Id));
        } catch (Exception exc) {
          return Results.BadRequest (new { error = exc.Message });
        }
      });

      app.MapPost ("/api/profiles/rename", async (RenameProfileRequest req, BookLibCoordinator coord) => {
        try {
          return Results.Ok (await coord.RenameProfileAsync (req.Id, req.Alias));
        } catch (Exception exc) {
          return Results.BadRequest (new { error = exc.Message });
        }
      });

      app.MapDelete ("/api/profiles/{id:int}", async (int id, BookLibCoordinator coord) => {
        try {
          var (success, message, state) = await coord.RemoveProfileAsync ((uint)id);
          return Results.Ok (new { success, message, state });
        } catch (Exception exc) {
          return Results.BadRequest (new { error = exc.Message });
        }
      });

      app.MapPost ("/api/profiles/encryption", (EncryptionToggleRequest req, BookLibCoordinator coord) =>
        Results.Ok (coord.SetEncryption (req.Encrypt)));

      app.MapGet ("/api/library", (BookLibCoordinator coord) =>
        Results.Ok (coord.GetLibraryBooks (triggerFileCheck: true)));

      app.MapGet ("/api/library/{bookId:int}", (int bookId, BookLibCoordinator coord) => {
        var detail = coord.GetBookDetail (bookId);
        return detail is null ? Results.NotFound () : Results.Ok (detail);
      });

      app.MapPost ("/api/library/{bookId:int}/convert-album", async (int bookId, BookLibCoordinator coord) => {
        try {
          await coord.ConvertSingleBookAlbumAsync (bookId);
          return Results.Ok (coord.GetState ());
        } catch (Exception exc) {
          return Results.BadRequest (new { error = exc.Message });
        }
      });

      app.MapPost ("/api/library/resync", async (ResyncRequest req, BookLibCoordinator coord) => {
        try {
          var books = await coord.ResyncLibraryAsync (req.FullResync);
          return Results.Ok (new { books, state = coord.GetState () });
        } catch (Exception exc) {
          return Results.BadRequest (new { error = exc.Message });
        }
      });

      app.MapGet ("/api/covers/{asin}", (string asin, BookLibCoordinator coord) => {
        var cover = coord.GetCoverFile (asin);
        if (cover is null)
          return Results.NotFound ();
        return Results.File (cover.Value.FilePath, cover.Value.ContentType);
      });

      app.MapPost ("/api/queue/add", (QueueSelectionRequest req, BookLibCoordinator coord) =>
        Results.Ok (coord.AddBooksToQueue (req.BookIds)));

      app.MapPost ("/api/queue/remove", (QueueSelectionRequest req, BookLibCoordinator coord) =>
        Results.Ok (coord.RemoveBooksFromQueue (req.BookIds)));

      app.MapPost ("/api/queue/clear", (BookLibCoordinator coord) =>
        Results.Ok (coord.ClearQueue ()));

      app.MapPost ("/api/queue/run", async (QueueRunRequest req, BookLibCoordinator coord) => {
        try {
          await coord.StartDownloadJobAsync (req?.ConversionIds);
          return Results.Ok (coord.GetState ());
        } catch (Exception exc) {
          return Results.BadRequest (new { error = exc.Message });
        }
      });

      app.MapPost ("/api/queue/abort", (BookLibCoordinator coord) => {
        coord.AbortDownloadJob ();
        return Results.Ok (coord.GetState ());
      });

      app.MapPost ("/api/prompts/{id}/respond", (string id, PromptResponseRequest req, BookLibCoordinator coord) => {
        bool ok = coord.RespondToPrompt (id, req.Choice);
        return ok ? Results.Ok (new { ok = true }) : Results.NotFound (new { error = "Prompt expiré ou introuvable." });
      });

      app.MapPost ("/api/system/pick-folder", async (PickFolderRequest req, CancellationToken ct) => {
        string chosen = await MacSystemHelper.PickFolderAsync (req?.InitialPath, req?.Prompt, ct);
        return Results.Ok (new { path = chosen });
      });

      app.MapPost ("/api/system/reveal", (RevealPathRequest req) => {
        bool ok = MacSystemHelper.RevealInFinder (req?.Path);
        return ok ? Results.Ok (new { ok = true }) : Results.BadRequest (new { error = "Chemin introuvable." });
      });

      app.MapPost ("/api/system/open-music", (RevealPathRequest req) => {
        bool ok = MacSystemHelper.OpenInMusicApp (req?.Path);
        return ok ? Results.Ok (new { ok = true }) : Results.BadRequest (new { error = "Impossible d'ouvrir cet album dans l'app Musique." });
      });

      app.MapPost ("/api/system/open-url", (OpenUrlRequest req) => {
        if (string.IsNullOrWhiteSpace (req?.Url) || !Uri.TryCreate (req.Url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)) {
          return Results.BadRequest (new { error = "URL non valide." });
        }
        MacSystemHelper.OpenInBrowser (uri.ToString ());
        return Results.Ok (new { ok = true });
      });

      app.MapPost ("/api/app/quit", (IHostApplicationLifetime lifetime, BookLibCoordinator coord) => {
        _ = Task.Run (async () => {
          await Task.Delay (150);
          coord.Shutdown ();
          lifetime.StopApplication ();
        });
        return Results.Ok (new { quitting = true });
      });
    }

    private static void configureLogging (string[] args) {
      var appSettings = SettingsManager.GetAppSettings<AppSettings> (optional: true);
      if (appSettings?.LogLevel is not null)
        Logging.Level = (int)appSettings.LogLevel.Value;
      else {
        var argParser = new ArgParser (args);
        uint? level = argParser.FindUIntArg ("Log");
        Logging.Level = level.HasValue ? (int)level.Value : 3;
      }
      Logging.InstantFlush = true;
    }

    private static int? parsePortArg (string[] args) {
      string envPort = Environment.GetEnvironmentVariable ("BOOKLIBCONNECT_PORT");
      if (int.TryParse (envPort, out int parsedEnv) && parsedEnv is > 0 and <= 65535)
        return parsedEnv;

      for (int i = 0; i < args.Length; i++) {
        if (string.Equals (args[i], "--port", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) {
          if (int.TryParse (args[i + 1], out int p) && p is >= 0 and <= 65535)
            return p;
        }
      }
      return null;
    }

    private static int choosePort (int? explicitPort) {
      if (explicitPort.HasValue)
        return explicitPort.Value;

      try {
        using var listener = new TcpListener (IPAddress.Loopback, DEFAULT_PORT);
        listener.Start ();
        listener.Stop ();
        return DEFAULT_PORT;
      } catch (SocketException) {
        return 0;
      }
    }

    private static bool isLoopbackHost (string host) =>
      string.Equals (host, "127.0.0.1", StringComparison.OrdinalIgnoreCase)
      || string.Equals (host, "localhost", StringComparison.OrdinalIgnoreCase)
      || string.Equals (host, "::1", StringComparison.OrdinalIgnoreCase);

    private static async Task<string> tryFindRunningInstanceAsync (string instanceFile) {
      try {
        if (!File.Exists (instanceFile))
          return null;

        string json = await File.ReadAllTextAsync (instanceFile);
        var info = JsonSerializer.Deserialize<InstanceInfo> (json);
        if (info is null || string.IsNullOrWhiteSpace (info.Url))
          return null;

        using var http = new HttpClient { Timeout = TimeSpan.FromMilliseconds (800) };
        using var resp = await http.GetAsync ($"{info.Url.TrimEnd ('/')}/api/ping");
        if (!resp.IsSuccessStatusCode)
          return null;
        string body = await resp.Content.ReadAsStringAsync ();
        return body.Contains ("BookLibConnect", StringComparison.Ordinal) ? info.Url : null;
      } catch (Exception) {
        return null;
      }
    }

    private static void writeInstanceFile (string instanceFile, string url) {
      try {
        string dir = Path.GetDirectoryName (instanceFile);
        if (!string.IsNullOrEmpty (dir))
          Directory.CreateDirectory (dir);

        var info = new InstanceInfo (Environment.ProcessId, url, DateTime.UtcNow);
        File.WriteAllText (instanceFile, JsonSerializer.Serialize (info));
        if (!OperatingSystem.IsWindows ()) {
          File.SetUnixFileMode (instanceFile, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
      } catch (Exception) {
      }
    }

    private static void deleteInstanceFile (string instanceFile) {
      try {
        if (File.Exists (instanceFile))
          File.Delete (instanceFile);
      } catch (Exception) {
      }
    }

    private static async Task<int> runSelfTestAsync () {
      Console.WriteLine ("=== BookLibConnect macOS Self-Test ===");

      // 1. HardwareId on macOS
      string cpuId = HardwareId.GetCpuId ();
      string mbId = HardwareId.GetMotherboardId ();
      string diskId = HardwareId.GetDiskId ();
      Console.WriteLine ($"[1] HardwareId: CpuId='{cpuId}', MotherboardId='{mbId}', DiskId='{diskId}'");
      if (string.IsNullOrWhiteSpace (cpuId) || string.IsNullOrWhiteSpace (mbId)) {
        Console.Error.WriteLine ("FAIL: HardwareId returned empty value.");
        return 1;
      }

      // 2. ExImage.FindImageFormat
      byte[] jpegHdr = { 0xFF, 0xD8, 0xFF, 0xE0 };
      byte[] pngHdr = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
      byte[] gifHdr = { (byte)'G', (byte)'I', (byte)'F', (byte)'8', (byte)'9', (byte)'a' };
      byte[] webpHdr = { (byte)'R', (byte)'I', (byte)'F', (byte)'F', 0, 0, 0, 0, (byte)'W', (byte)'E', (byte)'B', (byte)'P' };
      if (jpegHdr.FindImageFormat () != ".jpg" || pngHdr.FindImageFormat () != ".png" ||
          gifHdr.FindImageFormat () != ".gif" || webpHdr.FindImageFormat () != ".webp" ||
          new byte[] { 1, 2, 3 }.FindImageFormat () is not null) {
        Console.Error.WriteLine ("FAIL: ExImage.FindImageFormat failed.");
        return 1;
      }
      Console.WriteLine ("[2] ExImage.FindImageFormat: OK (jpg, png, gif, webp, invalid)");

      // 3. ExUnc.AsUncIfLong and ExString.Prune
      string longPath = "/tmp/" + new string ('a', 270) + "/book.m4b";
      string normalized = longPath.AsUncIfLong ();
      if (normalized.StartsWith (@"\\?\", StringComparison.Ordinal)) {
        Console.Error.WriteLine ($"FAIL: AsUncIfLong added Windows UNC prefix: {normalized}");
        return 1;
      }
      string pruned = "Dune: Book 1 / Special*Edition?".Prune ();
      if (pruned.Contains (':') || pruned.Contains ('/') || pruned.Contains ('*') || pruned.Contains ('?')) {
        Console.Error.WriteLine ($"FAIL: Prune left unsafe characters: {pruned}");
        return 1;
      }
      Console.WriteLine ($"[3] ExUnc & Prune: OK (len={normalized.Length}, pruned='{pruned}')");

      // 4. FileEx.Copy cross-platform FileStream
      string tmpDir = Path.Combine (Path.GetTempPath (), "booklibconnect-selftest-" + Guid.NewGuid ().ToString ("N"));
      Directory.CreateDirectory (tmpDir);
      try {
        string srcFile = Path.Combine (tmpDir, "source.bin");
        string dstFile = Path.Combine (tmpDir, "dest.bin");
        byte[] payload = RandomNumberGenerator.GetBytes (2 * 1024 * 1024 + 12345);
        await File.WriteAllBytesAsync (srcFile, payload);

        int progressReports = 0;
        bool copied = FileEx.Copy (srcFile, dstFile, overwrite: true, report: _ => Interlocked.Increment (ref progressReports));
        if (!copied || !File.Exists (dstFile)) {
          Console.Error.WriteLine ("FAIL: FileEx.Copy returned false.");
          return 1;
        }
        byte[] copiedBytes = await File.ReadAllBytesAsync (dstFile);
        if (!payload.SequenceEqual (copiedBytes)) {
          Console.Error.WriteLine ("FAIL: FileEx.Copy content mismatch.");
          return 1;
        }
        Console.WriteLine ($"[4] FileEx.Copy: OK ({payload.Length} bytes verified, reports={progressReports})");

        // 5. EF Core SQLite migration startup in isolated temp dir
        bool dbOk = await BookDbContextLazyLoad.StartupAsync (tmpDir, "test-audiobooks.db");
        string dbFile = Path.Combine (tmpDir, "test-audiobooks.db");
        if (!dbOk || !File.Exists (dbFile)) {
          Console.Error.WriteLine ("FAIL: BookDbContextLazyLoad.StartupAsync failed.");
          return 1;
        }
        Console.WriteLine ($"[5] BookDbContextLazyLoad.StartupAsync: OK ({new FileInfo (dbFile).Length} bytes)");

        // 6. AudioAlbumConverter M4A & MP3 chapter split test with embedded cover art
        var converter = new AudioAlbumConverter ();
        if (!converter.IsAvailable) {
          Console.Error.WriteLine ("FAIL: ffmpeg/ffprobe not found.");
          return 1;
        }
        string synthCover = Path.Combine (tmpDir, "cover.jpg");
        string synthMeta = Path.Combine (tmpDir, "chapters.txt");
        string synthM4b = Path.Combine (tmpDir, "sample.m4b");
        await File.WriteAllTextAsync (synthMeta,
          ";FFMETADATA1\n" +
          "[CHAPTER]\nTIMEBASE=1/1000\nSTART=0\nEND=2000\ntitle=Chapitre Un\n" +
          "[CHAPTER]\nTIMEBASE=1/1000\nSTART=2000\nEND=4000\ntitle=Chapitre Deux\n");

        runQuickProcess (converter.FfmpegPath, new[] {
          "-y", "-v", "error", "-f", "lavfi", "-i", "color=c=navy:s=200x200:d=1", "-frames:v", "1", synthCover
        });
        runQuickProcess (converter.FfmpegPath, new[] {
          "-y", "-v", "error",
          "-f", "lavfi", "-i", "sine=frequency=440:duration=4",
          "-i", synthCover,
          "-i", synthMeta,
          "-map", "0:a", "-map", "1:v", "-map_metadata", "2",
          "-c:a", "aac", "-b:a", "128k", "-c:v", "copy", "-disposition:v:0", "attached_pic",
          "-f", "ipod", synthM4b
        });

        string m4aOutDir = Path.Combine (tmpDir, "album-m4a");
        var m4aRes = converter.ConvertM4bFile (
          synthM4b, m4aOutDir, EAlbumOutputFormat.M4aAlbum, "Test Livre", "Auteur Test", "2026",
          null, null, null, null, null, CancellationToken.None);
        if (!m4aRes.Success || m4aRes.TrackCount != 2 || !File.Exists (synthM4b)) {
          Console.Error.WriteLine ($"FAIL: M4aAlbum conversion failed: {m4aRes.ErrorMessage}");
          return 1;
        }
        string track2M4a = Path.Combine (m4aOutDir, "02 - Chapitre Deux.m4a");
        if (!File.Exists (track2M4a)) {
          Console.Error.WriteLine ($"FAIL: Expected track missing: {track2M4a}");
          return 1;
        }
        var probeTrack2 = converter.ProbeM4b (track2M4a);
        if (probeTrack2 is null || probeTrack2.AudioCodec != "aac" || !probeTrack2.HasAttachedPic) {
          Console.Error.WriteLine ($"FAIL: Track 2 probe failed (codec={probeTrack2?.AudioCodec}, pic={probeTrack2?.HasAttachedPic})");
          return 1;
        }
        if (OperatingSystem.IsMacOS ()) {
          int afExit = runQuickProcess ("/usr/bin/afinfo", new[] { track2M4a });
          if (afExit != 0) {
            Console.Error.WriteLine ("FAIL: macOS afinfo rejected generated .m4a track.");
            return 1;
          }
        }

        string mp3OutDir = Path.Combine (tmpDir, "album-mp3");
        var mp3Res = converter.ConvertM4bFile (
          synthM4b, mp3OutDir, EAlbumOutputFormat.Mp3Album, "Test Livre", "Auteur Test", "2026",
          null, null, null, null, null, CancellationToken.None);
        string track2Mp3 = Path.Combine (mp3OutDir, "02 - Chapitre Deux.mp3");
        if (!mp3Res.Success || mp3Res.TrackCount != 2 || !File.Exists (track2Mp3)) {
          Console.Error.WriteLine ($"FAIL: Mp3Album conversion failed: {mp3Res.ErrorMessage}");
          return 1;
        }
        Console.WriteLine ($"[6] AudioAlbumConverter (M4A + MP3 + cover + afinfo): OK (m4b kept={File.Exists (synthM4b)})");
      } finally {
        try { Directory.Delete (tmpDir, recursive: true); } catch { }
      }

      Console.WriteLine ("ALL SELF-TESTS PASSED.");
      return 0;
    }

    private static int runQuickProcess (string fileName, string[] args) {
      using var p = new System.Diagnostics.Process {
        StartInfo = new System.Diagnostics.ProcessStartInfo {
          FileName = fileName,
          RedirectStandardOutput = true,
          RedirectStandardError = true,
          UseShellExecute = false,
          CreateNoWindow = true,
        }
      };
      foreach (string a in args)
        p.StartInfo.ArgumentList.Add (a);
      p.Start ();
      p.WaitForExit (15000);
      return p.ExitCode;
    }
  }
}
