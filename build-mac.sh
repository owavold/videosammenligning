#!/bin/bash
# Bygger macOS .app-bundle for TronderTV Videosammenligning
# Laster ned VLC-bibliotekene og bundler dem i appen
set -e

ARCH="${1:-arm64}"  # arm64 (Apple Silicon) eller x64 (Intel)
APP_NAME="TronderTV Videosammenligning"
BUNDLE_DIR="dist/${APP_NAME}.app"
PUBLISH_DIR="bin/Release/net8.0/osx-${ARCH}/publish"
VLC_CACHE_DIR="vlc-macos-cache"
VLC_VERSION="3.0.21"

# --- Last ned VLC for macOS (universal binary) ---
download_vlc() {
    if [ -d "$VLC_CACHE_DIR/VLC.app" ]; then
        echo "Bruker cached VLC.app fra $VLC_CACHE_DIR/"
        return
    fi

    echo "Laster ned VLC ${VLC_VERSION} for macOS..."
    mkdir -p "$VLC_CACHE_DIR"

    VLC_DMG="$VLC_CACHE_DIR/vlc.dmg"
    VLC_URL="https://get.videolan.org/vlc/${VLC_VERSION}/macosx/vlc-${VLC_VERSION}-universal.dmg"

    if ! [ -f "$VLC_DMG" ]; then
        curl -L -o "$VLC_DMG" "$VLC_URL"
    fi

    # Pakk ut DMG (fungerer på Linux med 7z, på macOS med hdiutil)
    if command -v hdiutil &>/dev/null; then
        # macOS
        MOUNT_POINT=$(mktemp -d)
        hdiutil attach "$VLC_DMG" -mountpoint "$MOUNT_POINT" -nobrowse -quiet
        cp -R "$MOUNT_POINT/VLC.app" "$VLC_CACHE_DIR/"
        hdiutil detach "$MOUNT_POINT" -quiet
    elif command -v 7z &>/dev/null; then
        # Linux - pakk ut DMG med 7z
        cd "$VLC_CACHE_DIR"
        7z x -y "vlc.dmg" > /dev/null 2>&1 || true
        # 7z pakker ut DMG i flere steg
        if [ -d "VLC media player/VLC.app" ]; then
            mv "VLC media player/VLC.app" .
            rm -rf "VLC media player"
        elif [ -f "4.hfs" ]; then
            7z x -y "4.hfs" > /dev/null 2>&1 || true
            if [ -d "VLC media player/VLC.app" ]; then
                mv "VLC media player/VLC.app" .
                rm -rf "VLC media player"
            fi
            rm -f *.hfs
        fi
        rm -f "[TOC].xml" 2>/dev/null || true
        cd ..
    else
        echo "FEIL: Trenger enten 'hdiutil' (macOS) eller '7z' (Linux: sudo apt install p7zip-full) for å pakke ut VLC DMG"
        exit 1
    fi

    if [ ! -d "$VLC_CACHE_DIR/VLC.app" ]; then
        echo "FEIL: Klarte ikke pakke ut VLC.app fra DMG"
        echo "Innhold i $VLC_CACHE_DIR:"
        ls -la "$VLC_CACHE_DIR/"
        exit 1
    fi

    echo "VLC.app lastet ned og pakket ut OK"
}

# --- Publiser .NET-appen ---
if [ ! -d "$PUBLISH_DIR" ]; then
    echo "Publiserer for osx-${ARCH}..."
    dotnet publish -c Release -r "osx-${ARCH}" --self-contained true -p:PublishSingleFile=false
fi

# --- Last ned VLC ---
download_vlc

echo "Bygger ${APP_NAME}.app for ${ARCH}..."

# Opprett .app-struktur
rm -rf "$BUNDLE_DIR"
mkdir -p "$BUNDLE_DIR/Contents/MacOS"
mkdir -p "$BUNDLE_DIR/Contents/Resources"

