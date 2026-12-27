using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using core.audiamus.aux;
using core.audiamus.aux.ex;
using core.audiamus.booksdb;
using core.audiamus.booksdb.ex;
using core.audiamus.common;
using core.audiamus.connect.ex;
using core.audiamus.util;
using core.audiamus.connect.app.web.Models;
using static core.audiamus.aux.Logging;

namespace core.audiamus.connect.app.web.Services {
  internal sealed class WebConversionContext : ICancellation {
    public IProgress<ProgressMessage> Progress { get; }
    public CancellationToken CancellationToken { get; }

    public WebConversionContext (IProgress<ProgressMessage> progress, CancellationToken token) {
      Progress = progress;
      CancellationToken = token;
    }

    public void Init (int nItems) {
      Progress?.Report (new (nItems, null, null, null));
    }
  }

  internal sealed class SyncProgress<T> : IProgress<T> {
    private readonly Action<T> _handler;

    public SyncProgress (Action<T> handler) => _handler = handler;

    public void Report (T value) => _handler (value);
  }

  public sealed class BookLibCoordinator : IDisposable {
    private static readonly IReadOnlyDictionary<ERegion, string> _regionLabels = new Dictionary<ERegion, string> {
      { ERegion.fr, "France (audible.fr)" },
      { ERegion.us, "États-Unis (audible.com)" },
      { ERegion.uk, "Royaume-Uni (audible.co.uk)" },
      { ERegion.de, "Allemagne (audible.de)" },
      { ERegion.ca, "Canada (audible.ca)" },
      { ERegion.it, "Italie (audible.it)" },
      { ERegion.es, "Espagne (audible.es)" },
      { ERegion.au, "Australie (audible.com.au)" },
      { ERegion.@in, "Inde (audible.in)" },
      { ERegion.jp, "Japon (audible.co.jp)" },
      { ERegion.br, "Brésil (audible.com.br)" },
    };

    private static readonly IReadOnlyDictionary<EConversionState, (string Icon, string Label)> _stateMeta =
      new Dictionary<EConversionState, (string, string)> {
        { EConversionState.unknown, ("globeFailed.png", "Indisponible / retiré de la bibliothèque") },
        { EConversionState.remote, ("globe.png", "Disponible en ligne (Audible)") },
        { EConversionState.download, ("globeDown.png", "Sélectionné pour téléchargement") },
        { EConversionState.license_granted, ("license.png", "Licence accordée") },
        { EConversionState.license_denied, ("licenseDenied.png", "Licence refusée") },
        { EConversionState.downloading, ("down.png", "Téléchargement en cours") },
        { EConversionState.download_error, ("downBroken.png", "Erreur de téléchargement") },
        { EConversionState.local_locked, ("locked.png", "Téléchargé (.aaxc chiffré)") },
        { EConversionState.unlocking, ("unlocking.png", "Déchiffrement en cours") },
        { EConversionState.unlocking_failed, ("unlockingFailed.png", "Échec du déchiffrement") },
        { EConversionState.local_unlocked, ("unlocked.png", "Déchiffré (.m4b)") },
        { EConversionState.exported, ("checkMauve.png", "Exporté (.aax)") },
        { EConversionState.converting, ("right.png", "Export / conversion en cours") },
        { EConversionState.converted, ("check.png", "Converti") },
        { EConversionState.converted_unknown, ("checkGrey.png", "Converti (fichier déplacé)") },
        { EConversionState.conversion_error, ("rightFailed.png", "Erreur d'export / conversion") },
      };

    private readonly SseHub _sseHub;
    private readonly AudioAlbumConverter _albumConverter = new ();
    private readonly SemaphoreSlim _initLock = new (1, 1);
    private readonly object _stateLock = new ();
    private readonly object _progressLock = new ();
    private readonly HashSet<Component> _componentsForUpdate = new ();

    private AppSettings _appSettings;
    private UserSettings _userSettings;
    private AudibleClient _audibleClient;
    private IAudibleApi _api;
    private AaxExporter _exporter;
    private IProfileAliasKey _currentProfile;

    private List<Book> _allBooks = new ();
    private List<Conversion> _allConversions = new ();
    private readonly List<Book> _selectedBooksForDownload = new ();
    private readonly List<ProfileSummaryDto> _cachedProfiles = new ();

    private bool _initialized;
    private bool _isBusy;
    private bool _libUpdated;
    private bool _fileCheckStarted;
    private string _statusMessage = "Initialisation…";

    private CancellationTokenSource _jobCts;
    private bool _isRunningJob;

    // Progress accumulators mirroring ProgressProcessor1 & ProgressProcessor2
    private int _maxConvert;
    private int _accuConvert;
    private int _maxDecrypt;
    private int _accuDecrypt;
    private int _maxDnld = 1000;
    private int _accuDnld;
    private int _totalItems;
    private int _completedItems;

    // Interactive prompt bridge (for CheckUpdateFilesAndState)
    private PendingPromptDto _pendingPrompt;
    private TaskCompletionSource<bool?> _pendingPromptTcs;

    public BookLibCoordinator (SseHub sseHub) {
      _sseHub = sseHub;
    }

    public async Task InitializeAsync (CancellationToken cancellationToken = default) {
      await _initLock.WaitAsync (cancellationToken);
      try {
        if (_initialized)
          return;

        setStatus ("Initialisation de la base de données…", busy: true);

        _appSettings = SettingsManager.GetAppSettings<AppSettings> (optional: true);
        _userSettings = SettingsManager.GetUserSettings<UserSettings> ();

        _ = LogTmpFileMaintenance.Instance.CleanupAsync ();

        _audibleClient = new AudibleClient (_userSettings.ConfigSettings, _userSettings.DownloadSettings) {
          WeakConfigEncryptionCallback = onWeakConfigEncryption
        };

        _exporter = new AaxExporter (_userSettings.ExportSettings, _userSettings.DownloadSettings);

        await BookDbContextLazyLoad.StartupAsync ();
        _exporter.BookLibrary = _audibleClient.BookLibraryExcerpt;
        _albumConverter.BookLibrary = _audibleClient.BookLibraryExcerpt;

        setStatus ("Chargement des profils Audible…", busy: true);
        await refreshProfileListAsync ();

        _currentProfile = await _audibleClient.ConfigFromFileAsync (
          _userSettings.DownloadSettings?.Profile,
          autoAccountAliasCallback
        );

        if (_currentProfile is not null) {
          _userSettings.DownloadSettings.Profile = new ProfileAliasKey (_currentProfile);
          _userSettings.Save ();
          await initLibraryAsync (forceSync: false);
        }

        await refreshProfileListAsync ();
        _initialized = true;
        setStatus ("Prêt", busy: false);
      } catch (Exception exc) {
        Log (1, this, () => exc.Summary ());
        _initialized = true;
        setStatus ($"Erreur d'initialisation : {exc.Message}", busy: false);
        _sseHub.Publish ("toast", new { level = "error", message = $"Erreur au démarrage : {exc.Message}" });
      } finally {
        _initLock.Release ();
      }
    }

