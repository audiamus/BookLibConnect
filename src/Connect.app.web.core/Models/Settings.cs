using System;
using core.audiamus.aux;
using core.audiamus.util;

namespace core.audiamus.connect.app.web {
  public enum EAlbumOutputFormat {
    None,
    M4aAlbum,
    Mp3Album,
    M4aSingle,
    Mp3Single
  }

  public class AlbumExportSettings : SettingsBase {
    private EAlbumOutputFormat _format = EAlbumOutputFormat.M4aAlbum;
    private string _outputDirectory;
    private bool _autoImportToMusicApp;

    public EAlbumOutputFormat Format {
      get => _format;
      set {
        _format = value;
        OnChange ();
      }
    }

    public string OutputDirectory {
      get => _outputDirectory;
      set {
        _outputDirectory = value;
        OnChange ();
      }
    }

    public bool AutoImportToMusicApp {
      get => _autoImportToMusicApp;
      set {
        _autoImportToMusicApp = value;
        OnChange ();
      }
    }
  }

  public class AppSettings {
    public uint? LogLevel { get; set; }
    public bool DbgOnlineUpdate { get; set; }
  }

  public class UserSettings : IUserSettings, IInitSettings {
    public UpdateSettings UpdateSettings { get; set; } = new UpdateSettings ();
    public DownloadSettings DownloadSettings { get; set; } = new DownloadSettings ();
    public ConfigSettings ConfigSettings { get; set; } = new ConfigSettings ();
    public ExportSettings ExportSettings { get; set; } = new ExportSettings ();
    public AlbumExportSettings AlbumSettings { get; set; } = new AlbumExportSettings ();

    public void Init () {
      AlbumSettings ??= new AlbumExportSettings ();
      DownloadSettings.ChangedSettings += onChangedSettings;
      ConfigSettings.ChangedSettings += onChangedSettings;
      ExportSettings.ChangedSettings += onChangedSettings;
      AlbumSettings.ChangedSettings += onChangedSettings;
    }

    private void onChangedSettings (object sender, EventArgs e) => this.Save ();
  }
}
