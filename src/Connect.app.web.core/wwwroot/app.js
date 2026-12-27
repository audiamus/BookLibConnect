(() => {
  "use strict";

  const I18N = {
    en: {
      connecting: "Connecting to local server…",
      ready: "Ready",
      reconnecting: "Reconnecting to local server…",
      stopped: "Application stopped. You can close this tab.",
      stoppedToast: "Book Lib Connect shut down cleanly.",
      activeProfileTitle: "Active Audible profile",
      profileLabel: "Profile:",
      none: "None",
      profilesBtn: "Profiles…",
      manualBtn: "Manual",
      aboutBtn: "About",
      quitBtn: "Quit",
      quitTitle: "Stop local Book Lib Connect server",
      quitConfirm: "Stop the local Book Lib Connect server?",
      downloadSettingsTitle: "Download Settings",
      audioQualityLabel: "Audio download quality",
      qualityNormal: "Normal",
      qualityHigh: "High",
      initialSortingLabel: "Initial library sorting",
      sortStateDate: "State, purchase date",
      sortDate: "Purchase date",
      sortAuthorTitle: "Author, title",
      sortAuthorDate: "Author, purchase date",
      sortTitleAuthor: "Title, author",
      autoConnect: "Auto connect",
      autoUpdateLib: "Auto update book library",
      multiPartDownload: "Multi-part download",
      adultProducts: "Include adult products",
      hideUnavailable: "Hide unavailable titles",
      keepEncrypted: "Keep encrypted files (.aaxc)",
      downloadFolderLabel: "Download folder (.m4b)",
      chooseBtn: "Choose…",
      chooseFolderBtn: "Choose folder…",
      chooseFinderTitle: "Choose in Finder",
      revealFinderTitle: "Reveal in Finder",
      albumSectionTitle: "Audio Album Output (Music App)",
      albumFormatLabel: "Additional output (.m4b always kept)",
      fmtM4aAlbum: "Chapter .m4a album (Recommended — lossless)",
      fmtMp3Album: "Chapter .mp3 album (Universal)",
      fmtM4aSingle: "Single .m4a file (lossless)",
      fmtMp3Single: "Single .mp3 file",
      fmtNone: "None (.m4b only)",
      albumHintOk: "Original .m4b file is always kept. The .m4a album uses lossless stream copy compatible with Apple Music.",
      albumHintNoFfmpeg: "ffmpeg not found: install it via 'brew install ffmpeg' to enable album conversion.",
      albumFolderLabel: "Albums folder (optional)",
      albumFolderPlaceholder: "Same folder as downloads",
      autoImportMusic: "Auto open / import in Music app",
      exportSectionTitle: "AAX Audio Converter Export",
      exportAsAax: "Export as .aax (+ metadata)",
      exportFolderLabel: "Export folder (.aax)",
      tabLibrary: "Library",
      tabQueue: "Download Queue",
      setupWizardBtn: "Setup Assistant",
      searchPlaceholder: "Search by title, author, narrator, or series…",
      addSelectedBtn: "Add selected",
      remSelectedBtn: "Remove",
      remAllBtn: "Remove all",
      resyncBtn: "Resync…",
      selectAllTitle: "Select / deselect all",
      colState: "State",
      colTitle: "Title",
      colAuthor: "Author",
      colDuration: "Duration",
      colYear: "Year",
      colNarrator: "Narrator",
      colSeries: "Series",
      colGenre: "Genre",
      colAdult: "Adult",
      colParts: "Parts",
      colFileSize: "File size",
      colSampleRate: "Sample rate",
      colBitRate: "Bit rate",
      emptyLibNoProfile: "Connect an Audible profile to view your library.",
      emptyLibNoMatch: "No books match the current filters.",
      detailEmpty: "Select a book in the library to view its cover art, summary, and full metadata.",
      noCover: "No cover",
      noSummary: "No summary available.",
      narratedBy: "Narrated by",
      convertAlbumNowBtn: "Generate album now",
      openInMusicBtn: "Open in Music",
      revealAlbumBtn: "Reveal album (Finder)",
      runJobBtn: "Run",
      abortJobBtn: "Abort",
      removeQueueSelectedBtn: "Remove selected",
      chooseMoreBooksBtn: "Browse library…",
      emptyQueue: "No books queued. Add titles from the Library tab.",
      progDownload: "Download",
      progDecrypt: "Decrypt (.m4b)",
      progExport: "Album Conversion / Export",
      profilesModalTitle: "Audible Profiles",
      registeredAccounts: "Registered accounts",
      encryptTokens: "Encrypt tokens locally",
      noProfilesYet: "No Audible profiles registered yet.",
      activeBadge: "Active",
      accountMeta: "Account:",
      deviceMeta: "Device:",
      activateBtn: "Activate",
      renameBtn: "Rename",
      deleteBtn: "Delete",
      addNewProfileTitle: "Add a new Audible profile",
      addNewProfileHelp: "Sign-in happens directly on Amazon/Audible in your web browser: the app never sees your password.",
      regionLabel: "Audible region",
      aliasLabel: "Account alias (optional)",
      aliasPlaceholder: "e.g. Main account",
      preAmazonLabel: "Legacy pre-Amazon Audible account (username without e-mail)",
      genLoginUrlBtn: "1. Generate Audible login link",
      openBrowserBtn: "2. Open in browser",
      copyLinkBtn: "Copy link",
      loginInstructions: "Sign in on the Amazon page that opens. Once redirected to a blank or \"Page not found\" URL containing \"maplanding\", copy the full address bar URL and paste it below:",
      pasteUrlPlaceholder: "3. Paste the final redirected URL here…",
      completeLoginBtn: "Register profile",
      closeBtn: "Close",
      wizardTitle: "Initial Setup — Book Lib Connect",
      wizardIntro: "Configure your Audible account and destination folders on Mac to get started.",
      wizStep1: "1. Audible account",
      wizStep2: "2. Download folder (.m4b)",
      wizStep3: "3. Optional .aax export",
      wizStep3Help: "Only needed for AAX Audio Converter. Decrypted .m4b files (and optional .m4a albums) are created automatically.",
      wizConfigProfileBtn: "Configure profile…",
      wizUseDefaultBtn: "Use ~/Music/Audible",
      wizEnableExport: "Enable .aax export",
      wizConnected: "Connected:",
      wizNoProfile: "No Audible profile registered",
      wizNotSet: "Not set (default:",
      openManualBtn: "Open manual",
      finishBtn: "Finish",
      resyncModalTitle: "Resync Library",
      resyncModalHelp: "A quick update fetches only new purchases since the last sync. A full resync reloads your entire Audible catalog.",
      cancelBtn: "Cancel",
      resyncQuickBtn: "Quick update",
      resyncFullBtn: "Full resync",
      confirmTitle: "Confirmation",
      ignoreBtn: "Ignore",
      sessionOnlyBtn: "Current session only",
      updateDbBtn: "Update database",
      aboutModalTitle: "About Book Lib Connect",
      dataDirLabel: "Data & SQLite database:",
      logDirLabel: "Logs:",
      aboutDesc: "Open-source Audible downloader and decrypter (.m4b / .m4a / .mp3 / .aax) adapted for macOS via a local .NET web server. For personal archiving of your own audiobooks only.",
      bookWord: "book",
      booksWord: "books",
      partWord: "part",
      partsWord: "parts",
      yes: "Yes",
      no: "No",
      propState: "State",
      propTitle: "Title",
      propAuthors: "Author(s)",
      propDuration: "Duration",
      propUnabridged: "Unabridged",
      propLanguage: "Language",
      propReleaseDate: "Release date",
      propNarrators: "Narrator(s)",
      propPublisher: "Publisher",
      propSeries: "Series",
      propAdult: "Adult product",
      propGenres: "Genres",
      propRating: "Average rating",
      propDelivery: "Delivery type",
      propParts: "Parts",
      propFileSize: "File size",
      propSampleRate: "Sample rate",
      propBitRate: "Bit rate",
      propPurchaseDate: "Purchase date",
      toastNoFolder: "No folder configured.",
      toastLibUpdated: "Library updated.",
      toastFullResyncDone: "Full resync completed.",
      toastLinkCopied: "Login link copied to clipboard.",
      toastPasteFirst: "Paste the final redirected URL first.",
      toastProfileActivated: "Profile activated.",
      toastAliasUpdated: "Alias updated.",
      toastFolderSet: "Folder set:",
      promptRename: "New alias for this account (min. 3 characters):",
      confirmDeleteProfile: "Delete profile",
      confirmDisableEncrypt: "Disabling encryption will store your Audible tokens in plain text on disk. Continue?",
      toastExistingAccounts: "Note: an account already exists for this region",
      pickDownloadPrompt: "Choose download folder (.m4b)",
      pickAlbumPrompt: "Choose album output folder (.m4a / .mp3)",
      pickExportPrompt: "Choose export folder (.aax)",
      toastServerUnreachable: "Unable to reach local server:",
    },
    fr: {
      connecting: "Connexion au serveur local…",
      ready: "Prêt",
      reconnecting: "Reconnexion au serveur local…",
      stopped: "Application arrêtée. Vous pouvez fermer cet onglet.",
      stoppedToast: "Book Lib Connect s'est arrêté proprement.",
      activeProfileTitle: "Profil Audible actif",
      profileLabel: "Profil :",
      none: "Aucun",
      profilesBtn: "Profils…",
      manualBtn: "Manuel",
      aboutBtn: "À propos",
      quitBtn: "Quitter",
      quitTitle: "Arrêter le serveur local Book Lib Connect",
      quitConfirm: "Arrêter le serveur local Book Lib Connect ?",
      downloadSettingsTitle: "Paramètres de téléchargement",
      audioQualityLabel: "Qualité audio",
      qualityNormal: "Normale",
      qualityHigh: "Haute",
      initialSortingLabel: "Tri initial de la bibliothèque",
      sortStateDate: "État, date d'achat",
      sortDate: "Date d'achat",
      sortAuthorTitle: "Auteur, titre",
      sortAuthorDate: "Auteur, date d'achat",
      sortTitleAuthor: "Titre, auteur",
      autoConnect: "Connexion automatique",
      autoUpdateLib: "Mise à jour auto de la bibliothèque",
      multiPartDownload: "Téléchargement multi-parties",
      adultProducts: "Inclure les contenus adultes",
      hideUnavailable: "Masquer les titres indisponibles",
      keepEncrypted: "Conserver les fichiers chiffrés (.aaxc)",
      downloadFolderLabel: "Dossier de téléchargement (.m4b)",
      chooseBtn: "Choisir…",
      chooseFolderBtn: "Choisir le dossier…",
      chooseFinderTitle: "Choisir dans le Finder",
      revealFinderTitle: "Ouvrir dans le Finder",
      albumSectionTitle: "Sortie Album Audio (App Musique)",
      albumFormatLabel: "Format supplémentaire (.m4b conservé)",
      fmtM4aAlbum: "Album .m4a par chapitres (Recommandé — sans perte)",
      fmtMp3Album: "Album .mp3 par chapitres (Universel)",
      fmtM4aSingle: "Fichier .m4a unique (sans perte)",
      fmtMp3Single: "Fichier .mp3 unique",
      fmtNone: "Aucune (uniquement .m4b)",
      albumHintOk: "Le fichier .m4b d'origine reste intact. L'album .m4a utilise une copie sans perte compatible avec l'app Musique.",
      albumHintNoFfmpeg: "ffmpeg introuvable : installez-le via 'brew install ffmpeg' pour activer la conversion en album.",
      albumFolderLabel: "Dossier des albums (optionnel)",
      albumFolderPlaceholder: "Même dossier que les téléchargements",
      autoImportMusic: "Ouvrir / importer auto dans Musique",
      exportSectionTitle: "Export AAX Audio Converter",
      exportAsAax: "Exporter au format .aax (+ métadonnées)",
      exportFolderLabel: "Dossier d'export (.aax)",
      tabLibrary: "Bibliothèque",
      tabQueue: "File de téléchargement",
      setupWizardBtn: "Assistant de configuration",
      searchPlaceholder: "Rechercher par titre, auteur, narrateur ou série…",
      addSelectedBtn: "Ajouter à la file",
      remSelectedBtn: "Retirer",
      remAllBtn: "Tout vider",
      resyncBtn: "Resynchroniser…",
      selectAllTitle: "Tout sélectionner / désélectionner",
      colState: "État",
      colTitle: "Titre",
      colAuthor: "Auteur",
      colDuration: "Durée",
      colYear: "Année",
      colNarrator: "Narrateur",
      colSeries: "Série",
      colGenre: "Genre",
      colAdult: "Adulte",
      colParts: "Parties",
      colFileSize: "Taille",
      colSampleRate: "Échantillonnage",
      colBitRate: "Débit",
      emptyLibNoProfile: "Connectez un profil Audible pour afficher votre bibliothèque.",
      emptyLibNoMatch: "Aucun livre trouvé pour les filtres actuels.",
      detailEmpty: "Sélectionnez un livre dans la bibliothèque pour afficher sa pochette, son résumé et ses métadonnées complètes.",
      noCover: "Pas de pochette",
      noSummary: "Aucun résumé disponible.",
      narratedBy: "Lu par",
      convertAlbumNowBtn: "Générer l'album maintenant",
      openInMusicBtn: "Ouvrir dans Musique",
      revealAlbumBtn: "Voir l'album (Finder)",
      runJobBtn: "Lancer le téléchargement",
      abortJobBtn: "Interrompre",
      removeQueueSelectedBtn: "Retirer la sélection",
      chooseMoreBooksBtn: "Choisir d'autres livres…",
      emptyQueue: "Aucun livre dans la file. Ajoutez des titres depuis l'onglet « Bibliothèque ».",
      progDownload: "Téléchargement",
      progDecrypt: "Déchiffrement (.m4b)",
      progExport: "Conversion Album / Export",
      profilesModalTitle: "Gestion des profils Audible",
      registeredAccounts: "Comptes enregistrés",
      encryptTokens: "Chiffrer les jetons localement",
      noProfilesYet: "Aucun profil Audible enregistré pour le moment.",
      activeBadge: "Actif",
      accountMeta: "Compte :",
      deviceMeta: "Appareil :",
      activateBtn: "Activer",
      renameBtn: "Renommer",
      deleteBtn: "Supprimer",
      addNewProfileTitle: "Ajouter un nouveau profil Audible",
      addNewProfileHelp: "La connexion s'effectue directement sur Amazon/Audible dans votre navigateur : l'application ne voit jamais votre mot de passe.",
      regionLabel: "Région Audible",
      aliasLabel: "Nom / alias du compte (optionnel)",
      aliasPlaceholder: "Ex : Compte principal",
      preAmazonLabel: "Compte Audible historique (pré-Amazon, sans adresse e-mail)",
      genLoginUrlBtn: "1. Générer le lien de connexion Audible",
      openBrowserBtn: "2. Ouvrir dans le navigateur",
      copyLinkBtn: "Copier le lien",
      loginInstructions: "Connectez-vous sur la page Amazon qui vient de s'ouvrir. Une fois redirigé vers une page blanche ou « Page introuvable » contenant « maplanding », copiez l'URL complète de la barre d'adresse et collez-la ci-dessous :",
      pasteUrlPlaceholder: "3. Collez ici l'URL finale obtenue après connexion…",
      completeLoginBtn: "Valider le profil",
      closeBtn: "Fermer",
      wizardTitle: "Configuration initiale — Book Lib Connect",
      wizardIntro: "Configurez votre compte Audible et vos dossiers de destination sur Mac pour commencer.",
      wizStep1: "1. Compte Audible",
      wizStep2: "2. Dossier de téléchargement (.m4b)",
      wizStep3: "3. Export au format .aax (optionnel)",
      wizStep3Help: "Utile uniquement pour AAX Audio Converter. Les fichiers .m4b déchiffrés (et albums .m4a optionnels) sont déjà créés automatiquement.",
      wizConfigProfileBtn: "Configurer un profil…",
      wizUseDefaultBtn: "Utiliser ~/Music/Audible",
      wizEnableExport: "Activer l'export .aax",
      wizConnected: "Connecté :",
      wizNoProfile: "Aucun profil Audible enregistré",
      wizNotSet: "Non défini (par défaut :",
      openManualBtn: "Ouvrir le manuel",
      finishBtn: "Terminer",
      resyncModalTitle: "Resynchroniser la bibliothèque",
      resyncModalHelp: "Une mise à jour rapide récupère uniquement les nouveaux achats depuis la dernière synchronisation. Une resynchronisation complète recharge l'intégralité du catalogue Audible.",
      cancelBtn: "Annuler",
      resyncQuickBtn: "Mise à jour rapide",
      resyncFullBtn: "Resynchronisation complète",
      confirmTitle: "Confirmation",
      ignoreBtn: "Ignorer",
      sessionOnlyBtn: "Session actuelle uniquement",
      updateDbBtn: "Mettre à jour la base",
      aboutModalTitle: "À propos de Book Lib Connect",
      dataDirLabel: "Données & base SQLite :",
      logDirLabel: "Journaux (logs) :",
      aboutDesc: "Téléchargeur et déchiffreur Audible open-source (.m4b / .m4a / .mp3 / .aax) adapté pour macOS via serveur Web local .NET. Réservé à l'archivage personnel de vos propres livres audio.",
      bookWord: "livre",
      booksWord: "livres",
      partWord: "partie",
      partsWord: "parties",
      yes: "Oui",
      no: "Non",
      propState: "État",
      propTitle: "Titre",
      propAuthors: "Auteur(s)",
      propDuration: "Durée",
      propUnabridged: "Version intégrale",
      propLanguage: "Langue",
      propReleaseDate: "Date de sortie",
      propNarrators: "Narrateur(s)",
      propPublisher: "Éditeur",
      propSeries: "Série",
      propAdult: "Contenu adulte",
      propGenres: "Genres",
      propRating: "Note moyenne",
      propDelivery: "Type",
      propParts: "Parties",
      propFileSize: "Taille",
      propSampleRate: "Échantillonnage",
      propBitRate: "Débit",
      propPurchaseDate: "Date d'achat",
      toastNoFolder: "Aucun dossier défini.",
      toastLibUpdated: "Bibliothèque mise à jour.",
      toastFullResyncDone: "Resynchronisation complète terminée.",
      toastLinkCopied: "Lien de connexion copié dans le presse-papiers.",
      toastPasteFirst: "Collez d'abord l'URL finale obtenue après connexion.",
      toastProfileActivated: "Profil activé.",
      toastAliasUpdated: "Alias mis à jour.",
      toastFolderSet: "Dossier défini :",
      promptRename: "Nouvel alias pour ce compte (minimum 3 caractères) :",
      confirmDeleteProfile: "Supprimer le profil",
      confirmDisableEncrypt: "Désactiver le chiffrement enregistrera vos jetons Audible en clair sur le disque. Continuer ?",
      toastExistingAccounts: "Remarque : un compte existe déjà pour cette région",
      pickDownloadPrompt: "Choisir le dossier de téléchargement (.m4b)",
      pickAlbumPrompt: "Choisir le dossier de sortie des albums (.m4a / .mp3)",
      pickExportPrompt: "Choisir le dossier d'export (.aax)",
      toastServerUnreachable: "Impossible de contacter le serveur local :",
    }
  };

  function detectInitialLang() {
    const saved = localStorage.getItem("blc_lang");
    if (saved === "en" || saved === "fr") return saved;
    return (navigator.language || "en").toLowerCase().startsWith("fr") ? "fr" : "en";
  }

  const state = {
    lang: detectInitialLang(),
    app: null,
    books: [],
    filteredBooks: [],
    selectedLibIds: new Set(),
    activeDetailBookId: null,
    activeDetailAlbumPath: null,
    sortKey: null,
    sortDir: 1,
    wizardDismissed: false,
    eventSource: null,
  };

  const $ = (id) => document.getElementById(id);

  function t(key) {
    const dict = I18N[state.lang] || I18N.en;
    return dict[key] ?? I18N.en[key] ?? key;
  }

  function applyTranslations() {
    document.documentElement.lang = state.lang;
    $("btnLangToggle").textContent = state.lang === "fr" ? "EN" : "FR";

    document.querySelectorAll("[data-i18n]").forEach((el) => {
      el.textContent = t(el.dataset.i18n);
    });
    document.querySelectorAll("[data-i18n-placeholder]").forEach((el) => {
      el.placeholder = t(el.dataset.i18nPlaceholder);
    });
    document.querySelectorAll("[data-i18n-title]").forEach((el) => {
      el.title = t(el.dataset.i18nTitle);
    });

    if (state.app) {
      renderState(state.app);
      applyLibraryFilterAndRender();
      if (state.activeDetailBookId) {
        showBookDetail(state.activeDetailBookId);
      }
    }
  }

  async function api(url, options = {}) {
    const headers = Object.assign({ "X-BookLib-Client": "1" }, options.headers || {});
    if (options.body && typeof options.body !== "string") {
      headers["Content-Type"] = "application/json";
      options.body = JSON.stringify(options.body);
    }
    const resp = await fetch(url, { ...options, headers });
    const text = await resp.text();
    let data = null;
    try { data = text ? JSON.parse(text) : null; } catch { data = text; }
    if (!resp.ok) {
      const msg = (data && data.error) ? data.error : `HTTP ${resp.status}`;
      throw new Error(msg);
    }
    return data;
  }

  function showToast(message, level = "info") {
    const container = $("toastContainer");
    const el = document.createElement("div");
    el.className = `toast ${level}`;
    el.textContent = message;
    container.appendChild(el);
    setTimeout(() => el.remove(), 5500);
  }

  function openModal(id) {
    $(id).classList.remove("hidden");
  }

  function closeModal(id) {
    $(id).classList.add("hidden");
  }

  function escapeHtml(str) {
    if (str == null) return "";
    return String(str)
      .replace(/&/g, "&amp;")
      .replace(/</g, "&lt;")
      .replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;");
  }

  function setActiveTab(tab) {
    document.querySelectorAll(".tab-btn").forEach((b) =>
      b.classList.toggle("active", b.dataset.tab === tab)
    );
    $("viewLibrary").classList.toggle("active", tab === "library");
    $("viewQueue").classList.toggle("active", tab === "queue");
  }

  // ---- Render App State ----
  function renderState(appState) {
    state.app = appState;

    $("appTitle").textContent = appState.appTitle || "Book Lib Connect";
    $("appVersion").textContent = `v${appState.version}`;
    const rawStatus = appState.statusMessage;
    $("statusText").textContent = (!rawStatus || rawStatus === "Prêt") ? t("ready") : rawStatus;

    const dot = $("statusDot");
    dot.classList.toggle("busy", !!appState.isBusy || !!appState.isRunningJob);
    dot.classList.remove("offline");

    if (appState.activeProfile) {
      $("activeProfileName").textContent = `${appState.activeProfile.alias} (${appState.activeProfile.region})`;
    } else {
      $("activeProfileName").textContent = t("none");
    }

    // Settings
    const s = appState.settings;
    if (s) {
      $("selQuality").value = s.downloadQuality || "High";
      $("selSort").value = s.initialSorting || "state_date";
      $("chkAutoRefresh").checked = !!s.autoRefresh;
      $("chkAutoUpdate").checked = !!s.autoUpdateLibrary;
      $("chkMultiPart").checked = !!s.multiPartDownload;
      $("chkAdult").checked = !!s.includeAdultProducts;
      $("chkHideUnavail").checked = !!s.hideUnavailableProducts;
      $("chkKeepEncrypted").checked = !!s.keepEncryptedFiles;
      $("txtDownloadDir").value = s.downloadDirectory || "";
      $("txtDownloadDir").placeholder = s.defaultDownloadDirectory || "";
      $("chkExportAax").checked = !!s.exportToAax;
      $("txtExportDir").value = s.exportDirectory || "";
      $("txtExportDir").placeholder = s.defaultExportDirectory || "";
      $("exportDirGroup").classList.toggle("hidden", !s.exportToAax);

      const albumFmt = s.albumOutputFormat || "M4aAlbum";
      $("selAlbumFormat").value = albumFmt;
      $("txtAlbumDir").value = s.albumOutputDirectory || "";
      $("chkAutoImportMusic").checked = !!s.autoImportToMusicApp;
      const albumActive = albumFmt !== "None";
      $("albumDirGroup").classList.toggle("hidden", !albumActive);
      $("lblAutoImportMusic").classList.toggle("hidden", !albumActive);
      $("lblAlbumHint").textContent = appState.ffmpegAvailable ? t("albumHintOk") : t("albumHintNoFfmpeg");

      document.querySelectorAll(".col-adult").forEach((el) =>
        el.classList.toggle("hidden", !s.includeAdultProducts)
      );
    }

    // Disable controls while running
    const running = !!appState.isRunningJob;
    $("btnProfiles").disabled = running;
    $("btnResync").disabled = running || !appState.activeProfile;
    $("btnAbortJob").disabled = !running;
    $("btnRunJob").disabled = running || !appState.queue || appState.queue.length === 0 || !appState.activeProfile;

    // Selection counter
    if (appState.selectedBooksCount > 0) {
      const bLbl = appState.selectedBooksCount === 1 ? t("bookWord") : t("booksWord");
      const pLbl = appState.selectedPartsCount === 1 ? t("partWord") : t("partsWord");
      $("lblSelectionCounter").textContent = `${appState.selectedBooksCount} ${bLbl} / ${appState.selectedPartsCount} ${pLbl}`;
    } else {
      $("lblSelectionCounter").textContent = "";
    }
    $("btnRemAll").disabled = running || appState.selectedBooksCount === 0;

    $("badgeQueueCount").textContent = String((appState.queue || []).length);

    renderQueue(appState.queue || []);
    renderProgress(appState.progress);
    renderProfilesModal(appState);
    renderWizard(appState);
    renderAbout(appState);

    if (appState.pendingPrompt) {
      showPromptModal(appState.pendingPrompt);
    }

    if (appState.isInitialized && appState.needsSetup && !state.wizardDismissed) {
      openModal("modalWizard");
    }
  }

  function renderProgress(p) {
    if (!p) return;
    $("barDownload").style.width = `${p.downloadPercent}%`;
    $("valDownload").textContent = `${p.downloadPercent} %`;
    $("barDecrypt").style.width = `${p.decryptPercent}%`;
    $("valDecrypt").textContent = `${p.decryptPercent} %`;
    $("barExport").style.width = `${p.exportPercent}%`;
    $("valExport").textContent = `${p.exportPercent} %`;
  }

  // ---- Library Table ----
  async function loadLibrary() {
    if (!state.app || !state.app.activeProfile) {
      state.books = [];
      applyLibraryFilterAndRender();
      return;
    }
    try {
      state.books = await api("/api/library");
      applyLibraryFilterAndRender();
    } catch (err) {
      showToast(err.message, "error");
    }
  }

  function applyLibraryFilterAndRender() {
    const q = ($("txtLibrarySearch").value || "").trim().toLowerCase();
    let list = state.books.slice();

    if (q) {
      list = list.filter((b) =>
        (b.title || "").toLowerCase().includes(q) ||
        (b.author || "").toLowerCase().includes(q) ||
        (b.narrator || "").toLowerCase().includes(q) ||
        (b.series || "").toLowerCase().includes(q) ||
        (b.genre || "").toLowerCase().includes(q)
      );
    }

    if (state.sortKey) {
      const k = state.sortKey;
      const dir = state.sortDir;
      list.sort((a, b) => {
        const va = a[k];
        const vb = b[k];
        if (va == null && vb == null) return 0;
        if (va == null) return 1;
        if (vb == null) return -1;
        if (typeof va === "number" && typeof vb === "number") return (va - vb) * dir;
        return String(va).localeCompare(String(vb), state.lang, { sensitivity: "base" }) * dir;
      });
    }

    state.filteredBooks = list;
    $("badgeLibraryCount").textContent = String(list.length);

    const tbody = $("tbodyLibrary");
    const showAdult = !!(state.app && state.app.settings && state.app.settings.includeAdultProducts);

    if (list.length === 0) {
      const msg = (!state.app || !state.app.activeProfile)
        ? t("emptyLibNoProfile")
        : t("emptyLibNoMatch");
      tbody.innerHTML = `<tr><td colspan="11" class="empty-cell">${escapeHtml(msg)}</td></tr>`;
      updateLibrarySelectionButtons();
      return;
    }

    tbody.innerHTML = list.map((b) => {
      const checked = state.selectedLibIds.has(b.id) ? "checked" : "";
      const rowClasses = [];
      if (b.selectedForDownload) rowClasses.push("row-queued");
      if (state.activeDetailBookId === b.id) rowClasses.push("row-active");
      const plusHtml = b.multiState ? `<img src="/icons/plus.png" class="state-plus" alt="+" />` : "";
      const adultCell = `<td class="col-adult ${showAdult ? "" : "hidden"}">${b.adult == null ? "" : (b.adult ? t("yes") : t("no"))}</td>`;
      return `
        <tr data-book-id="${b.id}" class="${rowClasses.join(" ")}">
          <td class="col-check">
            <input type="checkbox" class="lib-row-check" data-book-id="${b.id}" ${checked} ${b.selectable ? "" : "disabled"} />
          </td>
          <td class="col-state" title="${escapeHtml(b.stateLabel)}">
            <span class="state-icon-wrap">
              <img src="/icons/${escapeHtml(b.stateIcon)}" class="state-icon" alt="${escapeHtml(b.state)}" />
              ${plusHtml}
            </span>
          </td>
          <td><strong>${escapeHtml(b.title)}</strong></td>
          <td>${escapeHtml(b.author)}</td>
          <td>${escapeHtml(b.duration)}</td>
          <td>${b.year ?? ""}</td>
          <td>${escapeHtml(b.narrator)}</td>
          <td>${escapeHtml(b.series)}</td>
          <td>${escapeHtml(b.genre)}</td>
          ${adultCell}
          <td>${b.parts ?? ""}</td>
        </tr>
      `;
    }).join("");

    updateLibrarySelectionButtons();
  }

  function updateLibrarySelectionButtons() {
    const running = !!(state.app && state.app.isRunningJob);
    const byId = new Map(state.books.map((b) => [b.id, b]));
    let canAdd = false;
    let canRem = false;
    for (const id of state.selectedLibIds) {
      const b = byId.get(id);
      if (!b) continue;
      if (b.selectedForDownload) canRem = true;
      else if (b.selectable) canAdd = true;
    }
    $("btnAddSelected").disabled = running || !canAdd;
    $("btnRemSelected").disabled = running || !canRem;
  }

  async function showBookDetail(bookId) {
    state.activeDetailBookId = bookId;
    document.querySelectorAll("#tbodyLibrary tr").forEach((tr) =>
      tr.classList.toggle("row-active", Number(tr.dataset.bookId) === bookId)
    );

    try {
      const d = await api(`/api/library/${bookId}`);
      $("detailEmpty").classList.add("hidden");
      $("detailContent").classList.remove("hidden");

      $("detailTitle").textContent = d.title || "";
      $("detailSubtitle").textContent = [d.authors, d.narrators ? `${t("narratedBy")} ${d.narrators}` : null]
        .filter(Boolean).join(" — ");
      $("detailSummary").textContent = d.summary || t("noSummary");

      state.activeDetailAlbumPath = d.albumOutputPath || null;
      const showConvertBtn = !!d.canConvertAlbum;
      const showAlbumBtns = !!d.albumOutputPath;
      $("detailActions").classList.toggle("hidden", !showConvertBtn && !showAlbumBtns);
      $("btnDetailConvertAlbum").classList.toggle("hidden", !showConvertBtn);
      $("btnDetailConvertAlbum").disabled = !!(state.app && state.app.isRunningJob);
      $("btnDetailOpenMusic").classList.toggle("hidden", !showAlbumBtns);
      $("btnDetailRevealAlbum").classList.toggle("hidden", !showAlbumBtns);

      if (d.hasCover) {
        $("detailCover").src = `/api/covers/${encodeURIComponent(d.asin)}`;
        $("detailCover").classList.remove("hidden");
        $("detailCoverPlaceholder").classList.add("hidden");
      } else {
        $("detailCover").classList.add("hidden");
        $("detailCoverPlaceholder").classList.remove("hidden");
      }

      const showAdult = !!(state.app && state.app.settings && state.app.settings.includeAdultProducts);
      const rows = [
        [t("propState"), d.stateLabel],
        [t("propTitle"), d.title],
        [t("propAuthors"), d.authors],
        [t("propDuration"), d.duration],
        [t("propUnabridged"), d.unabridged == null ? null : (d.unabridged ? t("yes") : t("no"))],
        [t("propLanguage"), d.language],
        [t("propReleaseDate"), d.releaseDate],
        [t("propNarrators"), d.narrators],
        [t("propPublisher"), d.publisher],
        [t("propSeries"), d.series],
        showAdult ? [t("propAdult"), d.adultProduct == null ? null : (d.adultProduct ? t("yes") : t("no"))] : null,
        [t("propGenres"), d.genres],
        [t("propRating"), d.averageRating],
        [t("propDelivery"), d.deliveryType],
        [t("propParts"), d.parts],
        [t("propFileSize"), d.fileSize],
        [t("propSampleRate"), d.sampleRate],
        [t("propBitRate"), d.bitRate],
        [t("propPurchaseDate"), d.purchaseDate],
      ].filter((r) => r && r[1] != null && r[1] !== "");

      $("detailPropsBody").innerHTML = rows
        .map(([k, v]) => `<tr><td>${escapeHtml(k)}</td><td>${escapeHtml(v)}</td></tr>`)
        .join("");
    } catch (err) {
      showToast(err.message, "error");
    }
  }

  // ---- Queue Table ----
  function renderQueue(items) {
    const tbody = $("tbodyQueue");
    if (!items || items.length === 0) {
      tbody.innerHTML = `<tr><td colspan="10" class="empty-cell">${escapeHtml(t("emptyQueue"))}</td></tr>`;
      $("btnRemoveQueueSelected").disabled = true;
      return;
    }

    tbody.innerHTML = items.map((item) => `
      <tr data-conv-id="${item.conversionId}" data-book-id="${item.bookId}">
        <td class="col-check">
          <input type="checkbox" class="queue-row-check" data-conv-id="${item.conversionId}" data-book-id="${item.bookId}" checked />
        </td>
        <td class="col-state" title="${escapeHtml(item.stateLabel)}">
          <img src="/icons/${escapeHtml(item.stateIcon)}" class="state-icon" alt="${escapeHtml(item.state)}" />
        </td>
        <td><strong>${escapeHtml(item.title)}</strong></td>
        <td>${escapeHtml(item.author)}</td>
        <td>${escapeHtml(item.fileSize)}</td>
        <td>${escapeHtml(item.duration)}</td>
        <td>${item.year ?? ""}</td>
        <td>${escapeHtml(item.narrator)}</td>
        <td>${escapeHtml(item.sampleRate)}</td>
        <td>${escapeHtml(item.bitRate)}</td>
      </tr>
    `).join("");

    updateQueueButtons();
  }

  function updateQueueButtons() {
    const running = !!(state.app && state.app.isRunningJob);
    const checked = document.querySelectorAll(".queue-row-check:checked");
    $("btnRemoveQueueSelected").disabled = running || checked.length === 0;
    $("btnRunJob").disabled = running || checked.length === 0 || !(state.app && state.app.activeProfile);
  }

  // ---- Profiles Modal ----
  function renderProfilesModal(appState) {
    $("chkEncryptConfig").checked = !!appState.encryptConfiguration;
    const container = $("profilesList");
    const profiles = appState.profiles || [];

    if (profiles.length === 0) {
      container.innerHTML = `<div class="muted">${escapeHtml(t("noProfilesYet"))}</div>`;
      return;
    }

    container.innerHTML = profiles.map((p) => `
      <div class="profile-card ${p.isActive ? "active" : ""}">
        <div>
          <strong>${escapeHtml(p.alias)}</strong> — <span>${escapeHtml(p.regionLabel)}</span>
          ${p.isActive ? `<span class="badge-version">${escapeHtml(t("activeBadge"))}</span>` : ""}
          <div class="profile-meta">${escapeHtml(t("accountMeta"))} ${escapeHtml(p.accountName)} · ${escapeHtml(t("deviceMeta"))} ${escapeHtml(p.deviceName)}</div>
        </div>
        <div class="inline-actions">
          ${p.isActive ? "" : `<button class="btn btn-primary btn-sm" data-profile-select="${p.id}">${escapeHtml(t("activateBtn"))}</button>`}
          <button class="btn btn-secondary btn-sm" data-profile-rename="${p.id}" data-profile-alias="${escapeHtml(p.alias)}">${escapeHtml(t("renameBtn"))}</button>
          <button class="btn btn-danger-outline btn-sm" data-profile-remove="${p.id}" data-profile-label="${escapeHtml(p.alias)} (${escapeHtml(p.region)})">${escapeHtml(t("deleteBtn"))}</button>
        </div>
      </div>
    `).join("");
  }

  function renderWizard(appState) {
    if (appState.activeProfile) {
      $("wizProfileStatus").textContent = `${t("wizConnected")} ${appState.activeProfile.alias} (${appState.activeProfile.regionLabel})`;
    } else {
      $("wizProfileStatus").textContent = t("wizNoProfile");
    }
    const s = appState.settings;
    if (s) {
      $("wizDownloadDir").textContent = s.downloadDirectory || `${t("wizNotSet")} ${s.defaultDownloadDirectory})`;
      $("chkWizExport").checked = !!s.exportToAax;
      $("btnWizPickExport").classList.toggle("hidden", !s.exportToAax);
    }
  }

  function renderAbout(appState) {
    $("aboutVersion").textContent = `Version ${appState.version}`;
    $("aboutPlatform").textContent = appState.platform || "";
    $("aboutDataDir").textContent = appState.dataDirectory || "";
    $("aboutLogDir").textContent = appState.logDirectory || "";
  }

  function showPromptModal(prompt) {
    $("promptTitle").textContent = prompt.title || t("confirmTitle");
    $("promptMessage").textContent = prompt.message || "";
    $("modalPrompt").dataset.promptId = prompt.id;
    openModal("modalPrompt");
  }

  async function saveSettings(patch) {
    try {
      const updated = await api("/api/settings", { method: "PUT", body: patch });
      renderState(updated);
      applyLibraryFilterAndRender();
    } catch (err) {
      showToast(err.message, "error");
    }
  }

  async function pickFolder(initialPath, prompt) {
    const res = await api("/api/system/pick-folder", {
      method: "POST",
      body: { initialPath, prompt },
    });
    return res.path;
  }

  async function revealInFinder(path) {
    if (!path) {
      showToast(t("toastNoFolder"), "warning");
      return;
    }
    try {
      await api("/api/system/reveal", { method: "POST", body: { path } });
    } catch (err) {
      showToast(err.message, "error");
    }
  }

  function updatePreAmazonVisibility() {
    const r = $("selNewRegion").value;
    const allow = r === "de" || r === "uk" || r === "us";
    $("lblPreAmazon").classList.toggle("hidden", !allow);
    if (!allow) $("chkPreAmazon").checked = false;
  }

  // ---- SSE Real-time Connection ----
  function connectSse() {
    if (state.eventSource) state.eventSource.close();
    const es = new EventSource("/api/events");
    state.eventSource = es;

    es.addEventListener("state", (ev) => {
      const data = JSON.parse(ev.data);
      const hadProfile = !!(state.app && state.app.activeProfile);
      renderState(data);
      if (data.activeProfile && (!hadProfile || state.books.length === 0)) {
        loadLibrary();
      }
    });

    es.addEventListener("status", (ev) => {
      const data = JSON.parse(ev.data);
      $("statusText").textContent = (!data.message || data.message === "Prêt") ? t("ready") : data.message;
      $("statusDot").classList.toggle("busy", !!data.isBusy);
    });

    es.addEventListener("progress", (ev) => {
      renderProgress(JSON.parse(ev.data));
    });

    es.addEventListener("conversion", (ev) => {
      const c = JSON.parse(ev.data);
      const row = document.querySelector(`#tbodyQueue tr[data-conv-id="${c.conversionId}"]`);
      if (row) {
        const cell = row.querySelector(".col-state");
        if (cell) {
          cell.title = c.stateLabel;
          const img = cell.querySelector("img");
          if (img) img.src = `/icons/${c.stateIcon}`;
        }
      }
      const book = state.books.find((b) => b.id === c.bookId);
      if (book) {
        book.state = c.state;
        book.stateLabel = c.stateLabel;
        book.stateIcon = c.stateIcon;
        applyLibraryFilterAndRender();
      }
    });

    es.addEventListener("libraryUpdated", () => {
      loadLibrary();
      if (state.activeDetailBookId) {
        showBookDetail(state.activeDetailBookId);
      }
    });

    es.addEventListener("toast", (ev) => {
      const tmsg = JSON.parse(ev.data);
      showToast(tmsg.message, tmsg.level || "info");
    });

    es.addEventListener("prompt", (ev) => {
      showPromptModal(JSON.parse(ev.data));
    });

    es.onerror = () => {
      $("statusDot").classList.add("offline");
      $("statusText").textContent = t("reconnecting");
    };
  }

  // ---- Wire Events ----
  function bindEvents() {
    $("btnLangToggle").addEventListener("click", () => {
      state.lang = state.lang === "fr" ? "en" : "fr";
      localStorage.setItem("blc_lang", state.lang);
      applyTranslations();
    });

    document.querySelectorAll(".tab-btn").forEach((btn) =>
      btn.addEventListener("click", () => setActiveTab(btn.dataset.tab))
    );

    document.querySelectorAll("[data-close]").forEach((btn) =>
      btn.addEventListener("click", () => {
        const target = btn.dataset.close;
        if (target === "modalWizard") state.wizardDismissed = true;
        closeModal(target);
      })
    );

    $("btnProfiles").addEventListener("click", () => openModal("modalProfiles"));
    $("btnAbout").addEventListener("click", () => openModal("modalAbout"));
    $("btnOpenWizard").addEventListener("click", () => openModal("modalWizard"));
    $("btnGoToLibrary").addEventListener("click", () => setActiveTab("library"));

    $("btnQuit").addEventListener("click", async () => {
      if (!confirm(t("quitConfirm"))) return;
      try {
        await api("/api/app/quit", { method: "POST" });
        if (state.eventSource) state.eventSource.close();
        $("statusDot").classList.add("offline");
        $("statusText").textContent = t("stopped");
        showToast(t("stoppedToast"), "info");
      } catch (err) {
        showToast(err.message, "error");
      }
    });

    // Settings
    $("selQuality").addEventListener("change", (e) => saveSettings({ downloadQuality: e.target.value }));
    $("selSort").addEventListener("change", (e) => saveSettings({ initialSorting: e.target.value }));
    $("chkAutoRefresh").addEventListener("change", (e) => saveSettings({ autoRefresh: e.target.checked }));
    $("chkAutoUpdate").addEventListener("change", (e) => saveSettings({ autoUpdateLibrary: e.target.checked }));
    $("chkMultiPart").addEventListener("change", (e) => saveSettings({ multiPartDownload: e.target.checked }));
    $("chkAdult").addEventListener("change", (e) => saveSettings({ includeAdultProducts: e.target.checked }));
    $("chkHideUnavail").addEventListener("change", (e) => saveSettings({ hideUnavailableProducts: e.target.checked }));
    $("chkKeepEncrypted").addEventListener("change", (e) => saveSettings({ keepEncryptedFiles: e.target.checked }));
    $("chkExportAax").addEventListener("change", (e) => saveSettings({ exportToAax: e.target.checked }));
    $("selAlbumFormat").addEventListener("change", (e) => saveSettings({ albumOutputFormat: e.target.value }));
    $("txtAlbumDir").addEventListener("change", (e) => saveSettings({ albumOutputDirectory: e.target.value }));
    $("chkAutoImportMusic").addEventListener("change", (e) => saveSettings({ autoImportToMusicApp: e.target.checked }));

    $("txtDownloadDir").addEventListener("change", (e) => saveSettings({ downloadDirectory: e.target.value }));
    $("txtExportDir").addEventListener("change", (e) => saveSettings({ exportDirectory: e.target.value }));

    $("btnPickDownloadDir").addEventListener("click", async () => {
      const chosen = await pickFolder($("txtDownloadDir").value, t("pickDownloadPrompt"));
      if (chosen) await saveSettings({ downloadDirectory: chosen });
    });
    $("btnPickAlbumDir").addEventListener("click", async () => {
      const chosen = await pickFolder(
        $("txtAlbumDir").value || $("txtDownloadDir").value,
        t("pickAlbumPrompt")
      );
      if (chosen) await saveSettings({ albumOutputDirectory: chosen });
    });
    $("btnPickExportDir").addEventListener("click", async () => {
      const chosen = await pickFolder($("txtExportDir").value, t("pickExportPrompt"));
      if (chosen) await saveSettings({ exportDirectory: chosen });
    });

    $("btnRevealDownloadDir").addEventListener("click", () => revealInFinder($("txtDownloadDir").value));
    $("btnRevealAlbumDir").addEventListener("click", () =>
      revealInFinder($("txtAlbumDir").value || $("txtDownloadDir").value)
    );
    $("btnRevealExportDir").addEventListener("click", () => revealInFinder($("txtExportDir").value));
    $("btnRevealDataDir").addEventListener("click", () => revealInFinder(state.app?.dataDirectory));
    $("btnRevealLogDir").addEventListener("click", () => revealInFinder(state.app?.logDirectory));

    $("btnDetailConvertAlbum").addEventListener("click", async () => {
      if (!state.activeDetailBookId) return;
      try {
        const updated = await api(`/api/library/${state.activeDetailBookId}/convert-album`, { method: "POST" });
        renderState(updated);
      } catch (err) {
        showToast(err.message, "error");
      }
    });
    $("btnDetailRevealAlbum").addEventListener("click", () => revealInFinder(state.activeDetailAlbumPath));
    $("btnDetailOpenMusic").addEventListener("click", async () => {
      if (!state.activeDetailAlbumPath) return;
      try {
        await api("/api/system/open-music", { method: "POST", body: { path: state.activeDetailAlbumPath } });
      } catch (err) {
        showToast(err.message, "error");
      }
    });

    // Library search & sorting
    $("txtLibrarySearch").addEventListener("input", applyLibraryFilterAndRender);

    document.querySelectorAll("#tblLibrary th.sortable").forEach((th) => {
      th.addEventListener("click", () => {
        const key = th.dataset.sort;
        if (state.sortKey === key) state.sortDir *= -1;
        else { state.sortKey = key; state.sortDir = 1; }

        document.querySelectorAll("#tblLibrary th.sortable").forEach((h) =>
          h.classList.remove("sort-asc", "sort-desc")
        );
        th.classList.add(state.sortDir === 1 ? "sort-asc" : "sort-desc");
        applyLibraryFilterAndRender();
      });
    });

    $("chkSelectAllLib").addEventListener("change", (e) => {
      if (e.target.checked) {
        state.filteredBooks.filter((b) => b.selectable).forEach((b) => state.selectedLibIds.add(b.id));
      } else {
        state.filteredBooks.forEach((b) => state.selectedLibIds.delete(b.id));
      }
      applyLibraryFilterAndRender();
    });

    $("tbodyLibrary").addEventListener("click", (e) => {
      const chk = e.target.closest(".lib-row-check");
      if (chk) {
        const id = Number(chk.dataset.bookId);
        if (chk.checked) state.selectedLibIds.add(id);
        else state.selectedLibIds.delete(id);
        updateLibrarySelectionButtons();
        return;
      }
      const tr = e.target.closest("tr[data-book-id]");
      if (tr) {
        showBookDetail(Number(tr.dataset.bookId));
      }
    });

    $("btnAddSelected").addEventListener("click", async () => {
      try {
        const ids = Array.from(state.selectedLibIds);
        const updated = await api("/api/queue/add", { method: "POST", body: { bookIds: ids } });
        renderState(updated);
      } catch (err) {
        showToast(err.message, "error");
      }
    });

    $("btnRemSelected").addEventListener("click", async () => {
      try {
        const ids = Array.from(state.selectedLibIds);
        const updated = await api("/api/queue/remove", { method: "POST", body: { bookIds: ids } });
        renderState(updated);
      } catch (err) {
        showToast(err.message, "error");
      }
    });

    $("btnRemAll").addEventListener("click", async () => {
      try {
        const updated = await api("/api/queue/clear", { method: "POST" });
        renderState(updated);
      } catch (err) {
        showToast(err.message, "error");
      }
    });

    // Resync
    $("btnResync").addEventListener("click", () => openModal("modalResync"));
    $("btnResyncIncremental").addEventListener("click", async () => {
      closeModal("modalResync");
      try {
        const res = await api("/api/library/resync", { method: "POST", body: { fullResync: false } });
        state.books = res.books || [];
        renderState(res.state);
        applyLibraryFilterAndRender();
        showToast(t("toastLibUpdated"), "success");
      } catch (err) {
        showToast(err.message, "error");
      }
    });
    $("btnResyncFull").addEventListener("click", async () => {
      closeModal("modalResync");
      try {
        const res = await api("/api/library/resync", { method: "POST", body: { fullResync: true } });
        state.books = res.books || [];
        renderState(res.state);
        applyLibraryFilterAndRender();
        showToast(t("toastFullResyncDone"), "success");
      } catch (err) {
        showToast(err.message, "error");
      }
    });

    // Queue actions
    $("chkSelectAllQueue").addEventListener("change", (e) => {
      document.querySelectorAll(".queue-row-check").forEach((c) => { c.checked = e.target.checked; });
      updateQueueButtons();
    });

    $("tbodyQueue").addEventListener("change", (e) => {
      if (e.target.classList.contains("queue-row-check")) updateQueueButtons();
    });

    $("btnRemoveQueueSelected").addEventListener("click", async () => {
      const bookIds = Array.from(document.querySelectorAll(".queue-row-check:checked"))
        .map((c) => Number(c.dataset.bookId));
      try {
        const updated = await api("/api/queue/remove", { method: "POST", body: { bookIds } });
        renderState(updated);
      } catch (err) {
        showToast(err.message, "error");
      }
    });

    $("btnRunJob").addEventListener("click", async () => {
      const convIds = Array.from(document.querySelectorAll(".queue-row-check:checked"))
        .map((c) => Number(c.dataset.convId));
      try {
        const updated = await api("/api/queue/run", { method: "POST", body: { conversionIds: convIds } });
        renderState(updated);
      } catch (err) {
        showToast(err.message, "error");
      }
    });

    $("btnAbortJob").addEventListener("click", async () => {
      try {
        const updated = await api("/api/queue/abort", { method: "POST" });
        renderState(updated);
      } catch (err) {
        showToast(err.message, "error");
      }
    });

    // Profiles modal interactions
    $("selNewRegion").addEventListener("change", updatePreAmazonVisibility);
    updatePreAmazonVisibility();

    $("btnGenLoginUrl").addEventListener("click", async () => {
      try {
        const res = await api("/api/profiles/auth-url", {
          method: "POST",
          body: {
            region: $("selNewRegion").value,
            preAmazon: $("chkPreAmazon").checked,
          },
        });
        if (res.existingAccountsInRegion && res.existingAccountsInRegion.length > 0) {
          showToast(
            `${t("toastExistingAccounts")} (${res.existingAccountsInRegion.join(", ")}).`,
            "warning"
          );
        }
        $("txtGeneratedUrl").value = res.loginUrl;
        $("txtGeneratedUrl").classList.remove("hidden");
        $("lnkOpenLoginUrl").href = res.loginUrl;
        $("lnkOpenLoginUrl").classList.remove("hidden");
        $("btnCopyLoginUrl").classList.remove("hidden");
        $("loginInstructions").classList.remove("hidden");
        $("pasteUrlRow").classList.remove("hidden");
      } catch (err) {
        showToast(err.message, "error");
      }
    });

    $("btnCopyLoginUrl").addEventListener("click", async () => {
      try {
        await navigator.clipboard.writeText($("txtGeneratedUrl").value);
        showToast(t("toastLinkCopied"), "info");
      } catch {
        $("txtGeneratedUrl").select();
        document.execCommand("copy");
        showToast(t("toastLinkCopied"), "info");
      }
    });

    $("btnCompleteLogin").addEventListener("click", async () => {
      const responseUrl = $("txtFinalRedirectUrl").value.trim();
      const alias = $("txtNewAlias").value.trim();
      if (!responseUrl) {
        showToast(t("toastPasteFirst"), "warning");
        return;
      }
      $("btnCompleteLogin").disabled = true;
      try {
        const res = await api("/api/profiles/complete-login", {
          method: "POST",
          body: { responseUrl, alias },
        });
        showToast(res.message, res.success ? "success" : "error");
        if (res.success) {
          $("txtFinalRedirectUrl").value = "";
          $("txtNewAlias").value = "";
          $("txtGeneratedUrl").classList.add("hidden");
          $("lnkOpenLoginUrl").classList.add("hidden");
          $("btnCopyLoginUrl").classList.add("hidden");
          $("loginInstructions").classList.add("hidden");
          $("pasteUrlRow").classList.add("hidden");
          const fresh = await api("/api/state");
          renderState(fresh);
          await loadLibrary();
        }
      } catch (err) {
        showToast(err.message, "error");
      } finally {
        $("btnCompleteLogin").disabled = false;
      }
    });

    $("profilesList").addEventListener("click", async (e) => {
      const selBtn = e.target.closest("[data-profile-select]");
      if (selBtn) {
        try {
          const updated = await api("/api/profiles/select", {
            method: "POST",
            body: { id: Number(selBtn.dataset.profileSelect) },
          });
          renderState(updated);
          await loadLibrary();
          showToast(t("toastProfileActivated"), "success");
        } catch (err) {
          showToast(err.message, "error");
        }
        return;
      }

      const renBtn = e.target.closest("[data-profile-rename]");
      if (renBtn) {
        const current = renBtn.dataset.profileAlias || "";
        const nextAlias = prompt(t("promptRename"), current);
        if (!nextAlias || nextAlias.trim() === current) return;
        try {
          const updated = await api("/api/profiles/rename", {
            method: "POST",
            body: { id: Number(renBtn.dataset.profileRename), alias: nextAlias.trim() },
          });
          renderState(updated);
          showToast(t("toastAliasUpdated"), "success");
        } catch (err) {
          showToast(err.message, "error");
        }
        return;
      }

      const delBtn = e.target.closest("[data-profile-remove]");
      if (delBtn) {
        if (!confirm(`${t("confirmDeleteProfile")} ${delBtn.dataset.profileLabel} ?`)) return;
        try {
          const res = await api(`/api/profiles/${delBtn.dataset.profileRemove}`, { method: "DELETE" });
          renderState(res.state);
          await loadLibrary();
          showToast(res.message, res.success ? "success" : "error");
        } catch (err) {
          showToast(err.message, "error");
        }
      }
    });

    $("chkEncryptConfig").addEventListener("change", async (e) => {
      if (!e.target.checked) {
        if (!confirm(t("confirmDisableEncrypt"))) {
          e.target.checked = true;
          return;
        }
      }
      try {
        const updated = await api("/api/profiles/encryption", {
          method: "POST",
          body: { encrypt: e.target.checked },
        });
        renderState(updated);
      } catch (err) {
        showToast(err.message, "error");
      }
    });

    // Wizard actions
    $("btnWizProfile").addEventListener("click", () => {
      closeModal("modalWizard");
      openModal("modalProfiles");
    });

    $("btnWizDefaultDl").addEventListener("click", async () => {
      const defDir = state.app?.settings?.defaultDownloadDirectory;
      if (defDir) {
        await saveSettings({ downloadDirectory: defDir });
        showToast(`${t("toastFolderSet")} ${defDir}`, "success");
      }
    });

    $("btnWizPickDl").addEventListener("click", async () => {
      const chosen = await pickFolder(
        state.app?.settings?.downloadDirectory || state.app?.settings?.defaultDownloadDirectory,
        t("pickDownloadPrompt")
      );
      if (chosen) await saveSettings({ downloadDirectory: chosen });
    });

    $("chkWizExport").addEventListener("change", async (e) => {
      await saveSettings({ exportToAax: e.target.checked });
    });

    $("btnWizPickExport").addEventListener("click", async () => {
      const chosen = await pickFolder(
        state.app?.settings?.exportDirectory || state.app?.settings?.defaultExportDirectory,
        t("pickExportPrompt")
      );
      if (chosen) await saveSettings({ exportDirectory: chosen });
    });

    $("btnWizFinish").addEventListener("click", async () => {
      state.wizardDismissed = true;
      if (state.app?.settings && state.app.settings.exportToAax == null) {
        await saveSettings({ exportToAax: false });
      }
      closeModal("modalWizard");
    });

    // Prompt responses (CheckUpdateFilesAndState)
    async function answerPrompt(choice) {
      const id = $("modalPrompt").dataset.promptId;
      closeModal("modalPrompt");
      if (!id) return;
      try {
        await api(`/api/prompts/${encodeURIComponent(id)}/respond`, {
          method: "POST",
          body: { choice },
        });
      } catch (err) {
        showToast(err.message, "error");
      }
    }
    $("btnPromptYes").addEventListener("click", () => answerPrompt("yes"));
    $("btnPromptNo").addEventListener("click", () => answerPrompt("no"));
    $("btnPromptCancel").addEventListener("click", () => answerPrompt("cancel"));
  }

  // ---- Init ----
  async function init() {
    bindEvents();
    applyTranslations();
    connectSse();
    try {
      const initialState = await api("/api/state");
      renderState(initialState);
      if (initialState.activeProfile) {
        await loadLibrary();
      }
    } catch (err) {
      showToast(`${t("toastServerUnreachable")} ${err.message}`, "error");
    }
  }

  document.addEventListener("DOMContentLoaded", init);
})();