    public AppStateDto GetState () {
      lock (_stateLock) {
        var queue = buildQueueItemsLocked ();
        int selectedBooksCount = _selectedBooksForDownload.Count;
        int selectedPartsCount = _selectedBooksForDownload.Sum (b =>
          _userSettings?.DownloadSettings?.MultiPartDownload == true && b.Components.Count > 0 ? b.Components.Count : 1);

        var activeProfile = _cachedProfiles.FirstOrDefault (p => p.IsActive);

        bool needsSetup = _cachedProfiles.Count == 0
          || string.IsNullOrWhiteSpace (_userSettings?.DownloadSettings?.DownloadDirectory)
          || !_userSettings.ExportSettings.ExportToAax.HasValue
          || (_userSettings.ExportSettings.ExportToAax.Value && string.IsNullOrWhiteSpace (_userSettings.ExportSettings.ExportDirectory));

        return new AppStateDto (
          AppTitle: ApplEnv.AssemblyTitle,
          Version: ApplEnv.AssemblyVersion?.ToString (3) ?? "0.14.1",
          Platform: $"{RuntimeInformation.OSDescription} ({RuntimeInformation.ProcessArchitecture})",
          DataDirectory: ApplEnv.LocalApplDirectory,
          LogDirectory: ApplEnv.LogDirectory,
          IsInitialized: _initialized,
          IsBusy: _isBusy,
          StatusMessage: _statusMessage,
          NeedsSetup: needsSetup,
          IsRunningJob: _isRunningJob,
          FfmpegAvailable: _albumConverter.IsAvailable,
          Settings: buildSettingsDtoLocked (),
          ActiveProfile: activeProfile,
          Profiles: _cachedProfiles.ToList (),
          EncryptConfiguration: _userSettings?.ConfigSettings?.EncryptConfiguration ?? true,
          Progress: getProgressSnapshot (),
          Queue: queue,
          SelectedBooksCount: selectedBooksCount,
          SelectedPartsCount: selectedPartsCount,
          PendingPrompt: _pendingPrompt
        );
      }
    }

    public List<BookListItemDto> GetLibraryBooks (bool triggerFileCheck = true) {
      if (triggerFileCheck && !_fileCheckStarted && _api is not null) {
        _fileCheckStarted = true;
        _ = Task.Run (runFileStateCheckAsync);
      }

      lock (_stateLock) {
        if (_allBooks.Count == 0 && _api is not null) {
          loadBooksFromDbLocked ();
        }

        var settings = _userSettings.DownloadSettings;
        IEnumerable<Book> books = _allBooks;

        if (!settings.IncludeAdultProducts)
          books = books.Where (b => !(b.AdultProduct ?? false));

        if (settings.HideUnavailableProducts)
          books = books.Where (b => b.ApplicableState (settings.MultiPartDownload) != EConversionState.unknown);

        books = settings.InitialSorting switch {
          EInitialSorting.state_date => books
            .OrderBy (b => b.ApplicableState (settings.MultiPartDownload))
            .ThenByDescending (b => b.PurchaseDate),
          EInitialSorting.date => books
            .OrderByDescending (b => b.PurchaseDate),
          EInitialSorting.author_title => books
            .OrderBy (b => b.Author)
            .ThenBy (b => b.Title),
          EInitialSorting.author_date => books
            .OrderBy (b => b.Author)
            .ThenByDescending (b => b.PurchaseDate),
          EInitialSorting.title_author => books
            .OrderBy (b => b.Title)
            .ThenBy (b => b.Author),
          _ => books.OrderBy (b => b.ApplicableState (settings.MultiPartDownload))
        };

        var selectedIds = new HashSet<int> (_selectedBooksForDownload.Select (b => b.Id));
        var result = new List<BookListItemDto> ();

        foreach (var book in books) {
          var (state, multiState) = getBookDisplayState (book, settings.MultiPartDownload);
          var (icon, label) = getStateMeta (state);
          int? year = book.ReleaseDate?.Date.Year;
          if (year == 2200)
            year = null;

          bool selectable = book.ApplicableState (settings.MultiPartDownload) > EConversionState.unknown;

          result.Add (new BookListItemDto (
            Id: book.Id,
            Asin: book.Asin,
            State: state.ToString (),
            StateLabel: label,
            StateIcon: icon,
            MultiState: multiState,
            Title: book.Title,
            Author: book.Author,
            Duration: formatDuration (book.RunTimeLengthSeconds),
            DurationSeconds: book.RunTimeLengthSeconds,
            Year: year,
            Narrator: book.Narrator,
            Series: book.Series.FirstOrDefault ()?.ToString (),
            Adult: book.AdultProduct,
            Genre: book.Ladders.FirstOrDefault ()?.ToString (),
            Parts: book.Components.Count > 0 ? book.Components.Count : null,
            PurchaseDate: book.PurchaseDate?.ToString ("yyyy-MM-dd"),
            Selectable: selectable,
            SelectedForDownload: selectedIds.Contains (book.Id),
            HasCover: !string.IsNullOrWhiteSpace (book.CoverImageFile) && File.Exists (book.CoverImageFile)
          ));
        }

        return result;
      }
    }

    public BookDetailDto GetBookDetail (int bookId) {
      lock (_stateLock) {
        var book = _allBooks.FirstOrDefault (b => b.Id == bookId);
        if (book is null)
          return null;

        var settings = _userSettings.DownloadSettings;
        var (state, _) = getBookDisplayState (book, settings.MultiPartDownload);
        var (_, stateLabel) = getStateMeta (state);

        long? sizeBytes = book.FileSizeBytes;
        if (!sizeBytes.HasValue) {
          long? sum = book.Components?.Select (c => c.FileSizeBytes).Sum ();
          if (sum.HasValue && sum.Value > 0)
            sizeBytes = sum;
        }

        var maxQuality = book.Codecs?.MaxQuality ();
        int? sampleRate = maxQuality?.SampleRate ?? book.SampleRate;
        int? bitRate = maxQuality?.BitRate ?? book.BitRate;

        bool hasM4b = _albumConverter.IsAvailable && (
          (_albumConverter.ResolveM4bFile (book.Conversion, settings.DownloadDirectory) is not null) ||
          (settings.MultiPartDownload && book.Components.Count > 0 &&
           book.Components.All (c => _albumConverter.ResolveM4bFile (c.Conversion, settings.DownloadDirectory) is not null))
        );
        string albumPath = _albumConverter.ResolveExistingAlbumPath (book, _userSettings.DownloadSettings, _userSettings.AlbumSettings);

        return new BookDetailDto (
          Id: book.Id,
          Asin: book.Asin,
          State: state.ToString (),
          StateLabel: stateLabel,
          Title: book.Title,
          Authors: book.MultiAuthors,
          Duration: formatDuration (book.RunTimeLengthSeconds),
          Unabridged: book.Unabridged,
          Language: book.Language,
          ReleaseDate: book.ReleaseDate?.ToString ("yyyy-MM-dd"),
          Narrators: book.MultiNarrators,
          Publisher: book.PublisherName,
          Series: book.Series.Select (s => s.ToString ()).Combine (true),
          AdultProduct: book.AdultProduct,
          Genres: book.Ladders.Select (l => l.ToString ()).Combine (true),
          AverageRating: book.AverageRating.HasValue ? book.AverageRating.Value.ToString ("f1") : null,
          DeliveryType: book.DeliveryType?.ToString (),
          Parts: book.Components.Count > 0 ? book.Components.Count : null,
          FileSize: formatFileSize (sizeBytes),
          SampleRate: sampleRate.HasValue ? $"{sampleRate.Value} Hz" : null,
          BitRate: bitRate.HasValue ? $"{bitRate.Value} kb/s" : null,
          PurchaseDate: book.PurchaseDate?.ToString ("yyyy-MM-dd"),
          Summary: book.PublisherSummary?.FormatLineBreaks (),
          HasCover: !string.IsNullOrWhiteSpace (book.CoverImageFile) && File.Exists (book.CoverImageFile),
          CanConvertAlbum: hasM4b,
          AlbumOutputPath: albumPath
        );
      }
    }

