using System;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace core.audiamus.sysmgmt {
  internal static class MacHardwareInfo {
    private static readonly Lazy<(string PlatformUuid, string SerialNumber)> _ioregInfo =
      new Lazy<(string, string)> (queryIoreg);

    private static readonly Lazy<string> _cpuId =
      new Lazy<string> (queryCpuId);

    public static string PlatformUuid => _ioregInfo.Value.PlatformUuid;
    public static string SerialNumber => _ioregInfo.Value.SerialNumber;
    public static string CpuId => _cpuId.Value;

    private static (string PlatformUuid, string SerialNumber) queryIoreg () {
      string output = runCommand ("/usr/sbin/ioreg", "-rd1 -c IOPlatformExpertDevice");
      string uuid = extractIoregString (output, "IOPlatformUUID");
      string serial = extractIoregString (output, "IOPlatformSerialNumber");

      if (string.IsNullOrWhiteSpace (uuid))
        uuid = Environment.MachineName ?? string.Empty;
      if (string.IsNullOrWhiteSpace (serial))
        serial = uuid;

      return (uuid, serial);
    }

    private static string queryCpuId () {
      string cpu = runCommand ("/usr/sbin/sysctl", "-n machdep.cpu.brand_string")?.Trim ();
      if (string.IsNullOrWhiteSpace (cpu))
        cpu = runCommand ("/usr/sbin/sysctl", "-n hw.model")?.Trim ();
      if (string.IsNullOrWhiteSpace (cpu))
        cpu = Environment.MachineName ?? string.Empty;
      return cpu;
    }

    private static string extractIoregString (string output, string key) {
      if (string.IsNullOrWhiteSpace (output))
        return string.Empty;
      var match = Regex.Match (output, $"\"{Regex.Escape (key)}\"\\s*=\\s*\"([^\"]+)\"");
      return match.Success ? match.Groups[1].Value.Trim () : string.Empty;
    }

    private static string runCommand (string fileName, string arguments) {
      try {
        using var process = new Process {
          StartInfo = new ProcessStartInfo {
            FileName = fileName,
            Arguments = arguments,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
          }
        };
        if (!process.Start ())
          return string.Empty;
        string stdout = process.StandardOutput.ReadToEnd ();
        process.WaitForExit (3000);
        return stdout;
      } catch (Exception) {
        return string.Empty;
      }
    }
  }
}
