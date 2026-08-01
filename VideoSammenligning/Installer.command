#!/bin/bash
# TronderTV Videosammenligning - Installasjon
# Dobbeltklikk pa denne filen for a installere appen.

clear
echo "======================================"
echo "  TronderTV Videosammenligning"
echo "  Installasjon for macOS"
echo "======================================"
echo ""

# Finn mappen dette scriptet ligger i
SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
APP_NAME="TronderTV Videosammenligning"
APP_PATH="$SCRIPT_DIR/${APP_NAME}.app"
DEST="/Applications/${APP_NAME}.app"

if [ ! -d "$APP_PATH" ]; then
    echo "FEIL: Finner ikke ${APP_NAME}.app"
    echo "Sjekk at appen ligger i samme mappe som dette scriptet."
    echo ""
    read -p "Trykk Enter for a lukke..." dummy
    exit 1
fi

echo "Installerer ${APP_NAME}..."
echo ""

# Fjern karantene-attributt
xattr -cr "$APP_PATH" 2>/dev/null

# Signer appen
codesign --force --deep -s - "$APP_PATH" 2>/dev/null

# Kopier til Applications
rm -rf "$DEST"
cp -R "$APP_PATH" "$DEST"

# Signer igjen etter kopiering
xattr -cr "$DEST" 2>/dev/null
codesign --force --deep -s - "$DEST" 2>/dev/null

echo "Appen er installert i Programmer-mappen!"
echo ""
echo "Starter appen..."
open "$DEST"
echo ""
echo "Du kan lukke dette vinduet."
read -p "Trykk Enter for a lukke..." dummy