    public (string FilePath, string ContentType)? GetCoverFile (string asin) {
      if (string.IsNullOrWhiteSpace (asin))
        return null;

      lock (_stateLock) {
        var book = _allBooks.FirstOrDefault (b => string.Equals (b.Asin, asin, StringComparison.OrdinalIgnoreCase));
        if (book is null || string.IsNullOrWhiteSpace (book.CoverImageFile) || !File.Exists (book.CoverImageFile))
          return null;

        string ext = Path.GetExtension (book.CoverImageFile).ToLowerInvariant ();
        string contentType = ext switch {
          ".jpg" or ".jpeg" => "image/jpeg",
          ".png" => "image/png",
          ".gif" => "image/gif",
          ".bmp" => "image/bmp",
          ".tif" or ".tiff" => "image/tiff",
          ".webp" => "image/webp",
          _ => "application/octet-stream"
        };
        return (book.CoverImageFile, contentType);
      }
    }

    public async Task<AppStateDto> UpdateSettingsAsync (UpdateSettingsRequest req) {
      bool triggerRefresh = false;
      bool triggerLibInit = false;

      lock (_stateLock) {
        var ds = _userSettings.DownloadSettings;
        var es = _userSettings.ExportSettings;

        if (req.AutoRefresh.HasValue) {
          bool wasOff = !ds.AutoRefresh;
          ds.AutoRefresh = req.AutoRefresh.Value;
          if (wasOff && ds.AutoRefresh)
            triggerRefresh = true;
        }
        if (req.AutoUpdateLibrary.HasValue) {
          bool wasOff = !ds.AutoUpdateLibrary;
          ds.AutoUpdateLibrary = req.AutoUpdateLibrary.Value;
          if (wasOff && ds.AutoUpdateLibrary)
            triggerLibInit = true;
        }
        if (req.AutoOpenDownloadDialog.HasValue)
          ds.AutoOpenDownloadDialog = req.AutoOpenDownloadDialog.Value;
        if (req.MultiPartDownload.HasValue)
          ds.MultiPartDownload = req.MultiPartDownload.Value;
        if (req.IncludeAdultProducts.HasValue) {
          ds.IncludeAdultProducts = req.IncludeAdultProducts.Value;
          if (!ds.IncludeAdultProducts)
            _selectedBooksForDownload.RemoveAll (b => b.AdultProduct ?? false);
        }
        if (req.HideUnavailableProducts.HasValue)
          ds.HideUnavailableProducts = req.HideUnavailableProducts.Value;
        if (req.KeepEncryptedFiles.HasValue)
          ds.KeepEncryptedFiles = req.KeepEncryptedFiles.Value;

        if (!string.IsNullOrWhiteSpace (req.DownloadQuality) &&
            Enum.TryParse<EDownloadQualityReducedChoices> (req.DownloadQuality, true, out var q)) {
          ds.DownloadQuality = q.ToFullChoices ();
        }

        if (!string.IsNullOrWhiteSpace (req.InitialSorting) &&
            Enum.TryParse<EInitialSorting> (req.InitialSorting, true, out var sort)) {
          ds.InitialSorting = sort;
        }

        if (req.DownloadDirectory is not null) {
          string dir = req.DownloadDirectory.Trim ();
          if (!string.IsNullOrWhiteSpace (dir)) {
            Directory.CreateDirectory (dir);
            ds.DownloadDirectory = dir;
          }
        }

        if (req.ExportToAax.HasValue)
          es.ExportToAax = req.ExportToAax.Value;

        if (req.ExportDirectory is not null) {
          string dir = req.ExportDirectory.Trim ();
          if (!string.IsNullOrWhiteSpace (dir)) {
            Directory.CreateDirectory (dir);
            es.ExportDirectory = dir;
          }
        }

        var als = _userSettings.AlbumSettings;
        if (!string.IsNullOrWhiteSpace (req.AlbumOutputFormat) &&
            Enum.TryParse<EAlbumOutputFormat> (req.AlbumOutputFormat, true, out var albumFmt)) {
          als.Format = albumFmt;
        }
        if (req.AlbumOutputDirectory is not null) {
          string dir = req.AlbumOutputDirectory.Trim ();
          if (string.IsNullOrWhiteSpace (dir)) {
            als.OutputDirectory = null;
          } else {
            Directory.CreateDirectory (dir);
            als.OutputDirectory = dir;
          }
        }
        if (req.AutoImportToMusicApp.HasValue)
          als.AutoImportToMusicApp = req.AutoImportToMusicApp.Value;

        ds.OnChange ();
        _userSettings.Save ();
      }

      if (triggerRefresh && _api is not null) {
        setStatus ("Rafraîchissement du jeton Audible…", busy: true);
        try {
          await _api.RefreshTokenAsyncFunc ();
        } finally {
          setStatus ("Prêt", busy: false);
        }
      }

      if (triggerLibInit && _currentProfile is not null && !_libUpdated) {
        await initLibraryAsync (forceSync: false);
      }

      var state = GetState ();
      _sseHub.Publish ("state", state);
      return state;
    }

    public AuthUrlResponse BuildAuthUrl (AuthUrlRequest req) {
      if (!Enum.TryParse<ERegion> (req.Region, true, out var region))
        throw new ArgumentException ($"Région Audible invalide : {req.Region}");

      bool allowPreAmazon = region == ERegion.de || region == ERegion.uk || region == ERegion.us;
      bool preAmazon = allowPreAmazon && req.PreAmazon;

      List<string> existingNames;
      lock (_stateLock) {
        existingNames = _cachedProfiles
          .Where (p => string.Equals (p.Region, region.ToString (), StringComparison.OrdinalIgnoreCase))
          .Select (p => p.AccountName)
          .Where (n => !string.IsNullOrWhiteSpace (n))
          .ToList ();
      }

      Uri uri = _audibleClient.ConfigBuildNewLoginUri (region, preAmazon);
      return new AuthUrlResponse (uri.ToString (), existingNames);
    }

