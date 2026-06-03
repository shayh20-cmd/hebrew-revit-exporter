# Hebrew Revit Exporter — Build & Install Guide

## Requirements

| Tool | Version |
|------|---------|
| Visual Studio | 2022 (v17+) with ".NET desktop development" workload |
| .NET SDK | 8.0+ |
| Revit 2024 | Installed (for net48 API references) |
| Revit 2025 | Installed (for net8.0 API references) |

---

## 1 — Adjust Revit API paths (first time only)

Open `HebrewRevitExporter\HebrewRevitExporter.csproj` and verify:

```xml
<!-- net48 build → uses Revit 2024 SDK -->
<RevitDir>C:\Program Files\Autodesk\Revit 2024</RevitDir>

<!-- net8.0 build → uses Revit 2025 SDK -->
<RevitDir>C:\Program Files\Autodesk\Revit 2025</RevitDir>
```

If you only have one Revit version installed, point both entries to the same folder
and remove the `net8.0-windows` target (or vice versa).

---

## 2 — Build

### Option A: Visual Studio
1. Open `HebrewRevitExporter.sln`
2. Set configuration to **Release | x64**
3. Build → Build Solution (`Ctrl+Shift+B`)

### Option B: Command line
```powershell
cd HebrewRevitExporter
dotnet build -c Release -r win-x64
```

Output:
```
HebrewRevitExporter\bin\Release\net48\              ← for Revit 2023/2024
HebrewRevitExporter\bin\Release\net8.0-windows\    ← for Revit 2025/2026/2027
```

---

## 3 — Install

Run the install script (PowerShell as Administrator not required):

```powershell
.\Install-AddIn.ps1
```

To install for specific versions only:
```powershell
.\Install-AddIn.ps1 -RevitVersions @('2024','2025')
```

The script copies the DLL + dependencies and the `.addin` manifest into:
```
%AppData%\Autodesk\Revit\Addins\{year}\
```

---

## 4 — Use

1. Open Revit
2. Go to **Hebrew Tools** tab → click **Export (Hebrew Fix)**
3. Select sheets, choose formats, set output folder, click **Export / ייצוא**

---

## How the Hebrew fix works

| Format | Method | Hebrew quality |
|--------|--------|---------------|
| **PDF** | Each sheet → PNG image → compiled into PDF | ✅ Perfect |
| **DWG** | Revit native DWG export | ⚠️ Same as standard Revit |
| **DWF** | Revit native DWF export | ⚠️ Same as standard Revit |

Revit's screen renderer (used for PNG export) handles Hebrew bidirectional text
correctly. The vector PDF engine does not. By exporting to image first, we bypass
the broken engine entirely.

---

## Folder structure

```
HebrewRevitExporter/
├── HebrewRevitExporter.sln
├── HebrewRevitExporter/
│   ├── HebrewRevitExporter.csproj
│   ├── App.cs                     ← IExternalApplication, ribbon registration
│   ├── Commands/
│   │   └── ExportCommand.cs       ← IExternalCommand, opens main window
│   ├── Models/
│   │   ├── SheetInfo.cs
│   │   ├── ExportSettings.cs
│   │   └── ExportProfile.cs
│   ├── Export/
│   │   ├── ExportEngine.cs        ← orchestrates the export pipeline
│   │   ├── PdfExporter.cs         ← image → PDF (Hebrew fix)
│   │   └── DwgDwfExporter.cs      ← native DWG / DWF
│   ├── Helpers/
│   │   ├── RevitHelper.cs         ← sheet list, unit conversion
│   │   └── ProfileManager.cs      ← save/load JSON profiles
│   └── UI/
│       ├── MainWindow.xaml        ← WPF dialog
│       └── MainWindow.xaml.cs
├── Manifests/
│   ├── HebrewRevitExporter2023.addin
│   ├── HebrewRevitExporter2024.addin
│   ├── HebrewRevitExporter2025.addin
│   ├── HebrewRevitExporter2026.addin
│   └── HebrewRevitExporter2027.addin
├── Install-AddIn.ps1
└── BUILD.md  ← this file
```
