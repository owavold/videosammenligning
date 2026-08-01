#!/bin/bash
# Bygger TronderTV Videosammenligning for alle plattformer
set -e

echo "=== TronderTV Videosammenligning - Bygg for alle plattformer ==="
echo ""

mkdir -p dist

# --- Windows ---
echo "[1/4] Bygger for Windows (x64)..."
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -v quiet
cd bin/Release/net8.0/win-x64/publish
zip -r ../../../../../dist/VideoSammenligning-Windows-x64.zip . -q
cd ../../../../..
echo "  -> dist/VideoSammenligning-Windows-x64.zip"
echo "  -> For installasjonsprogram: kompiler installer-win.iss med Inno Setup (gratis, Windows)"
echo ""

# --- macOS (universal - VLC er universal binary) ---
echo "[2/4] Bygger for macOS (Intel x64)..."
rm -rf bin/Release/net8.0/osx-x64/publish
dotnet publish -c Release -r osx-x64 --self-contained true -p:PublishSingleFile=false -v quiet
bash build-mac.sh x64
cd dist
zip -r "VideoSammenligning-macOS-x64.zip" "Installer.command" "TronderTV Videosammenligning.app" -q
rm -rf "TronderTV Videosammenligning.app"
cd ..
echo "  -> dist/VideoSammenligning-macOS-x64.zip"
echo ""

echo "[3/4] Bygger for macOS (Apple Silicon arm64)..."
rm -rf bin/Release/net8.0/osx-arm64/publish
dotnet publish -c Release -r osx-arm64 --self-contained true -p:PublishSingleFile=false -v quiet
bash build-mac.sh arm64
cd dist
zip -r "VideoSammenligning-macOS-arm64.zip" "Installer.command" "TronderTV Videosammenligning.app" -q
rm -rf "TronderTV Videosammenligning.app"
cd ..
echo "  -> dist/VideoSammenligning-macOS-arm64.zip"
echo ""

# --- Linux ---
echo "[4/4] Bygger for Linux (x64)..."
dotnet publish -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -v quiet
cp bin/Release/net8.0/linux-x64/publish/VideoSammenligning dist/VideoSammenligning-Linux-x64
chmod +x dist/VideoSammenligning-Linux-x64
echo "  -> dist/VideoSammenligning-Linux-x64"
echo ""

echo "=== Ferdig! ==="
echo ""
ls -lh dist/
echo ""
echo "Windows: Pakk ut zip og kjor VideoSammenligning.exe"
echo "         Eller kompiler installer-win.iss med Inno Setup for .exe-installasjon"
echo "macOS:   Pakk ut zip og dra appen til Programmer-mappen"
echo "Linux:   Kjor dist/VideoSammenligning-Linux-x64 (krever VLC: sudo apt install vlc)"