    public async Task<CompleteLoginResponse> CompleteLoginAsync (CompleteLoginRequest req) {
      if (string.IsNullOrWhiteSpace (req.ResponseUrl) ||
          !Uri.TryCreate (req.ResponseUrl.Trim (), UriKind.Absolute, out var responseUri)) {
        return new CompleteLoginResponse (false, EAuthorizeResult.invalidUrl.ToString (),
          "L'URL collée n'est pas valide. Copiez l'URL complète de la barre d'adresse après la connexion Amazon.", null);
      }

      string requestedAlias = req.Alias?.Trim ();
      setStatus ("Enregistrement de l'appareil auprès d'Audible…", busy: true);

      try {
        var callbacks = new Callbacks {
          DeregisterDeviceConfirmCallback = _ => false,
          GetAccountAliasFunc = ctxt => assignAccountAlias (ctxt, requestedAlias)
        };

        var result = await _audibleClient.ConfigParseExternalLoginResponseAsync (responseUri, callbacks);
        var key = result.NewProfileKey;

        string message = result.Result switch {
          EAuthorizeResult.succ =>
            $"Profil enregistré avec succès : région {key?.Region}, compte {key?.AccountName}, appareil « {key?.DeviceName} ».",
          EAuthorizeResult.deregistrationFailed =>
            $"Profil enregistré ({key?.Region}, {key?.AccountName}, appareil « {key?.DeviceName} »). Remarque : l'ancien appareil « {result.PrevDeviceName} » reste éventuellement enregistré sur Amazon.",
          EAuthorizeResult.authorizationFailed =>
            "L'autorisation a échoué. Vérifiez que vous avez bien collé l'URL finale obtenue après connexion.",
          EAuthorizeResult.registrationFailed =>
            "L'enregistrement de l'appareil a échoué auprès des serveurs Audible/Amazon.",
          _ => $"Résultat inattendu : {result.Result}"
        };

        bool ok = result.Result >= EAuthorizeResult.succ && key is not null;
        if (!ok) {
          setStatus ("Prêt", busy: false);
          return new CompleteLoginResponse (false, result.Result.ToString (), message, null);
        }

        if (!string.IsNullOrWhiteSpace (requestedAlias) && requestedAlias.Length >= 3) {
          await _audibleClient.GetProfileAliasAsync (key, ctxt => assignAccountAlias (ctxt, requestedAlias), false);
        }

        await _audibleClient.ChangeProfileAsync (key, aliasChanged: false);
        _currentProfile = _audibleClient.ProfileAliasKey;
        if (_currentProfile is not null) {
          _userSettings.DownloadSettings.Profile = new ProfileAliasKey (_currentProfile);
          _userSettings.Save ();
        }

        _libUpdated = false;
        _fileCheckStarted = false;
        await initLibraryAsync (forceSync: false);
        await refreshProfileListAsync ();

        ProfileSummaryDto created;
        lock (_stateLock) {
          created = _cachedProfiles.FirstOrDefault (p => p.Id == key.Id);
        }

        setStatus ("Prêt", busy: false);
        _sseHub.Publish ("libraryUpdated", new { });
        return new CompleteLoginResponse (true, result.Result.ToString (), message, created);
      } catch (Exception exc) {
        Log (1, this, () => exc.Summary ());
        setStatus ("Prêt", busy: false);
        return new CompleteLoginResponse (false, "error", $"Erreur lors de l'enregistrement : {exc.Message}", null);
      }
    }

    public async Task<AppStateDto> SelectProfileAsync (uint id) {
      if (_isRunningJob)
        throw new InvalidOperationException ("Impossible de changer de profil pendant un téléchargement en cours.");

      var profiles = (await _audibleClient.GetProfilesAsync ())?.ToList ();
      var target = profiles?.FirstOrDefault (p => p.Id == id);
      if (target is null)
        throw new KeyNotFoundException ($"Profil {id} introuvable.");

      setStatus ("Changement de profil Audible…", busy: true);
      try {
        await _audibleClient.ChangeProfileAsync (target, aliasChanged: false);
        _currentProfile = _audibleClient.ProfileAliasKey;

        lock (_stateLock) {
          _selectedBooksForDownload.Clear ();
          _allBooks.Clear ();
          _allConversions.Clear ();
        }

        _libUpdated = false;
        _fileCheckStarted = false;

        if (_currentProfile is not null) {
          _userSettings.DownloadSettings.Profile = new ProfileAliasKey (_currentProfile);
          _userSettings.Save ();
          await initLibraryAsync (forceSync: false);
        }

        await refreshProfileListAsync ();
      } finally {
        setStatus ("Prêt", busy: false);
      }

      _sseHub.Publish ("libraryUpdated", new { });
      return GetState ();
    }

    public async Task<AppStateDto> RenameProfileAsync (uint id, string newAlias) {
      string alias = newAlias?.Trim ();
      if (string.IsNullOrWhiteSpace (alias) || alias.Length < 3)
        throw new ArgumentException ("L'alias doit contenir au moins 3 caractères.");

      var profiles = (await _audibleClient.GetProfilesAsync ())?.ToList ();
      var target = profiles?.FirstOrDefault (p => p.Id == id);
      if (target is null)
        throw new KeyNotFoundException ($"Profil {id} introuvable.");

      string rejection = null;
      await _audibleClient.GetProfileAliasAsync (target, ctxt => {
        uint crc = alias.Checksum32 ();
        bool sameAsCurrent = !string.IsNullOrWhiteSpace (ctxt.Alias) && string.Equals (alias, ctxt.Alias, StringComparison.Ordinal);
        if (!sameAsCurrent && (ctxt.Hashes?.Contains (crc) ?? false)) {
          rejection = "Cet alias est déjà utilisé par un autre compte.";
          return false;
        }
        ctxt.Alias = alias;
        return true;
      }, newAlias: true);

      if (rejection is not null)
        throw new ArgumentException (rejection);

      if (_audibleClient.ProfileKey?.Matches (target) ?? false) {
        await _audibleClient.ChangeProfileAsync (target, aliasChanged: true);
        _currentProfile = _audibleClient.ProfileAliasKey;
        if (_currentProfile is not null) {
          _userSettings.DownloadSettings.Profile = new ProfileAliasKey (_currentProfile);
          _userSettings.Save ();
        }
      }

      await refreshProfileListAsync ();
      var state = GetState ();
      _sseHub.Publish ("state", state);
      return state;
    }

    public async Task<(bool Success, string Message, AppStateDto State)> RemoveProfileAsync (uint id) {
      if (_isRunningJob)
        throw new InvalidOperationException ("Impossible de supprimer un profil pendant un téléchargement en cours.");

      var profiles = (await _audibleClient.GetProfilesAsync ())?.ToList ();
      var target = profiles?.FirstOrDefault (p => p.Id == id);
      if (target is null)
        throw new KeyNotFoundException ($"Profil {id} introuvable.");

      var result = await _audibleClient.RemoveProfileAsync (target);
      bool ok = result >= EAuthorizeResult.succ;
      string msg = ok
        ? $"Le profil « {target.DeviceName} » ({target.Region}) a été retiré."
        : "Impossible de supprimer ce profil.";

      if (ok) {
        bool wasActive = _audibleClient.ProfileKey is null || _audibleClient.ProfileKey.Matches (target);
        if (wasActive) {
          _currentProfile = null;
          _api = null;
          _userSettings.DownloadSettings.Profile = null;
          _userSettings.Save ();
          lock (_stateLock) {
            _selectedBooksForDownload.Clear ();
            _allBooks.Clear ();
            _allConversions.Clear ();
          }
        }
        await refreshProfileListAsync ();
      }

      var state = GetState ();
      _sseHub.Publish ("state", state);
      _sseHub.Publish ("libraryUpdated", new { });
      return (ok, msg, state);
    }

