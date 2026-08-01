#!/bin/bash
# Installerer TrønderTV Videosammenligning
set -e

INSTALL_DIR="$HOME/.local/bin"
DESKTOP_DIR="$HOME/.local/share/applications"
APP_NAME="videosammenligning"

echo "=== TrønderTV Videosammenligning - Installasjon ==="
echo ""

# Sjekk at VLC er installert
if ! dpkg -l | grep -q libvlc5; then
    echo "FEIL: libvlc5 er ikke installert. Kjør:"
    echo "  sudo apt-get install -y vlc"
    exit 1
fi

# Kopier programfil
mkdir -p "$INSTALL_DIR"
SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
cp "$SCRIPT_DIR/bin/Release/net8.0/linux-x64/publish/VideoSammenligning" "$INSTALL_DIR/$APP_NAME"
chmod +x "$INSTALL_DIR/$APP_NAME"

# Lag .desktop-fil
mkdir -p "$DESKTOP_DIR"
cat > "$DESKTOP_DIR/videosammenligning.desktop" << EOF
[Desktop Entry]
Name=TrønderTV Videosammenligning
Comment=Sammenlign to videoer side ved side med synkronisert avspilling
Exec=$INSTALL_DIR/$APP_NAME
Type=Application
Categories=AudioVideo;Video;
Terminal=false
EOF

echo "Installert til: $INSTALL_DIR/$APP_NAME"
echo "Skrivebordsfil: $DESKTOP_DIR/videosammenligning.desktop"
echo ""
echo "Du kan nå kjøre appen med:"
echo "  $APP_NAME"
echo ""
echo "Eller finn den i programmenyjen som 'TrønderTV Videosammenligning'"
