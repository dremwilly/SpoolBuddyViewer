# SpoolBuddy Viewer

Windows-Viewer (WPF, .NET 10) für die CSV-Exporte der iOS-App SpoolBuddy. Rein lesend, die CSV wird nie verändert.

## Öffnen und Starten

1. `SpoolBuddyViewer.slnx` in Visual Studio 2026 öffnen.
2. Mit **F5** starten. Beim ersten Mal lädt Visual Studio eventuell noch das .NET-10-Paket nach
   (Visual Studio Installer → Workload „.NET-Desktopentwicklung“).
3. Über **CSV öffnen…** (Strg+O) oder per Drag & Drop eine Export-Datei laden.
   Eine Beispieldatei liegt in `SampleData\`.

Die zuletzt geöffnete Datei und die gewählte Sprache werden in
`%AppData%\SpoolBuddyViewer\settings.json` gespeichert und beim nächsten Start wieder geladen.
Eine Datei kann auch als Programmargument übergeben werden (z. B. „Öffnen mit…“).

## Einzelne EXE erstellen (zum Weitergeben)

Rechtsklick auf das Projekt **SpoolBuddyViewer** → **Veröffentlichen…** → Profil **SingleExe** → **Veröffentlichen**.

Ergebnis: `publish\SpoolBuddyViewer.exe` (ca. 60 MB). Diese eine Datei läuft auf jedem Windows-10/11-PC (64 Bit),
ohne dass .NET installiert sein muss, und braucht keine weiteren Dateien. Die .NET-Laufzeit, die WPF-DLLs und die
Übersetzungen stecken alle in der EXE.

Kommandozeile alternativ: `dotnet publish src\SpoolBuddyViewer -p:PublishProfile=SingleExe`

Die Einstellungen dazu stehen in `Properties\PublishProfiles\SingleExe.pubxml`.

## Funktionen

- Tabelle aller Filamente mit Farbfeld, sortierbar per Klick auf die Spaltenköpfe
- Filter nach **Material** (Auswahlliste) und **Farbe** (Teil des Farbnamens oder Hex-Codes, oder aus der Liste wählen)
- Detailansicht mit allen Feldern des Exports; Werte lassen sich markieren und kopieren
- **F5** liest die aktuelle Datei neu ein

## Info-Fenster und Icon

- **Hilfe → Über SpoolBuddy Viewer…** zeigt Icon, Version, einen frei definierbaren Text und den Link zu https://spoolbuddy.app/.
- Den Text änderst du in `Resources\Strings.resx` beim Eintrag **AboutText** (deutsche Fassung in `Strings.de.resx`).
  Visual Studio öffnet die .resx-Dateien als Tabelle; ein Zeilenumbruch geht dort mit Umschalt+Enter.
- Die Versionsnummer kommt aus `<Version>` in `SpoolBuddyViewer.csproj`.
- Das Icon liegt in `Assets\app.ico` (alle Größen von 16 bis 256 px) und `Assets\app.png` (256 px für das Info-Fenster).

## Projektaufbau

| Ordner / Datei | Inhalt |
|---|---|
| `Models\Filament.cs` | Ein Filament-Eintrag (eine CSV-Zeile) |
| `Services\CsvFilamentReader.cs` | CSV-Import; Spalten werden über den Spaltennamen gefunden |
| `Services\SettingsService.cs` | Einstellungen (letzte Datei, Sprache) |
| `ViewModels\MainViewModel.cs` | Filterlogik, Befehle, Zustand der Oberfläche |
| `MainWindow.xaml` | Oberfläche |
| `Localization\` | Sprachumschaltung (`TranslationSource`, `{loc:Loc Schlüssel}`) |
| `Resources\Strings.resx` | Alle Texte auf Englisch (Standardsprache) |
| `Resources\Strings.de.resx` | Deutsche Übersetzung |

## Weitere Sprache hinzufügen

1. `Resources\Strings.resx` kopieren und als `Strings.<code>.resx` speichern (z. B. `Strings.fr.resx`), Werte übersetzen.
2. In `SpoolBuddyViewer.csproj` den Code bei `SatelliteResourceLanguages` ergänzen (z. B. `en;de;fr`).
3. In `Localization\TranslationSource.cs` eine Zeile in `SupportedLanguages` ergänzen, z. B. `new("fr", "Français"),`.

Fehlt ein Text in einer Übersetzung, wird automatisch der englische verwendet.