    public AppStateDto SetEncryption (bool encrypt) {
      _userSettings.ConfigSettings.EncryptConfiguration = encrypt;
      _userSettings.Save ();
      var state = GetState ();
      _sseHub.Publish ("state", state);
      return state;
    }

    public async Task<List<BookListItemDto>> ResyncLibraryAsync (bool fullResync) {
      if (_api is null)
        throw new InvalidOperationException ("Aucun profil Audible actif.");
      if (_isRunningJob)
        throw new InvalidOperationException ("Impossible de resynchroniser pendant un téléchargement.");

      setStatus (fullResync ? "Resynchronisation complète de la bibliothèque…" : "Mise à jour de la bibliothèque…", busy: true);
      try {
        await _api.GetLibraryAsync (fullResync);
        setStatus ("Téléchargement des pochettes…", busy: true);
        await _api.DownloadCoverImagesAsync ();

        lock (_stateLock) {
          loadBooksFromDbLocked ();
        }
        _libUpdated = true;
      } finally {
        setStatus ("Prêt", busy: false);
      }

      _sseHub.Publish ("libraryUpdated", new { });
      return GetLibraryBooks (triggerFileCheck: false);
    }

    public AppStateDto AddBooksToQueue (IEnumerable<int> bookIds) {
      List<Component> componentsToUpdate = new ();

      lock (_stateLock) {
        var existingIds = new HashSet<int> (_selectedBooksForDownload.Select (b => b.Id));
        foreach (int id in bookIds ?? Array.Empty<int> ()) {
          if (existingIds.Contains (id))
            continue;
          var book = _allBooks.FirstOrDefault (b => b.Id == id);
          if (book is null)
            continue;
          if (book.ApplicableState (_userSettings.DownloadSettings.MultiPartDownload) <= EConversionState.unknown)
            continue;

          setStateForDownload (book);
          _selectedBooksForDownload.Add (book);
          existingIds.Add (id);

          if (_userSettings.DownloadSettings.MultiPartDownload && book.Components.Count > 0) {
            foreach (var comp in book.Components) {
              if (comp.RunTimeLengthSeconds is null && _componentsForUpdate.Add (comp))
                componentsToUpdate.Add (comp);
            }
          }
        }
      }

      if (componentsToUpdate.Count > 0 && _api is not null) {
        _ = Task.Run (async () => {
          try {
            await _api.UpdateMetaInfo (componentsToUpdate, updated => {
              lock (_stateLock) {
                foreach (var c in updated)
                  _componentsForUpdate.Remove (c);
              }
              _sseHub.Publish ("state", GetState ());
            });
          } catch (Exception exc) {
            Log (1, this, () => exc.Summary ());
          }
        });
      }

      var state = GetState ();
      _sseHub.Publish ("state", state);
      _sseHub.Publish ("libraryUpdated", new { });
      return state;
    }

    public AppStateDto RemoveBooksFromQueue (IEnumerable<int> bookIds) {
      var idSet = new HashSet<int> (bookIds ?? Array.Empty<int> ());
      lock (_stateLock) {
        var toRemove = _selectedBooksForDownload.Where (b => idSet.Contains (b.Id)).ToList ();
        foreach (var book in toRemove) {
          resetStateForDownload (book);
          _selectedBooksForDownload.Remove (book);
        }
      }

      var state = GetState ();
      _sseHub.Publish ("state", state);
      _sseHub.Publish ("libraryUpdated", new { });
      return state;
    }

    public AppStateDto ClearQueue () {
      lock (_stateLock) {
        foreach (var book in _selectedBooksForDownload)
          resetStateForDownload (book);
        _selectedBooksForDownload.Clear ();
      }

      var state = GetState ();
      _sseHub.Publish ("state", state);
      _sseHub.Publish ("libraryUpdated", new { });
      return state;
    }

    public Task StartDownloadJobAsync (IEnumerable<int> conversionIds = null) {
      if (_api is null)
        throw new InvalidOperationException ("Aucun profil Audible actif.");

      string downloadDir = _userSettings.DownloadSettings.DownloadDirectory;
      if (string.IsNullOrWhiteSpace (downloadDir))
        throw new InvalidOperationException ("Veuillez d'abord configurer le dossier de téléchargement.");
      Directory.CreateDirectory (downloadDir);

      bool exportEnabled = _userSettings.ExportSettings.ExportToAax ?? false;
      if (exportEnabled) {
        string exportDir = _userSettings.ExportSettings.ExportDirectory;
        if (string.IsNullOrWhiteSpace (exportDir))
          throw new InvalidOperationException ("Veuillez configurer le dossier d'export .aax.");
        Directory.CreateDirectory (exportDir);
      }

      List<Conversion> conversionsToRun;
      lock (_stateLock) {
        if (_isRunningJob)
          throw new InvalidOperationException ("Un téléchargement est déjà en cours.");

        var allQueued = getQueuedConversionsLocked ();
        if (conversionIds is not null) {
          var filter = new HashSet<int> (conversionIds);
          if (filter.Count > 0) {
            var selectedBooks = allQueued
              .Where (c => filter.Contains (c.Id))
              .Select (c => c.ParentBook)
              .Distinct ()
              .ToList ();
            conversionsToRun = expandConversionsForBooks (selectedBooks, _userSettings.DownloadSettings.MultiPartDownload);
          } else {
            conversionsToRun = allQueued;
          }
        } else {
          conversionsToRun = allQueued;
        }

        if (conversionsToRun.Count == 0)
          throw new InvalidOperationException ("Aucun livre sélectionné dans la file de téléchargement.");

        _isRunningJob = true;
        _jobCts = new CancellationTokenSource ();
      }

      resetProgress (conversionsToRun.Count);
      setStatus ($"Téléchargement et déchiffrement ({conversionsToRun.Count} élément(s))…", busy: true);
      _sseHub.Publish ("state", GetState ());

      _ = Task.Run (async () => {
        try {
          var convertProgress = new SyncProgress<ProgressMessage> (onConvertProgress);
          var dlDecrProgress = new SyncProgress<ProgressMessage> (onDownloadDecryptProgress);

          bool albumEnabled = (_userSettings.AlbumSettings?.Format ?? EAlbumOutputFormat.None) != EAlbumOutputFormat.None;
          int convertStages = Math.Max (1, (exportEnabled ? 1 : 0) + (albumEnabled ? 1 : 0));

          var context = new WebConversionContext (convertProgress, _jobCts.Token);
          context.Init (conversionsToRun.Count * convertStages);

          using var job = new DownloadDecryptJob<WebConversionContext> (
            _api,
            _userSettings.DownloadSettings,
            onConversionStateChanged
          );

          await job.DownloadDecryptAndConvertAsync (
            conversionsToRun,
            dlDecrProgress,
            context,
            convertAction
          );

          bool cancelled = _jobCts.IsCancellationRequested;
          _sseHub.Publish ("toast", new {
            level = cancelled ? "warning" : "success",
            message = cancelled ? "Opération interrompue." : "Téléchargement, déchiffrement et conversion terminés."
          });
        } catch (Exception exc) {
          Log (1, this, () => exc.Summary ());
          _sseHub.Publish ("toast", new { level = "error", message = $"Erreur pendant le traitement : {exc.Message}" });
        } finally {
          lock (_stateLock) {
            _isRunningJob = false;
            _jobCts?.Dispose ();
            _jobCts = null;
          }
          setStatus ("Prêt", busy: false);
          _sseHub.Publish ("progress", getProgressSnapshot ());
          _sseHub.Publish ("state", GetState ());
          _sseHub.Publish ("libraryUpdated", new { });
        }
      });

      return Task.CompletedTask;
    }

