using System;
using System.Management;
using System.Runtime.Versioning;
using core.audiamus.sysmgmt;

/// <summary>
/// https://ourcodeworld.com/articles/read/314/how-to-retrieve-the-motherboard-information-with-c-sharp-in-winforms
/// </summary>
static public class MotherboardInfo {
  [SupportedOSPlatform ("windows")]
  private static ManagementObjectSearcher createBaseboardSearcher () =>
    new ManagementObjectSearcher ("root\\CIMV2", "SELECT * FROM Win32_BaseBoard");

  [SupportedOSPlatform ("windows")]
  private static ManagementObjectSearcher createMotherboardSearcher () =>
    new ManagementObjectSearcher ("root\\CIMV2", "SELECT * FROM Win32_MotherboardDevice");

  [SupportedOSPlatform ("windows")]
  private static string queryBaseboardString (string property) {
    try {
      using var searcher = createBaseboardSearcher ();
      foreach (ManagementObject queryObj in searcher.Get ()) {
        return queryObj[property]?.ToString ();
      }
      return string.Empty;
    } catch (Exception) {
      return string.Empty;
    }
  }

  [SupportedOSPlatform ("windows")]
  private static bool queryBaseboardBool (string property) {
    try {
      using var searcher = createBaseboardSearcher ();
      foreach (ManagementObject queryObj in searcher.Get ()) {
        return queryObj[property]?.ToString () == "True";
      }
      return false;
    } catch (Exception) {
      return false;
    }
  }

  [SupportedOSPlatform ("windows")]
  private static string queryMotherboardString (string property) {
    try {
      using var searcher = createMotherboardSearcher ();
      foreach (ManagementObject queryObj in searcher.Get ()) {
        return queryObj[property]?.ToString ();
      }
      return string.Empty;
    } catch (Exception) {
      return string.Empty;
    }
  }

  static public string Availability {
    get {
      if (!OperatingSystem.IsWindows ())
        return string.Empty;
      try {
        string raw = queryMotherboardString ("Availability");
        if (string.IsNullOrEmpty (raw))
          return string.Empty;
        return GetAvailability (int.Parse (raw));
      } catch (Exception) {
        return string.Empty;
      }
    }
  }

  static public bool HostingBoard =>
    OperatingSystem.IsWindows () && queryBaseboardBool ("HostingBoard");

  static public string InstallDate {
    get {
      if (!OperatingSystem.IsWindows ())
        return string.Empty;
      try {
        return convertToDateTime (queryBaseboardString ("InstallDate"));
      } catch (Exception) {
        return string.Empty;
      }
    }
  }

  static public string Manufacturer =>
    OperatingSystem.IsWindows () ? queryBaseboardString ("Manufacturer") : string.Empty;

  static public string Model =>
    OperatingSystem.IsWindows () ? queryBaseboardString ("Model") : string.Empty;

  static public string PartNumber =>
    OperatingSystem.IsWindows () ? queryBaseboardString ("PartNumber") : string.Empty;

  static public string PNPDeviceID =>
    OperatingSystem.IsWindows () ? queryMotherboardString ("PNPDeviceID") : string.Empty;

  static public string PrimaryBusType =>
    OperatingSystem.IsWindows () ? queryMotherboardString ("PrimaryBusType") : string.Empty;

  static public string Product =>
    OperatingSystem.IsWindows () ? queryBaseboardString ("Product") : string.Empty;

  static public bool Removable =>
    OperatingSystem.IsWindows () && queryBaseboardBool ("Removable");

  static public bool Replaceable =>
    OperatingSystem.IsWindows () && queryBaseboardBool ("Replaceable");

  static public string RevisionNumber =>
    OperatingSystem.IsWindows () ? queryBaseboardString ("RevisionNumber") : string.Empty;

  static public string SecondaryBusType =>
    OperatingSystem.IsWindows () ? queryBaseboardString ("SecondaryBusType") : string.Empty;

  static public string SerialNumber {
    get {
      if (OperatingSystem.IsMacOS ())
        return MacHardwareInfo.PlatformUuid;
      if (OperatingSystem.IsWindows ())
        return queryBaseboardString ("SerialNumber");
      return string.Empty;
    }
  }

  static public string Status =>
    OperatingSystem.IsWindows () ? queryBaseboardString ("Status") : string.Empty;

  static public string SystemName =>
    OperatingSystem.IsWindows () ? queryBaseboardString ("SystemName") : string.Empty;

  static public string Version =>
    OperatingSystem.IsWindows () ? queryBaseboardString ("Version") : string.Empty;

  private static string GetAvailability (int availability) {
    switch (availability) {
      case 1:
        return "Other";
      case 2:
        return "Unknown";
      case 3:
        return "Running or Full Power";
      case 4:
        return "Warning";
      case 5:
        return "In Test";
      case 6:
        return "Not Applicable";
      case 7:
        return "Power Off";
      case 8:
        return "Off Line";
      case 9:
        return "Off Duty";
      case 10:
        return "Degraded";
      case 11:
        return "Not Installed";
      case 12:
        return "Install Error";
      case 13:
        return "Power Save - Unknown";
      case 14:
        return "Power Save - Low Power Mode";
      case 15:
        return "Power Save - Standby";
      case 16:
        return "Power Cycle";
      case 17:
        return "Power Save - Warning";
      default:
        return "Unknown";
    }
  }

  private static string convertToDateTime (string unconvertedTime) {
    if (unconvertedTime is null)
      return null;
    string convertedTime = string.Empty;
    int year = int.Parse (unconvertedTime.Substring (0, 4));
    int month = int.Parse (unconvertedTime.Substring (4, 2));
    int date = int.Parse (unconvertedTime.Substring (6, 2));
    int hours = int.Parse (unconvertedTime.Substring (8, 2));
    int minutes = int.Parse (unconvertedTime.Substring (10, 2));
    int seconds = int.Parse (unconvertedTime.Substring (12, 2));
    string meridian = "AM";
    if (hours > 12) {
      hours -= 12;
      meridian = "PM";
    }
    convertedTime = date.ToString () + "/" + month.ToString () + "/" + year.ToString () + " " +
    hours.ToString () + ":" + minutes.ToString () + ":" + seconds.ToString () + " " + meridian;
    return convertedTime;
  }
}
