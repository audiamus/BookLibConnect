using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using core.audiamus.aux;

namespace core.audiamus.connect.app.web.Services {
  public static class MacSystemHelper {
    public static string GetDefaultSubDirectory (string subFolder) {
      string defdir = Environment.GetFolderPath (Environment.SpecialFolder.MyMusic);
      if (string.IsNullOrWhiteSpace (defdir) || !Directory.Exists (defdir)) {
        defdir = Environment.GetFolderPath (Environment.SpecialFolder.UserProfile);
        if (string.IsNullOrWhiteSpace (defdir) || !Directory.Exists (defdir))
          defdir = ApplEnv.LocalApplDirectory;
        defdir = Path.Combine (defdir, "Audio");
      }
      return Path.Combine (defdir, "Audible", subFolder);
    }

    public static async Task<string> PickFolderAsync (string initialPath, string prompt, CancellationToken cancellationToken = default) {
      if (!OperatingSystem.IsMacOS ())
        return null;

      string safePrompt = escapeAppleScript (string.IsNullOrWhiteSpace (prompt) ? "Choisir un dossier" : prompt);
      string script;

      if (!string.IsNullOrWhiteSpace (initialPath) && Directory.Exists (initialPath)) {
        string safeDir = escapeAppleScript (initialPath);
        script = $"POSIX path of (choose folder with prompt \"{safePrompt}\" default location POSIX file \"{safeDir}\")";
      } else {
        script = $"POSIX path of (choose folder with prompt \"{safePrompt}\")";
      }

      using var process = new Process {
        StartInfo = new ProcessStartInfo {
          FileName = "/usr/bin/osascript",
          RedirectStandardOutput = true,
          RedirectStandardError = true,
          UseShellExecute = false,
          CreateNoWindow = true,
        }
      };
      process.StartInfo.ArgumentList.Add ("-e");
      process.StartInfo.ArgumentList.Add (script);

      if (!process.Start ())
        return null;

      string stdout = await process.StandardOutput.ReadToEndAsync (cancellationToken);
      await process.WaitForExitAsync (cancellationToken);

      if (process.ExitCode != 0)
        return null;

      string chosen = stdout.Trim ();
      if (string.IsNullOrWhiteSpace (chosen))
        return null;

      return chosen.TrimEnd ('/');
    }

    public static bool RevealInFinder (string path) {
      if (string.IsNullOrWhiteSpace (path))
        return false;

      bool isFile = File.Exists (path);
      bool isDir = Directory.Exists (path);
      if (!isFile && !isDir)
        return false;

      try {
        if (OperatingSystem.IsMacOS ()) {
          using var process = new Process {
            StartInfo = new ProcessStartInfo {
              FileName = "/usr/bin/open",
              UseShellExecute = false,
              CreateNoWindow = true,
            }
          };
          if (isFile)
            process.StartInfo.ArgumentList.Add ("-R");
          process.StartInfo.ArgumentList.Add (path);
          process.Start ();
          return true;
        }

        ShellExecute.File (path);
        return true;
      } catch (Exception) {
        return false;
      }
    }

    public static bool OpenInMusicApp (string path) {
      if (!OperatingSystem.IsMacOS () || string.IsNullOrWhiteSpace (path))
        return false;

      try {
        var targets = new System.Collections.Generic.List<string> ();
        if (File.Exists (path)) {
          targets.Add (path);
        } else if (Directory.Exists (path)) {
          string[] audioFiles = Directory.GetFiles (path);
          Array.Sort (audioFiles, StringComparer.OrdinalIgnoreCase);
          foreach (string file in audioFiles) {
            string ext = Path.GetExtension (file).ToLowerInvariant ();
            if (ext is ".m4a" or ".mp3")
              targets.Add (file);
          }
          if (targets.Count == 0)
            return false;
        } else {
          return false;
        }

        using var process = new Process {
          StartInfo = new ProcessStartInfo {
            FileName = "/usr/bin/open",
            UseShellExecute = false,
            CreateNoWindow = true,
          }
        };
        process.StartInfo.ArgumentList.Add ("-a");
        process.StartInfo.ArgumentList.Add ("Music");
        foreach (string t in targets)
          process.StartInfo.ArgumentList.Add (t);
        process.Start ();
        return true;
      } catch (Exception) {
        return false;
      }
    }

    public static void OpenInBrowser (string url) {
      if (string.IsNullOrWhiteSpace (url))
        return;
      try {
        if (OperatingSystem.IsMacOS ()) {
          using var process = new Process {
            StartInfo = new ProcessStartInfo {
              FileName = "/usr/bin/open",
              UseShellExecute = false,
              CreateNoWindow = true,
            }
          };
          process.StartInfo.ArgumentList.Add (url);
          process.Start ();
          return;
        }
        ShellExecute.File (url);
      } catch (Exception) {
      }
    }

    private static string escapeAppleScript (string value) =>
      value.Replace ("\\", "\\\\").Replace ("\"", "\\\"");
  }
}