    public void AbortDownloadJob () {
      lock (_stateLock) {
        _jobCts?.Cancel ();
      }
      setStatus ("Interruption demandée…", busy: true);
    }

    public Task ConvertSingleBookAlbumAsync (int bookId) {
      if (!_albumConverter.IsAvailable)
        throw new InvalidOperationException ("ffmpeg/ffprobe est introuvable sur ce Mac (installez-le via 'brew install ffmpeg').");

      var albumSettings = _userSettings.AlbumSettings;
      if (albumSettings is null || albumSettings.Format == EAlbumOutputFormat.None)
        throw new InvalidOperationException ("Sélectionnez d'abord un format de sortie Album (.m4a ou .mp3) dans le panneau latéral.");

      Book book;
      lock (_stateLock) {
        if (_isRunningJob)
          throw new InvalidOperationException ("Une opération est déjà en cours.");

        book = _allBooks.FirstOrDefault (b => b.Id == bookId);
        if (book is null)
          throw new KeyNotFoundException ("Livre introuvable dans la bibliothèque.");

        _isRunningJob = true;
        _jobCts = new CancellationTokenSource ();
      }

      int partsCount = (_userSettings.DownloadSettings.MultiPartDownload && book.Components.Count > 0)
        ? book.Components.Count : 1;
      resetProgress (partsCount);
      setStatus ($"Conversion en album de « {book.Title} »…", busy: true);
      _sseHub.Publish ("state", GetState ());

      _ = Task.Run (() => {
        try {
          var convertProgress = new SyncProgress<ProgressMessage> (onConvertProgress);
          convertProgress.Report (new (partsCount, null, null, null));

          var result = _albumConverter.ConvertBook (
            book,
            _userSettings.DownloadSettings,
            albumSettings,
            convertProgress,
            _jobCts.Token,
            onConversionStateChanged
          );

          if (result.Success) {
            _sseHub.Publish ("toast", new {
              level = "success",
              message = $"Album généré ({result.TrackCount} piste(s)) : {result.OutputPath}"
            });
          } else {
            _sseHub.Publish ("toast", new {
              level = "error",
              message = result.ErrorMessage ?? "Échec de la conversion en album."
            });
          }
        } catch (OperationCanceledException) {
          _sseHub.Publish ("toast", new { level = "warning", message = "Conversion interrompue." });
        } catch (Exception exc) {
          Log (1, this, () => exc.Summary ());
          _sseHub.Publish ("toast", new { level = "error", message = $"Erreur conversion album : {exc.Message}" });
        } finally {
          lock (_stateLock) {
            _isRunningJob = false;
            _jobCts?.Dispose ();
            _jobCts = null;
          }
          setStatus ("Prêt", busy: false);
          _sseHub.Publish ("progress", getProgressSnapshot ());
          _sseHub.Publish ("state", GetState ());
          _sseHub.Publish ("libraryUpdated", new { });
        }
      });

      return Task.CompletedTask;
    }

    public bool RespondToPrompt (string promptId, string choice) {
      TaskCompletionSource<bool?> tcs;
      lock (_stateLock) {
        if (_pendingPrompt is null || _pendingPrompt.Id != promptId || _pendingPromptTcs is null)
          return false;
        tcs = _pendingPromptTcs;
        _pendingPrompt = null;
        _pendingPromptTcs = null;
      }

      bool? result = choice?.ToLowerInvariant () switch {
        "yes" => true,
        "no" => false,
        _ => null
      };
      tcs.TrySetResult (result);
      _sseHub.Publish ("state", GetState ());
      return true;
    }

    public void Shutdown () {
      try {
        AbortDownloadJob ();
        lock (_stateLock) {
          _pendingPromptTcs?.TrySetResult (null);
        }
        _userSettings?.Save ();
      } catch (Exception) {
      }
    }

    public void Dispose () {
      Shutdown ();
      _api?.Dispose ();
      _initLock.Dispose ();
    }

    private async Task initLibraryAsync (bool forceSync) {
      var s = _userSettings.DownloadSettings;
      _api = _audibleClient.Api;
      if (_api is null)
        return;

      _api.GetAccountAliasFunc = autoAccountAliasCallback;

      if ((s.AutoUpdateLibrary && !_libUpdated) || forceSync) {
        setStatus ("Synchronisation de la bibliothèque Audible…", busy: true);
        await _api.GetLibraryAsync (forceSync);

        setStatus ("Téléchargement des pochettes…", busy: true);
        await _api.DownloadCoverImagesAsync ();
        _libUpdated = true;
      }

      lock (_stateLock) {
        loadBooksFromDbLocked ();
      }
    }

    private void loadBooksFromDbLocked () {
      var rawBooks = _api?.GetBooks ();
      if (rawBooks is null) {
        _allBooks = new List<Book> ();
        _allConversions = new List<Conversion> ();
        return;
      }

      _allBooks = rawBooks
        .Where (b => b.DeliveryType == EDeliveryType.SinglePartBook || b.DeliveryType == EDeliveryType.MultiPartBook)
        .ToList ();

      var allConvs = _allBooks.Select (b => b.Conversion).Where (c => c is not null).ToList ();
      var compConvs = _allBooks.SelectMany (b => b.Components).Select (c => c.Conversion).Where (c => c is not null).ToList ();
      allConvs.AddRange (compConvs);
      allConvs.Sort ((x, y) => x.Id.CompareTo (y.Id));
      _allConversions = allConvs;
    }