# Kopier publiserte filer
cp -R "$PUBLISH_DIR/"* "$BUNDLE_DIR/Contents/MacOS/"

# --- Bundle VLC-bibliotekene ---
echo "Bundler VLC-biblioteker..."
VLC_LIB_SRC="$VLC_CACHE_DIR/VLC.app/Contents/MacOS/lib"
VLC_PLUGINS_SRC="$VLC_CACHE_DIR/VLC.app/Contents/MacOS/plugins"
DEST_LIB="$BUNDLE_DIR/Contents/MacOS/lib"

mkdir -p "$DEST_LIB"

# Kopier libvlc og libvlccore
cp "$VLC_LIB_SRC/libvlc.dylib" "$DEST_LIB/" 2>/dev/null || \
    cp "$VLC_LIB_SRC/libvlc.5.dylib" "$DEST_LIB/libvlc.dylib"
cp "$VLC_LIB_SRC/libvlccore.dylib" "$DEST_LIB/" 2>/dev/null || \
    cp "$VLC_LIB_SRC/libvlccore.9.dylib" "$DEST_LIB/libvlccore.dylib"

# Kopier plugins-mappen. Den MA ligge som soskenmappe til lib/, slik VLC.app
# selv gjor det - libvlc finner plugins relativt til libvlccore, og appen
# krasjer ved oppstart hvis mappen ligger inne i lib/.
if [ -d "$VLC_PLUGINS_SRC" ]; then
    cp -R "$VLC_PLUGINS_SRC" "$BUNDLE_DIR/Contents/MacOS/plugins"
fi

# Fjern den ubrukelige x64-only libvlc.dylib fra NuGet-pakken
rm -f "$BUNDLE_DIR/Contents/MacOS/libvlc.dylib"

echo "VLC-biblioteker bundlet: $(du -sh "$DEST_LIB" | cut -f1)"

# Sett kjørbar
chmod +x "$BUNDLE_DIR/Contents/MacOS/VideoSammenligning"

# Info.plist
cat > "$BUNDLE_DIR/Contents/Info.plist" << 'PLIST'
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleName</key>
    <string>TronderTV Videosammenligning</string>
    <key>CFBundleDisplayName</key>
    <string>TronderTV Videosammenligning</string>
    <key>CFBundleIdentifier</key>
    <string>no.trondertv.videosammenligning</string>
    <key>CFBundleVersion</key>
    <string>1.0.0</string>
    <key>CFBundleShortVersionString</key>
    <string>1.0.0</string>
    <key>CFBundleExecutable</key>
    <string>VideoSammenligning</string>
    <key>CFBundlePackageType</key>
    <string>APPL</string>
    <key>LSMinimumSystemVersion</key>
    <string>11.0</string>
    <key>NSHighResolutionCapable</key>
    <true/>
    <key>CFBundleDocumentTypes</key>
    <array>
        <dict>
            <key>CFBundleTypeName</key>
            <string>Video</string>
            <key>CFBundleTypeExtensions</key>
            <array>
                <string>mp4</string>
                <string>mkv</string>
                <string>avi</string>
                <string>mov</string>
                <string>webm</string>
            </array>
            <key>CFBundleTypeRole</key>
            <string>Viewer</string>
        </dict>
    </array>
</dict>
</plist>
PLIST

# Legg installasjonsskriptet ved siden av appen sa det folger med i zip-en
cp Installer.command dist/
chmod +x dist/Installer.command

echo ""
echo "Ferdig: $BUNDLE_DIR"
echo ""
echo "For a lage DMG (krever hdiutil, kun pa macOS):"
echo "  hdiutil create -volname 'TronderTV Videosammenligning' -srcfolder '$BUNDLE_DIR' -ov -format UDZO 'dist/VideoSammenligning-macOS-${ARCH}.dmg'"
echo ""
echo "Eller zip det:"
echo "  cd dist && zip -r 'VideoSammenligning-macOS-${ARCH}.zip' '${APP_NAME}.app'"
