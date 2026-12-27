#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"

if ! command -v dotnet >/dev/null 2>&1; then
  for candidate in /opt/homebrew/bin /opt/homebrew/opt/dotnet/bin "$HOME/.dotnet"; do
    if [ -x "$candidate/dotnet" ]; then
      export PATH="$candidate:$PATH"
      break
    fi
  done
fi

if ! command -v dotnet >/dev/null 2>&1; then
  echo "Erreur : SDK .NET introuvable. Installez-le via 'brew install dotnet'." >&2
  exit 1
fi

if [ -z "${DOTNET_ROOT:-}" ] && [ -d "/opt/homebrew/opt/dotnet/libexec" ]; then
  export DOTNET_ROOT="/opt/homebrew/opt/dotnet/libexec"
fi

ARCH="$(uname -m)"
if [ -n "${RID:-}" ]; then
  TARGET_RID="$RID"
elif [ "$ARCH" = "arm64" ]; then
  TARGET_RID="osx-arm64"
else
  TARGET_RID="osx-x64"
fi

WEB_PROJ="$REPO_ROOT/src/Connect.app.web.core/Connect.app.web.core.csproj"
ODT_MANUAL="$REPO_ROOT/src/Connect.app.gui.core/BookLibConnect.odt"
HTML_MANUAL="$REPO_ROOT/src/Connect.app.web.core/wwwroot/manual.html"
ICON_SRC="$REPO_ROOT/src/Connect.app.gui.core/Resources/audio.png"

APP_DIR="$REPO_ROOT/dist/BookLibConnect.app"
CONTENTS_DIR="$APP_DIR/Contents"
MACOS_DIR="$CONTENTS_DIR/MacOS"
PUBLISH_DIR="$MACOS_DIR/app"
RESOURCES_DIR="$CONTENTS_DIR/Resources"

echo "==> Build BookLibConnect.app pour $TARGET_RID"

if command -v pandoc >/dev/null 2>&1 && [ -f "$ODT_MANUAL" ]; then
  echo "==> Conversion du manuel utilisateur (ODT -> HTML)"
  mkdir -p "$(dirname "$HTML_MANUAL")"
  pandoc -s --metadata title="Book Lib Connect — Manuel utilisateur" "$ODT_MANUAL" -o "$HTML_MANUAL"
fi

rm -rf "$APP_DIR"
mkdir -p "$PUBLISH_DIR" "$RESOURCES_DIR"

echo "==> Publication .NET autonome ($TARGET_RID)"
dotnet publish "$WEB_PROJ" \
  -c Release \
  -r "$TARGET_RID" \
  --self-contained true \
  -p:PublishTrimmed=false \
  -o "$PUBLISH_DIR"

echo "==> Génération de l'icône macOS (.icns)"
TMP_ICON_DIR="$(mktemp -d)"
trap 'rm -rf "$TMP_ICON_DIR"' EXIT
ICONSET_DIR="$TMP_ICON_DIR/BookLibConnect.iconset"
mkdir -p "$ICONSET_DIR"

for size in 16 32 128 256 512; do
  sips -z "$size" "$size" "$ICON_SRC" --out "$ICONSET_DIR/icon_${size}x${size}.png" >/dev/null
  double=$((size * 2))
  sips -z "$double" "$double" "$ICON_SRC" --out "$ICONSET_DIR/icon_${size}x${size}@2x.png" >/dev/null
done
iconutil -c icns "$ICONSET_DIR" -o "$RESOURCES_DIR/BookLibConnect.icns"

echo "==> Écriture de Contents/Info.plist et du lanceur"
cat > "$CONTENTS_DIR/Info.plist" << 'EOF'
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleName</key>
  <string>Book Lib Connect</string>
  <key>CFBundleDisplayName</key>
  <string>Book Lib Connect</string>
  <key>CFBundleIdentifier</key>
  <string>com.audiamus.booklibconnect</string>
  <key>CFBundleVersion</key>
  <string>0.14.1</string>
  <key>CFBundleShortVersionString</key>
  <string>0.14.1</string>
  <key>CFBundlePackageType</key>
  <string>APPL</string>
  <key>CFBundleExecutable</key>
  <string>BookLibConnectLauncher</string>
  <key>CFBundleIconFile</key>
  <string>BookLibConnect</string>
  <key>LSMinimumSystemVersion</key>
  <string>12.0</string>
  <key>NSHighResolutionCapable</key>
  <true/>
  <key>LSUIElement</key>
  <true/>
</dict>
</plist>
EOF

cat > "$MACOS_DIR/BookLibConnectLauncher" << 'EOF'
#!/usr/bin/env bash
set -euo pipefail

DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
LOG_DIR="$HOME/Library/Application Support/audiamus/BookLibConnect/log"
mkdir -p "$LOG_DIR"

exec "$DIR/app/BookLibConnect" "$@" >> "$LOG_DIR/launcher.log" 2>&1
EOF
chmod +x "$MACOS_DIR/BookLibConnectLauncher"

echo "==> Signature ad-hoc macOS"
codesign --force --deep --sign - "$APP_DIR"

echo "==> Bundle généré avec succès : $APP_DIR"
echo "    Lancez l'application avec : open \"$APP_DIR\""
