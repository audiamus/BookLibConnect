using System;
using System.Management;
using System.Runtime.Versioning;

namespace core.audiamus.sysmgmt {
  /// <summary>
  /// http://jai-on-asp.blogspot.com/2010/03/finding-hardware-id-of-computer.html
  /// </summary>
  public static class HardwareId {
    public static string GetCpuId () {
      if (OperatingSystem.IsMacOS ())
        return MacHardwareInfo.CpuId;
      if (OperatingSystem.IsWindows ())
        return getWindowsCpuId ();
      return Environment.MachineName ?? string.Empty;
    }

    public static string GetDiskId () {
      if (OperatingSystem.IsMacOS ())
        return MacHardwareInfo.SerialNumber;
      if (OperatingSystem.IsWindows ())
        return getWindowsDiskId ();
      return Environment.MachineName ?? string.Empty;
    }

    public static string GetMotherboardId () {
      if (OperatingSystem.IsMacOS ())
        return MacHardwareInfo.PlatformUuid;
      return MotherboardInfo.SerialNumber;
    }

    [SupportedOSPlatform ("windows")]
    private static string getWindowsCpuId () {
      try {
        using ManagementObjectSearcher mbs = new ManagementObjectSearcher ("Select * From Win32_processor");
        using ManagementObjectCollection mbsList = mbs.Get ();
        string id = string.Empty;
        foreach (ManagementObject mo in mbsList) {
          id = mo["ProcessorID"]?.ToString () ?? string.Empty;
        }
        return id;
      } catch (Exception) {
        return string.Empty;
      }
    }

    [SupportedOSPlatform ("windows")]
    private static string getWindowsDiskId () {
      try {
        using ManagementObject dsk = new ManagementObject (@"win32_logicaldisk.deviceid=""c:""");
        dsk.Get ();
        string id = dsk["VolumeSerialNumber"]?.ToString () ?? string.Empty;
        return id;
      } catch (Exception) {
        return string.Empty;
      }
    }

  }
}