    private async Task refreshProfileListAsync () {
      var aliases = _audibleClient.GetAccountAliases ()?.ToList () ?? new List<AccountAlias> ();
      var keys = (await _audibleClient.GetProfilesAsync ())?.ToList () ?? new List<IProfileKeyEx> ();
      var activeKey = _audibleClient.ProfileKey;

      var list = new List<ProfileSummaryDto> ();
      foreach (var key in keys) {
        string alias = aliases.FirstOrDefault (a => a.AccountId == key.AccountId)?.Alias;
        if (string.IsNullOrWhiteSpace (alias))
          alias = await _audibleClient.GetProfileAliasAsync (key, autoAccountAliasCallback, false);

        string regionCode = key.Region.ToString ();
        string regionLabel = _regionLabels.TryGetValue (key.Region, out var lbl) ? lbl : regionCode;
        bool isActive = activeKey is not null && activeKey.Matches (key);

        list.Add (new ProfileSummaryDto (
          Id: key.Id,
          Region: regionCode,
          RegionLabel: regionLabel,
          AccountId: key.AccountId,
          AccountName: key.AccountName,
          DeviceName: key.DeviceName,
          Alias: alias,
          IsActive: isActive
        ));
      }

      lock (_stateLock) {
        _cachedProfiles.Clear ();
        _cachedProfiles.AddRange (list);
      }
    }

    private void runFileStateCheckAsync () {
      try {
        var api = _api;
        if (api is null)
          return;

        var interact = new InteractionCallback<InteractionMessage<BookLibInteract>, bool?> (handleBookLibPrompt);
        api.CheckUpdateFilesAndState (
          _userSettings.DownloadSettings,
          _userSettings.ExportSettings,
          onConversionStateFromFileCheck,
          interact
        );
      } catch (Exception exc) {
        Log (1, this, () => exc.Summary ());
      }
    }

    private bool? handleBookLibPrompt (InteractionMessage<BookLibInteract> msg) {
      if (msg?.Custom?.Kind != EBookLibInteract.checkFile)
        return false;

      var tcs = new TaskCompletionSource<bool?> (TaskCreationOptions.RunContinuationsAsynchronously);
      var prompt = new PendingPromptDto (
        Id: Guid.NewGuid ().ToString ("N"),
        Kind: "missingFiles",
        Title: "Fichiers locaux déplacés ou supprimés",
        Message: "Certains fichiers téléchargés localement ne sont plus présents à leur emplacement précédent. Voulez-vous mettre à jour leur statut de façon permanente dans la base de données ?"
      );

      lock (_stateLock) {
        _pendingPrompt = prompt;
        _pendingPromptTcs = tcs;
      }

      _sseHub.Publish ("prompt", prompt);
      _sseHub.Publish ("state", GetState ());

      return tcs.Task.GetAwaiter ().GetResult ();
    }

    private void onConversionStateFromFileCheck (IConversion other) {
      lock (_stateLock) {
        var conv = _allConversions.FirstOrDefault (c => c.Id == other.Id);
        if (conv is null)
          return;
        conv.State = other.State;
      }
      _sseHub.Publish ("libraryUpdated", new { });
    }

    private void convertAction (Book book, WebConversionContext context, Action<Conversion> onNewStateCallback) {
      using var _ = new LogGuard (3, this, () => book.ToString ());

      if (_userSettings.ExportSettings.ExportToAax ?? false) {
        _exporter.Export (book, new SimpleConversionContext (context.Progress, context.CancellationToken), onNewStateCallback);
      }

      var albumSettings = _userSettings.AlbumSettings;
      if (albumSettings is not null && albumSettings.Format != EAlbumOutputFormat.None) {
        var result = _albumConverter.ConvertBook (
          book,
          _userSettings.DownloadSettings,
          albumSettings,
          context.Progress,
          context.CancellationToken,
          onNewStateCallback
        );
        if (!result.Success && !string.IsNullOrWhiteSpace (result.ErrorMessage)) {
          _sseHub.Publish ("toast", new { level = "error", message = result.ErrorMessage });
        }
      }
    }

    private void onConversionStateChanged (Conversion conversion) {
      var (icon, label) = getStateMeta (conversion.State);
      _sseHub.Publish ("conversion", new {
        conversionId = conversion.Id,
        bookId = conversion.ParentBook?.Id,
        state = conversion.State.ToString (),
        stateLabel = label,
        stateIcon = icon
      });
    }

    private void resetProgress (int itemCount) {
      lock (_progressLock) {
        _totalItems = itemCount;
        _completedItems = 0;
        _maxConvert = Math.Max (1, itemCount * 1000);
        _accuConvert = 0;
        _maxDecrypt = Math.Max (1, itemCount * 100);
        _accuDecrypt = 0;
        _maxDnld = 1000;
        _accuDnld = 0;
      }
      _sseHub.Publish ("progress", getProgressSnapshot ());
    }

    private void onConvertProgress (ProgressMessage msg) {
      lock (_progressLock) {
        if (msg.ItemCount.HasValue) {
          _maxConvert = Math.Max (1, msg.ItemCount.Value * 1000);
          _accuConvert = 0;
        }
        if (msg.IncStepsPerMille.HasValue) {
          _accuConvert = Math.Min (_accuConvert + msg.IncStepsPerMille.Value, _maxConvert);
        }
      }
      _sseHub.Publish ("progress", getProgressSnapshot ());
    }

    private void onDownloadDecryptProgress (ProgressMessage msg) {
      lock (_progressLock) {
        if (msg.ItemCount.HasValue) {
          _totalItems = msg.ItemCount.Value;
          _completedItems = 0;
          _maxDecrypt = Math.Max (1, _totalItems * 100);
          _accuDecrypt = 0;
          _maxDnld = 1000;
          _accuDnld = 0;
        }
        if (msg.IncItem.HasValue) {
          _completedItems = Math.Min (_completedItems + msg.IncItem.Value, _totalItems);
          _maxDnld = 1000;
          _accuDnld = 0;
        }
        if (msg.IncStepsPerMille.HasValue) {
          _accuDnld = Math.Min (_accuDnld + msg.IncStepsPerMille.Value, _maxDnld);
        }
        if (msg.IncStepsPerCent.HasValue) {
          _accuDecrypt = Math.Min (_accuDecrypt + msg.IncStepsPerCent.Value, _maxDecrypt);
        }
      }
      _sseHub.Publish ("progress", getProgressSnapshot ());
    }

    private ProgressSnapshotDto getProgressSnapshot () {
      lock (_progressLock) {
        int dlPct = _maxDnld > 0 ? (int)Math.Round (100.0 * _accuDnld / _maxDnld) : 0;
        int decPct = _maxDecrypt > 0 ? (int)Math.Round (100.0 * _accuDecrypt / _maxDecrypt) : 0;
        int expPct = _maxConvert > 0 ? (int)Math.Round (100.0 * _accuConvert / _maxConvert) : 0;

        return new ProgressSnapshotDto (
          IsRunning: _isRunningJob,
          DownloadPercent: Math.Clamp (dlPct, 0, 100),
          DecryptPercent: Math.Clamp (decPct, 0, 100),
          ExportPercent: Math.Clamp (expPct, 0, 100),
          CompletedItems: _completedItems,
          TotalItems: _totalItems
        );
      }
    }

    private void onWeakConfigEncryption () {
      _sseHub.Publish ("toast", new {
        level = "warning",
        message = "Attention : identifiants matériels incomplets, le chiffrement local de la configuration est réduit."
      });
    }

    private void setStatus (string message, bool busy) {
      lock (_stateLock) {
        _statusMessage = message;
        _isBusy = busy;
      }
      _sseHub.Publish ("status", new { message, isBusy = busy });
    }

