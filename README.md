# SpoolBuddy Viewer V2.0



**Sprache / Language:** [Deutsch](#deutsch) | [English](#english)

<a id="deutsch"></a>

# Deutsch

Windows-Viewer (WPF, .NET 10) für die CSV-Exporte der [MacOS & iOS SpoolBuddy APP](https://spoolbuddy.app/)

Importiert von SpoolBuddy APP Version 1.x und **2.x.** Rein lesend, die CSV wird nicht verändert.

Vielen Dank an **Sallar** für die tolle und nützliche App.

## Projekt selbst erstellen

1. `SpoolBuddyViewer.slnx` in Visual Studio 2026 öffnen.
2. Mit **F5** starten. Beim ersten Mal lädt Visual Studio eventuell noch das .NET-10-Paket nach
   (Visual Studio Installer → Workload „.NET-Desktopentwicklung“).
3. Über **CSV öffnen…** (Strg+O) oder per Drag & Drop eine Export-Datei laden.
   Beispieldateien liegen in `SampleData\`.

Die zuletzt geöffnete Datei und die gewählte Sprache werden in
`%AppData%\SpoolBuddyViewer\settings.json` gespeichert und beim nächsten Start wieder geladen.
Eine Datei kann auch als Programmargument übergeben werden (z. B. „Öffnen mit…“).

## Ein einzelne EXE erstellen
zum einfachen Weitergeben, ohne das dutzende von einzelnen Dateien übergeben werden müssen.
Vorcompilierte Versionen für x64 und AMD64 liegen im Ordner [publish](/publish). Ebenso Beispieldateien zum testen der Software.

Rechtsklick auf das Projekt **SpoolBuddyViewer** → **Veröffentlichen…** → Profil wählen → **Veröffentlichen**.

| Profil | Für | Ergebnis |
|---|---|---|
| **SingleExe** | Windows-PCs mit Intel/AMD (x64) | `publish\x64\SpoolBuddyViewer_x64.exe` |
| **SingleExe_ARM64** | Windows-PCs mit ARM-Prozessor (z. B. Snapdragon) | `publish\ARM64\SpoolBuddyViewer_ARM64.exe` |

Die EXE (ca. 60 MB) läuft ohne installiertes .NET und braucht keine weiteren Dateien. Die .NET-Laufzeit, die WPF-DLLs und die
Übersetzungen stecken alle in der EXE.


Kommandozeile alternativ: `dotnet publish src -p:PublishProfile=SingleExe` (bzw. `SingleExe_ARM64`)

Die Einstellungen dazu stehen in `Properties\PublishProfiles\SingleExe.pubxml` und `SingleExe_ARM64.pubxml`.

## Normaler Build für x64 oder ARM64

In der Symbolleiste von Visual Studio neben „Debug/Release“ die Plattform **x64** oder **ARM64** wählen und
**Erstellen → Projektmappe erstellen** ausführen. Die Ausgabe landet in `bin\x64\…\win-x64\` bzw. `bin\ARM64\…\win-arm64\`.
**Any CPU** funktioniert weiterhin wie bisher. Eine ARM64-EXE lässt sich auf einem x64-PC erstellen, aber nur auf einem ARM-PC starten.

## Funktionen der Software

- Tabelle aller Filamente mit Farbfeld, sortierbar per Klick auf die Spaltenköpfe
- Filter nach **Material** (Auswahlliste) und **Farbe** (Teil des Farbnamens oder Hex-Codes, oder aus der Liste wählen)
- Detailansicht mit allen Feldern des Exports; Werte lassen sich in der Tabelle markieren und kopieren
- **F5** liest die aktuelle Datei neu ein

<p align="center">
  <img src="Assets/ScreenMain-DE.png" alt="Hauptbildschirm" width="70%">
</p>
<p align="center">
  <img src="Assets/ScreenPrintPreview-DE.png" alt="Druck Vorschau" width="70%">
</p>


## Projektaufbau

Alle Pfade relativ zu `src\`.

| Ordner / Datei | Inhalt |
|---|---|
| `SpoolBuddyViewer.csproj` | Projektdatei (.NET 10, WPF, Plattformen Any CPU / x64 / ARM64) |
| `App.xaml`, `App.xaml.cs` | Programmstart: Einstellungen und Sprache laden, zuletzt geöffnete oder übergebene Datei öffnen |
| `AssemblyInfo.cs` | WPF-Themeneinstellungen der Assembly |
| `MainWindow.xaml`, `MainWindow.xaml.cs` | Hauptfenster: Tabelle, Filter, Detailansicht, Menü; Drucken und Druckvorschau aufrufen |
| `PrintPreviewWindow.xaml`, `.xaml.cs` | Druckvorschau der Filamentliste |
| `AboutWindow.xaml`, `.xaml.cs` | Fenster „Über“ |
| `Models\Filament.cs` | Ein Filament-Eintrag (eine CSV-Zeile) |
| `ViewModels\MainViewModel.cs` | Filterlogik, Befehle, Zustand der Oberfläche |
| `ViewModels\ObservableObject.cs` | Basisklasse für Datenbindung und `RelayCommand` |
| `Services\CsvFilamentReader.cs` | CSV-Import; Spalten werden über den Spaltennamen gefunden |
| `Services\FilamentListPrinter.cs` | Druckausgabe: Seitenlayout der Tabelle, Papierformat aus den Druckereinstellungen, Druck für XPS-Drucker |
| `Services\FilamentListPrinter.Gdi.cs` | Druck über GDI (Seite als Bitmap) für klassische Druckertreiber |
| `Services\SettingsService.cs` | Einstellungen (letzte Datei, Sprache) |
| `Converters\Converters.cs` | Umwandlungen für die Oberfläche (Hex-Farbe → Farbfeld, Datum, Ja/Nein, Sichtbarkeit) |
| `Localization\` | Sprachumschaltung (`TranslationSource`, `{loc:Loc Schlüssel}`) |
| `Resources\Strings.resx` | Alle Texte auf Englisch (Standardsprache) |
| `Resources\Strings.de.resx` | Deutsche Übersetzung |
| `Properties\Resources.resx` | Standard-Ressourcendatei von Visual Studio (wird von der App nicht verwendet) |
| `Properties\PublishProfiles\` | Veröffentlichungsprofile `SingleExe` (x64) und `SingleExe_ARM64` |
| `Assets\app.ico`, `app.png` | App-Icon (EXE, Fenster, „Über“-Fenster) |

## Weitere Sprache hinzufügen

1. `Resources\Strings.resx` kopieren und als `Strings.<code>.resx` speichern (z. B. `Strings.fr.resx`), Werte übersetzen.
2. In `SpoolBuddyViewer.csproj` den Code bei `SatelliteResourceLanguages` ergänzen (z. B. `en;de;fr`).
3. In `Localization\TranslationSource.cs` eine Zeile in `SupportedLanguages` ergänzen, z. B. `new("fr", "Français"),`.

Fehlt ein Text in einer Übersetzung, wird automatisch der englische verwendet.

---

[↑ Nach oben / Back to top](#spoolbuddy-viewer-v20)

<a id="english"></a>

# English

Windows viewer (WPF, .NET 10) for the CSV exports of the [macOS & iOS SpoolBuddy app](https://spoolbuddy.app/).

Import from SpoolBuddy APP Version 1.x and 2.x. Read-only: the CSV file will not changed.

Many thanks to **Sallar** for this great and useful app.

## Building the project yourself

1. Open `SpoolBuddyViewer.slnx` in Visual Studio 2026.
2. Press **F5** to start. The first time, Visual Studio may still download the .NET 10 package
   (Visual Studio Installer → workload ".NET desktop development").
3. Load an export file with **Open CSV…** (Ctrl+O) or by drag & drop.
   Sample files are in `SampleData\`.

The last opened file and the selected language are saved in
`%AppData%\SpoolBuddyViewer\settings.json` and restored on the next start.
A file can also be passed as a program argument (e.g. "Open with…").

## Creating a single EXE
Eeasy to pass on, without dozens of separate files.
Pre-compiles Versions for x64 and AMD64 could be found in the folder [publish](/publish). Also sample Files are available there.

Right-click the **SpoolBuddyViewer** project → **Publish…** → choose a profile → **Publish**.

| Profile | For | Result |
|---|---|---|
| **SingleExe** | Windows PCs with Intel/AMD (x64) | `publish\x64\SpoolBuddyViewer_x64.exe` |
| **SingleExe_ARM64** | Windows PCs with an ARM processor (e.g. Snapdragon) | `publish\ARM64\SpoolBuddyViewer_ARM64.exe` |

The EXE (about 60 MB) runs without an installed .NET and needs no other files. The .NET runtime, the WPF DLLs and the
translations are all contained in the EXE.

Alternatively on the command line: `dotnet publish src -p:PublishProfile=SingleExe` (or `SingleExe_ARM64`)

The settings for this are in `Properties\PublishProfiles\SingleExe.pubxml` and `SingleExe_ARM64.pubxml`.

## Normal build for x64 or ARM64

In the Visual Studio toolbar, next to "Debug/Release", choose the platform **x64** or **ARM64** and run
**Build → Build Solution**. The output goes to `bin\x64\…\win-x64\` or `bin\ARM64\…\win-arm64\`.
**Any CPU** still works as before. An ARM64 EXE can be built on an x64 PC, but only runs on an ARM PC.

## Features

- Table of all filaments with a color swatch, sortable by clicking the column headers
- Filter by **material** (drop-down list) and **color** (part of the color name or hex code, or pick from the list)
- Detail view with all fields of the export; values in the table can be selected and copied
- **F5** reloads the current file

<p align="center">
  <img src="Assets/ScreenMain-ENG.png" alt="Main Screen" width="70%">
</p>
<p align="center">
  <img src="Assets/ScreenPrintPreview-ENG.png" alt="Print Preview" width="70%">
</p>

## Project structure

All paths are relative to `src\`.

| Folder / file | Contents |
|---|---|
| `SpoolBuddyViewer.csproj` | Project file (.NET 10, WPF, platforms Any CPU / x64 / ARM64) |
| `App.xaml`, `App.xaml.cs` | Startup: load settings and language, open the last opened or passed file |
| `AssemblyInfo.cs` | WPF theme settings of the assembly |
| `MainWindow.xaml`, `MainWindow.xaml.cs` | Main window: table, filters, detail view, menu; starts printing and print preview |
| `PrintPreviewWindow.xaml`, `.xaml.cs` | Print preview of the filament list |
| `AboutWindow.xaml`, `.xaml.cs` | "About" window |
| `Models\Filament.cs` | One filament entry (one CSV row) |
| `ViewModels\MainViewModel.cs` | Filter logic, commands, UI state |
| `ViewModels\ObservableObject.cs` | Base class for data binding and `RelayCommand` |
| `Services\CsvFilamentReader.cs` | CSV import; columns are found by their column name |
| `Services\FilamentListPrinter.cs` | Printing: page layout of the table, paper size from the printer settings, printing on XPS printers |
| `Services\FilamentListPrinter.Gdi.cs` | Printing via GDI (page as bitmap) for classic printer drivers |
| `Services\SettingsService.cs` | Settings (last file, language) |
| `Converters\Converters.cs` | Converters for the UI (hex color → swatch, date, yes/no, visibility) |
| `Localization\` | Language switching (`TranslationSource`, `{loc:Loc Key}`) |
| `Resources\Strings.resx` | All texts in English (default language) |
| `Resources\Strings.de.resx` | German translation |
| `Properties\Resources.resx` | Default Visual Studio resource file (not used by the app) |
| `Properties\PublishProfiles\` | Publish profiles `SingleExe` (x64) and `SingleExe_ARM64` |
| `Assets\app.ico`, `app.png` | App icon (EXE, windows, "About" window) |

## Adding another language

1. Copy `Resources\Strings.resx`, save it as `Strings.<code>.resx` (e.g. `Strings.fr.resx`) and translate the values.
2. Add the code to `SatelliteResourceLanguages` in `SpoolBuddyViewer.csproj` (e.g. `en;de;fr`).
3. Add a line to `SupportedLanguages` in `Localization\TranslationSource.cs`, e.g. `new("fr", "Français"),`.

If a text is missing in a translation, the English one is used automatically.

---

[↑ Nach oben / Back to top](#spoolbuddy-viewer-v20)

[Buy me a coffee](https://buymeacoffee.com/Dremwilly)

![GitHub all releases](https://shields.io:/github/downloads/Dremwilly/SpoolBuddyViewer/total)
