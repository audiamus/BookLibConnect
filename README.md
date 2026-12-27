# Book Lib Connect
A standalone Audible downloader and decrypter

[![GitHub All Releases](https://img.shields.io/github/downloads/audiamus/BookLibConnect/total)](https://github.com/audiamus/BookLibConnect/releases) [![GitHub](https://img.shields.io/github/license/audiamus/BookLibConnect)](https://github.com/audiamus/BookLibConnect/blob/main/LICENSE) [![](https://img.shields.io/badge/platform-Windows-blue)](http://microsoft.com/windows) [![](https://img.shields.io/badge/language-C%23-blue)](http://csharp.net/) [![GitHub release (latest by date)](https://img.shields.io/github/v/release/audiamus/BookLibConnect)](https://github.com/audiamus/BookLibConnect/releases/latest)

![](res/mainwnd.png?raw=true)

![](res/libwnd.png?raw=true)

Book Lib Connect is an Audible downloader app. 

<small>Originally, it was conceived as a temporary or preview project, with its features intended to be integrated into some future AAX Audible Converter 2. However, after several years of sustained popularity, Book Lib Connect now appears set to remain an independent product for the foreseeable future.</small>

_**Note:** Books downloaded with Book Lib Connect and exported for [AAX Audio Converter](https://github.com/audiamus/AaxAudioConverter) do not need a classic activation code. If AAX Audio Converter asks or one, any dummy code will do._ 

## Features
- **Free** and **Open Source** software. 
- Direct download from the Audible server.
- Sign-in via standard web browser to register a _device_, app will not see user’s credentials.
- Lists your book library and lets you select titles for download.
- Downloads your books and converts to plain .m4b files.
- Detailed progress monitoring.
- Optionally exports as .aax files for [AAX Audio Converter](https://github.com/audiamus/AaxAudioConverter) compatibility.
- PDF user manual included.


## Download
Windows setup package version 0.14.1, English, with manual:

**[BookLibConnect-0.14.1-Setup.exe](https://github.com/audiamus/BookLibConnect/releases/download/v0.14.1/BookLibConnect-0.14.1-Setup.exe)**

## Feedback
Use the [Discussions](https://github.com/audiamus/BookLibConnect/discussions) and [Issues](https://github.com/audiamus/BookLibConnect/issues) sections. 
Be cautious with uploading log files to these sections as they may contain sensitive data.   

## Dependencies
Book Lib Connect will run on Windows 64bit and macOS (Apple Silicon `arm64` & Intel `x64`).

### Windows
The Windows desktop application requires .Net 8 64 bit to be installed. On Windows 10/11 systems this should normally be the case, if the system is kept up to date.
If not, the app will prompt you for downloading .Net 8 and open the link in your default web browser. From the many options, pick 
**.Net 8 Runtime x64 for _Windows desktop_**.

### macOS Support
The macOS edition (`src/BookLibConnect.mac.sln` + `src/Connect.app.web.core`) runs the full C#/.NET core engine (Audible OAuth, SQLite library database, in-process `AAXClean` `.aaxc` → `.m4b` decryption, automatic Apple Music-compatible `.m4a`/`.mp3` chapter album output via `ffmpeg` while keeping `.m4b`, and `.aax` export) behind a local web server bound strictly to `127.0.0.1` that opens automatically in your default browser.

#### Prerequisites
Install the .NET SDK (and `ffmpeg` for automatic `.m4a` / `.mp3` album output) via Homebrew:
```bash
brew install dotnet ffmpeg
```

#### Build & Launch `BookLibConnect.app`
```bash
./scripts/build-macos-app.sh
open dist/BookLibConnect.app
```
The generated `dist/BookLibConnect.app` bundle is self-contained (native `osx-arm64` on Apple Silicon or `osx-x64` on Intel) and can be moved to `/Applications`. Re-opening the app while it is already running simply opens the active browser UI. Use the **Quitter** button in the top-right corner of the web interface to shut down the local server cleanly.

#### Run directly with `dotnet`
```bash
dotnet run --project src/Connect.app.web.core/Connect.app.web.core.csproj
```
Optional flags: `--no-browser`, `--port <number>`, `--self-test`.

#### Data & Output Locations on macOS
- Configuration, SQLite database, cover images & logs: `~/Library/Application Support/audiamus/BookLibConnect/` (or `~/.local/share/audiamus/BookLibConnect/` depending on .NET environment)
- Default downloads & exports: `~/Music/Audible/Download` and `~/Music/Audible/Export` (selectable via native Finder dialog)

## Acknowledgments
- [mkb79](https://github.com/mkb79/Audible) for his Python library which served as the reference implementation of the Audible API to me, straightforward and easy to follow. 
- [Mbucari](https://github.com/Mbucari/AAXClean) for his Audible decryption library in C#. While recent FFmpeg releases can also do it, it is much more convenient to have an in-process solution.
- [rmcrackan](https://github.com/rmcrackan/AudibleApi) for _the other_ C# implementation of an Audible client library, absolutely worth the occasional side glance.


## Anti-Piracy Notice
Note that this software does not ‘crack’ the DRM or circumvent it in any other way. The application applies account and book specific keys, retrieved directly from the Audible server via the user’s personal account, to decrypt the audiobook in the same manner as the official audiobook playing software does. 
Please only use this application for gaining full access to your own audiobooks for archiving/conversion/convenience. De-DRMed audiobooks must not be uploaded to open servers, torrents, or other methods of mass distribution. No help will be given to people doing such things. Authors, retailers and publishers all need to make a living, so that they can continue to produce audiobooks for us to listen to and enjoy.

(*This blurb is borrowed from https://github.com/KrumpetPirate/AAXtoMP3 and https://apprenticealf.wordpress.com/*). 