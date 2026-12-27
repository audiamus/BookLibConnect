using System;
using System.Collections.Generic;

namespace core.audiamus.connect.app.web.Models {
  public record AppStateDto (
    string AppTitle,
    string Version,
    string Platform,
    string DataDirectory,
    string LogDirectory,
    bool IsInitialized,
    bool IsBusy,
    string StatusMessage,
    bool NeedsSetup,
    bool IsRunningJob,
    bool FfmpegAvailable,
    SettingsDto Settings,
    ProfileSummaryDto ActiveProfile,
    List<ProfileSummaryDto> Profiles,
    bool EncryptConfiguration,
    ProgressSnapshotDto Progress,
    List<QueueItemDto> Queue,
    int SelectedBooksCount,
    int SelectedPartsCount,
    PendingPromptDto PendingPrompt
  );

  public record SettingsDto (
    bool AutoRefresh,
    bool AutoUpdateLibrary,
    bool AutoOpenDownloadDialog,
    bool MultiPartDownload,
    bool IncludeAdultProducts,
    bool HideUnavailableProducts,
    bool KeepEncryptedFiles,
    string DownloadQuality,
    string InitialSorting,
    string DownloadDirectory,
    string DefaultDownloadDirectory,
    bool? ExportToAax,
    string ExportDirectory,
    string DefaultExportDirectory,
    string AlbumOutputFormat,
    string AlbumOutputDirectory,
    bool AutoImportToMusicApp
  );

  public record UpdateSettingsRequest (
    bool? AutoRefresh,
    bool? AutoUpdateLibrary,
    bool? AutoOpenDownloadDialog,
    bool? MultiPartDownload,
    bool? IncludeAdultProducts,
    bool? HideUnavailableProducts,
    bool? KeepEncryptedFiles,
    string DownloadQuality,
    string InitialSorting,
    string DownloadDirectory,
    bool? ExportToAax,
    string ExportDirectory,
    string AlbumOutputFormat,
    string AlbumOutputDirectory,
    bool? AutoImportToMusicApp
  );

  public record ProfileSummaryDto (
    uint Id,
    string Region,
    string RegionLabel,
    string AccountId,
    string AccountName,
    string DeviceName,
    string Alias,
    bool IsActive
  );

  public record AuthUrlRequest (
    string Region,
    bool PreAmazon
  );

  public record AuthUrlResponse (
    string LoginUrl,
    List<string> ExistingAccountsInRegion
  );

  public record CompleteLoginRequest (
    string ResponseUrl,
    string Alias
  );

  public record CompleteLoginResponse (
    bool Success,
    string Result,
    string Message,
    ProfileSummaryDto Profile
  );

  public record SelectProfileRequest (
    uint Id
  );

  public record RenameProfileRequest (
    uint Id,
    string Alias
  );

  public record EncryptionToggleRequest (
    bool Encrypt
  );

  public record BookListItemDto (
    int Id,
    string Asin,
    string State,
    string StateLabel,
    string StateIcon,
    bool MultiState,
    string Title,
    string Author,
    string Duration,
    int? DurationSeconds,
    int? Year,
    string Narrator,
    string Series,
    bool? Adult,
    string Genre,
    int? Parts,
    string PurchaseDate,
    bool Selectable,
    bool SelectedForDownload,
    bool HasCover
  );

  public record BookDetailDto (
    int Id,
    string Asin,
    string State,
    string StateLabel,
    string Title,
    string Authors,
    string Duration,
    bool? Unabridged,
    string Language,
    string ReleaseDate,
    string Narrators,
    string Publisher,
    string Series,
    bool? AdultProduct,
    string Genres,
    string AverageRating,
    string DeliveryType,
    int? Parts,
    string FileSize,
    string SampleRate,
    string BitRate,
    string PurchaseDate,
    string Summary,
    bool HasCover,
    bool CanConvertAlbum,
    string AlbumOutputPath
  );

  public record QueueItemDto (
    int ConversionId,
    int BookId,
    string Asin,
    string State,
    string StateLabel,
    string StateIcon,
    string Title,
    string Author,
    string FileSize,
    string Duration,
    int? Year,
    string Narrator,
    string SampleRate,
    string BitRate,
    string PurchaseDate
  );

  public record QueueSelectionRequest (
    List<int> BookIds
  );

  public record QueueRunRequest (
    List<int> ConversionIds
  );

  public record ResyncRequest (
    bool FullResync
  );

  public record ProgressSnapshotDto (
    bool IsRunning,
    int DownloadPercent,
    int DecryptPercent,
    int ExportPercent,
    int CompletedItems,
    int TotalItems
  );

  public record PickFolderRequest (
    string InitialPath,
    string Prompt
  );

  public record RevealPathRequest (
    string Path
  );

  public record OpenUrlRequest (
    string Url
  );

  public record PendingPromptDto (
    string Id,
    string Kind,
    string Title,
    string Message
  );

  public record PromptResponseRequest (
    string Choice // "yes", "no", "cancel"
  );
}