    private SettingsDto buildSettingsDtoLocked () {
      var ds = _userSettings?.DownloadSettings ?? new DownloadSettings ();
      var es = _userSettings?.ExportSettings ?? new ExportSettings ();
      var als = _userSettings?.AlbumSettings ?? new AlbumExportSettings ();
      return new SettingsDto (
        AutoRefresh: ds.AutoRefresh,
        AutoUpdateLibrary: ds.AutoUpdateLibrary,
        AutoOpenDownloadDialog: ds.AutoOpenDownloadDialog,
        MultiPartDownload: ds.MultiPartDownload,
        IncludeAdultProducts: ds.IncludeAdultProducts,
        HideUnavailableProducts: ds.HideUnavailableProducts,
        KeepEncryptedFiles: ds.KeepEncryptedFiles,
        DownloadQuality: ds.DownloadQuality.ToReducedChoices ().ToString (),
        InitialSorting: ds.InitialSorting.ToString (),
        DownloadDirectory: ds.DownloadDirectory,
        DefaultDownloadDirectory: MacSystemHelper.GetDefaultSubDirectory ("Download"),
        ExportToAax: es.ExportToAax,
        ExportDirectory: es.ExportDirectory,
        DefaultExportDirectory: MacSystemHelper.GetDefaultSubDirectory ("Export"),
        AlbumOutputFormat: als.Format.ToString (),
        AlbumOutputDirectory: als.OutputDirectory,
        AutoImportToMusicApp: als.AutoImportToMusicApp
      );
    }

    private List<Conversion> getQueuedConversionsLocked () =>
      expandConversionsForBooks (_selectedBooksForDownload, _userSettings?.DownloadSettings?.MultiPartDownload ?? false);

    private static List<Conversion> expandConversionsForBooks (IEnumerable<Book> books, bool multiPart) {
      var list = new List<Conversion> ();
      foreach (var book in books) {
        if (multiPart && book.DeliveryType == EDeliveryType.MultiPartBook && book.Components.Count > 0) {
          var comps = book.Components.OrderBy (c => c.PartNumber);
          foreach (var comp in comps)
            list.Add (comp.Conversion);
        } else if (book.Conversion is not null) {
          list.Add (book.Conversion);
        }
      }
      return list;
    }

    private List<QueueItemDto> buildQueueItemsLocked () {
      var convs = getQueuedConversionsLocked ();
      var result = new List<QueueItemDto> (convs.Count);

      foreach (var conv in convs) {
        var (icon, label) = getStateMeta (conv.State);
        int? year = conv.ReleaseDate?.Date.Year;
        if (year == 2200)
          year = null;

        string title = !string.IsNullOrWhiteSpace (conv.Title)
          ? conv.Title
          : conv.Component is not null
            ? $"{conv.Component.Book.Title} Part {conv.Component.PartNumber}"
            : string.Empty;

        int? sampleRate = getAudioRate (conv, a => a?.SampleRate);
        int? bitRate = getAudioRate (conv, a => a?.BitRate);

        result.Add (new QueueItemDto (
          ConversionId: conv.Id,
          BookId: conv.ParentBook?.Id ?? 0,
          Asin: conv.Asin,
          State: conv.State.ToString (),
          StateLabel: label,
          StateIcon: icon,
          Title: title,
          Author: conv.Author,
          FileSize: formatFileSize (conv.FileSizeBytes),
          Duration: formatDuration (conv.RunTimeLengthSeconds),
          Year: year,
          Narrator: conv.Narrator,
          SampleRate: sampleRate.HasValue ? $"{sampleRate.Value} Hz" : null,
          BitRate: bitRate.HasValue ? $"{bitRate.Value} kb/s" : null,
          PurchaseDate: conv.PurchaseDate?.ToString ("yyyy-MM-dd")
        ));
      }

      return result;
    }

    private static int? getAudioRate (Conversion conv, Func<IAudioQuality, int?> getProp) {
      int? rate = getProp (conv);
      if (rate.HasValue)
        return rate;
      Book book = conv.Book ?? conv.Component?.Book;
      if (book is null)
        return null;
      return getProp (book) ?? getProp (book.Codecs?.MaxQuality ());
    }

    private static (EConversionState State, bool MultiState) getBookDisplayState (Book book, bool multiPart) {
      if (multiPart && book.Components.Count > 0) {
        var states = book.Components.Select (c => c.Conversion.State).Distinct ().ToList ();
        return (states.Min (), states.Count > 1);
      }
      return (book.Conversion?.State ?? EConversionState.unknown, false);
    }

    private static (string Icon, string Label) getStateMeta (EConversionState state) =>
      _stateMeta.TryGetValue (state, out var meta) ? meta : ("blank.png", state.ToString ());

    private static void setStateForDownload (Book book) {
      if (book.Conversion is not null) {
        book.Conversion.PersistState = book.Conversion.State;
        book.Conversion.State = EConversionState.download;
      }
      foreach (var comp in book.Components) {
        if (comp.Conversion is not null) {
          comp.Conversion.PersistState = comp.Conversion.State;
          comp.Conversion.State = EConversionState.download;
        }
      }
    }

    private static void resetStateForDownload (Book book) {
      if (book.Conversion is not null)
        book.Conversion.State = book.Conversion.PersistState ?? EConversionState.remote;
      foreach (var comp in book.Components) {
        if (comp.Conversion is not null)
          comp.Conversion.State = comp.Conversion.PersistState ?? EConversionState.remote;
      }
    }

    private static bool autoAccountAliasCallback (AccountAliasContext ctxt) =>
      assignAccountAlias (ctxt, null);

    private static bool assignAccountAlias (AccountAliasContext ctxt, string preferredAlias) {
      if (ctxt is null)
        return false;

      var candidates = new List<string> ();
      if (!string.IsNullOrWhiteSpace (preferredAlias))
        candidates.Add (preferredAlias.Trim ());
      if (!string.IsNullOrWhiteSpace (ctxt.Alias))
        candidates.Add (ctxt.Alias.Trim ());
      if (!string.IsNullOrWhiteSpace (ctxt.CustomerName))
        candidates.Add (ctxt.CustomerName.Trim ());
      candidates.Add ($"Account {ctxt.LocalId}");

      foreach (string cand in candidates) {
        if (cand.Length < 3)
          continue;
        uint crc = cand.Checksum32 ();
        if (!(ctxt.Hashes?.Contains (crc) ?? false)) {
          ctxt.Alias = cand;
          return true;
        }
      }

      for (int i = 2; i < 1000; i++) {
        string fallback = $"Account {ctxt.LocalId}-{i}";
        if (!(ctxt.Hashes?.Contains (fallback.Checksum32 ()) ?? false)) {
          ctxt.Alias = fallback;
          return true;
        }
      }

      ctxt.Alias = $"Account {ctxt.LocalId}";
      return true;
    }

    private static string formatDuration (int? seconds) =>
      seconds.HasValue ? TimeSpan.FromSeconds (seconds.Value).ToStringHMS () : null;

    private static string formatFileSize (long? size) =>
      size.HasValue ? $"{size.Value / (1024 * 1024)} MB" : null;
  }
}
