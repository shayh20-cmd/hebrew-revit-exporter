# ============================================================
# Install-AddIn.ps1
# Installs Hebrew Revit Exporter into one or more Revit versions.
# Run from the project root after building in Release mode.
# ============================================================

param(
    [string[]] $RevitVersions = @('2023','2024','2025','2026','2027'),
    [string]   $Configuration = "Release",
    [string]   $BuildFolder   = "$PSScriptRoot\HebrewRevitExporter\bin\x64\$Configuration"
)

$addinBase = "$env:APPDATA\Autodesk\Revit\Addins"

foreach ($ver in $RevitVersions) {

    $addinDir = "$addinBase\$ver"

    if (-not (Test-Path $addinDir)) {
        Write-Host "Skipping Revit $ver — addin folder not found ($addinDir)" -ForegroundColor Yellow
        continue
    }

    # Choose the correct build output
    $framework = if ([int]$ver -le 2024) { "net48" } else { "net8.0-windows" }
    $srcDll = "$BuildFolder\$framework\HebrewRevitExporter.dll"

    if (-not (Test-Path $srcDll)) {
        Write-Host "Skipping Revit $ver — DLL not found: $srcDll" -ForegroundColor Red
        Write-Host "  → Build the project first: dotnet build -c Release" -ForegroundColor Red
        continue
    }

    # Create the DLL subfolder inside the addin directory
    $dllDest = "$addinDir\HebrewRevitExporter\$framework"
    New-Item -ItemType Directory -Path $dllDest -Force | Out-Null

    # Copy DLL and all dependencies
    Copy-Item -Path "$BuildFolder\$framework\*" -Destination $dllDest -Recurse -Force

    # Copy .addin manifest
    $addinSrc  = "$PSScriptRoot\Manifests\HebrewRevitExporter$ver.addin"
    $addinDest = "$addinDir\HebrewRevitExporter.addin"
    Copy-Item -Path $addinSrc -Destination $addinDest -Force

    Write-Host "Installed for Revit $ver  →  $addinDir" -ForegroundColor Green
}

Write-Host ""
Write-Host "Done. Restart Revit to load the add-in." -ForegroundColor Cyan
