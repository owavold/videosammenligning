# TronderTV Videosammenligning

Skrivebordsapp for synkronisert avspilling av to videoer side ved side. Bygget med .NET 8, Avalonia UI og LibVLCSharp.

## Funksjoner

- To videoer side ved side med synkronisert avspilling
- Automatisk driftkorrigering (korrigerer avvik over 80ms)
- Forskyvning mellom videoene (juster med knapper eller per-video nudge)
- Hastighetskontroll (0.1x - 2.0x) med hurtigknapper
- Bilde-for-bilde-stepping (0,01s)
- Drag and drop av videofiler
- Tidslinje med scrubbing
- Hurtigtaster:
  - `Mellomrom` - spill/pause
  - `←` / `→` - ett bilde tilbake/frem
  - `S` - nullstill synkronisering

## Installasjon

Ferdigbygde filer ligger under [Releases](https://github.com/owavold/videosammenligning/releases).

### Windows

**Forutsetninger:** Ingen - alt er inkludert i pakken.

**Fra zip:**
1. Last ned `VideoSammenligning-Windows-x64.zip`
2. Pakk ut til en valgfri mappe
3. Kjor `VideoSammenligning.exe`

**Fra installer (hvis bygget med Inno Setup):**
1. Last ned `VideoSammenligning-Setup-Windows.exe`
2. Kjor installasjonsfilen og folg veiviseren
3. Appen dukker opp i startmenyen og eventuelt pa skrivebordet

### macOS

**Forutsetninger:** macOS 11.0 eller nyere.

Appen er ikke signert med et Apple Developer-sertifikat, og macOS stopper den derfor pa to mater: nedlasting via nettleser setter et karantene-flagg, og pa Apple Silicon krever systemet at koden har minst en ad-hoc-signatur for a fa lov til a kjore. Begge metodene under handterer dette.

**Metode 1 - installer fra terminal (anbefalt)**

`curl` setter ikke karantene-flagget, sa denne veien gir ingen Gatekeeper-advarsel:

```bash
curl -L -o /tmp/vs.zip https://github.com/owavold/videosammenligning/releases/latest/download/VideoSammenligning-macOS-arm64.zip
ditto -xk /tmp/vs.zip /tmp/vs
mv "/tmp/vs/TronderTV Videosammenligning.app" /Applications/
codesign --force --deep -s - "/Applications/TronderTV Videosammenligning.app"
```

`mv`-linjen er selve installasjonen - ingenting skal dras manuelt. Apne appen fra Launchpad eller Finder -> Programmer.

**Metode 2 - last ned i nettleseren**

1. Last ned `VideoSammenligning-macOS-arm64.zip` fra [Releases](https://github.com/owavold/videosammenligning/releases)
2. Pakk ut (dobbeltklikk zip-en)
3. Dobbeltklikk `Installer.command`

`Installer.command` fjerner karantene-flagget, ad-hoc-signerer appen, kopierer den til Programmer-mappen og starter den. Blir selve `Installer.command` blokkert: hoyreklikk pa den -> Apne.

> Ikke dra appen til Programmer-mappen uten a kjore `Installer.command` - da starter den ikke, og macOS melder at appen er skadet. Det skyldes den manglende signaturen, ikke at filen er odelagt.

> Har du en eldre Intel-Mac (fra 2020 eller tidligere)? Bruk `VideoSammenligning-macOS-x64.zip` i stedet, og bytt `arm64` mot `x64` i kommandoene over.

### Linux

**Forutsetninger:** VLC ma vaere installert pa systemet.

```bash
# Ubuntu/Debian
sudo apt install vlc

# Fedora
sudo dnf install vlc

# Arch
sudo pacman -S vlc
```

**Kjor direkte:**
```bash
chmod +x VideoSammenligning-Linux-x64
./VideoSammenligning-Linux-x64
```

**Installer med skript:**
```bash
bash install.sh
```
Dette kopierer programmet til `~/.local/bin/` og oppretter en .desktop-fil sa appen dukker opp i programmenyen.

## Bygge fra kildekode

### Forutsetninger

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Linux: VLC (`sudo apt install vlc`)
- Windows/macOS: VLC-bibliotekene lastes ned automatisk via NuGet

### Bygg og kjor (utvikling)

```bash
dotnet run
```

### Bygg for en enkelt plattform

```bash
# Windows
dotnet publish -c Release -r win-x64 --self-contained true

# macOS Apple Silicon
dotnet publish -c Release -r osx-arm64 --self-contained true

# macOS Intel
dotnet publish -c Release -r osx-x64 --self-contained true

# Linux
dotnet publish -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true
```

Publiserte filer havner i `bin/Release/net8.0/<runtime>/publish/`.

### Bygg for alle plattformer

```bash
bash build-all.sh
```

Dette bygger for Windows, macOS (Intel + Apple Silicon) og Linux, og legger alt i `dist/`-mappen:

| Fil | Plattform |
|---|---|
| `VideoSammenligning-Windows-x64.zip` | Windows x64 |
| `VideoSammenligning-macOS-x64.zip` | macOS Intel |
| `VideoSammenligning-macOS-arm64.zip` | macOS Apple Silicon |
| `VideoSammenligning-Linux-x64` | Linux x64 |

### Lage Windows-installer (.exe)

1. Installer [Inno Setup](https://jrsoftware.org/isinfo.php) (gratis) pa en Windows-maskin
2. Apne `installer-win.iss` i Inno Setup
3. Kompiler - dette lager `dist/VideoSammenligning-Setup-Windows.exe`

### Lage macOS DMG

Pa en Mac:
```bash
bash build-mac.sh arm64   # eller x64
hdiutil create -volname "TronderTV Videosammenligning" \
  -srcfolder "dist/TronderTV Videosammenligning.app" \
  -ov -format UDZO \
  "dist/VideoSammenligning-macOS-arm64.dmg"
```

## Prosjektstruktur

```
Program.cs                 # Oppstartspunkt
App.cs                     # Avalonia-applikasjon
MainWindow.cs              # Hovedvindu med all UI og logikk
VideoSammenligning.csproj  # Prosjektfil med avhengigheter
build-all.sh               # Bygger for alle plattformer
build-mac.sh               # Lager macOS .app-bundle
install.sh                 # Linux-installasjonsskript
Installer.command          # macOS-installasjonsskript (folger med i zip)
installer-win.iss          # Windows Inno Setup-skript
```

## Teknologi

- [.NET 8](https://dotnet.microsoft.com/) - runtime
- [Avalonia UI 11](https://avaloniaui.net/) - kryssplattform UI-rammeverk
- [LibVLCSharp](https://github.com/videolan/libvlcsharp) - videoavspilling via VLC
