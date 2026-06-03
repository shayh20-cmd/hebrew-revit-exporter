using System;
using System.Collections.Generic;
using System.IO;
using Autodesk.Revit.DB;
using HebrewRevitExporter.Models;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace HebrewRevitExporter.Export
{
    /// <summary>
    /// Exports Revit sheets to PDF via an intermediate high-resolution image.
    ///
    /// WHY image-based?
    ///   Revit's vector PDF export engine does not correctly implement the Unicode
    ///   BiDi algorithm, so Hebrew characters are reversed or displaced.
    ///   Revit's screen/image renderer handles Hebrew correctly.
    ///   We export each sheet as a PNG then compile the PNGs into a PDF,
    ///   completely bypassing the broken vector engine.
    /// </summary>
    public class PdfExporter
    {
        private readonly Document      _doc;
        private readonly ExportSettings _settings;
        private readonly string        _tempDir;

        public PdfExporter(Document doc, ExportSettings settings)
        {
            _doc     = doc;
            _settings = settings;
            _tempDir  = Path.Combine(Path.GetTempPath(), $"HebExport_{Guid.NewGuid():N}");
            Directory.CreateDirectory(_tempDir);
        }

        // ── Phase 1: render sheet → PNG ─────────────────────────────────────
        // Must be called on the Revit API thread.
        public string RenderSheetToImage(SheetInfo sheet)
        {
            var sheetDir = Path.Combine(_tempDir, $"s_{sheet.Id.Value}");
            Directory.CreateDirectory(sheetDir);

            // Calculate the pixel count we actually need from the requested DPI.
            // Without setting PixelSize, Revit defaults to a low resolution and ignores DPI.
            double widthMm        = sheet.WidthMm  > 0 ? sheet.WidthMm  : 841;  // A1
            double heightMm       = sheet.HeightMm > 0 ? sheet.HeightMm : 594;
            double longSideInches = Math.Max(widthMm, heightMm) / 25.4;
            int    pixelSize      = (int)(longSideInches * _settings.PdfDpi);

            // Safety cap — extreme sizes can cause Revit to fail or run out of memory
            pixelSize = Math.Min(pixelSize, 24000);

            var options = new ImageExportOptions
            {
                FilePath              = Path.Combine(sheetDir, "img"),
                ExportRange           = ExportRange.SetOfViews,
                ZoomType              = ZoomFitType.FitToPage,
                PixelSize             = pixelSize,
                ImageResolution       = DpiToResolution(_settings.PdfDpi),
                HLRandWFViewsFileType = ImageFileType.PNG,
                ShadowViewsFileType   = ImageFileType.PNG,
            };
            options.SetViewsAndSheets(new List<ElementId> { sheet.Id });

            _doc.ExportImage(options);

            var files = Directory.GetFiles(sheetDir, "*.png");
            if (files.Length == 0)
                throw new InvalidOperationException(
                    $"Revit did not produce an image for sheet: {sheet.DisplayName}");

            return files[0];
        }

        // ── Phase 2: compile PNGs → PDF ─────────────────────────────────────
        // Can be called from any thread.
        public void CompileToPdf(
            List<(SheetInfo Sheet, string ImagePath)> items,
            string outputPath)
        {
            using var pdf = new PdfDocument();
            pdf.Info.Title   = Path.GetFileNameWithoutExtension(outputPath);
            pdf.Info.Creator = "Hebrew Revit Exporter v1.0";

            foreach (var (sheet, imgPath) in items)
            {
                if (!File.Exists(imgPath)) continue;

                var page = pdf.AddPage();

                // Use title-block dimensions; fall back to A1 (841 × 594 mm)
                page.Width  = XUnit.FromMillimeter(sheet.WidthMm  > 0 ? sheet.WidthMm  : 841);
                page.Height = XUnit.FromMillimeter(sheet.HeightMm > 0 ? sheet.HeightMm : 594);

                using var gfx = XGraphics.FromPdfPage(page);
                using var img = XImage.FromFile(imgPath);
                gfx.DrawImage(img, 0, 0, page.Width, page.Height);
            }

            // Ensure output directory exists
            var dir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            pdf.Save(outputPath);
        }

        public void Cleanup()
        {
            try { Directory.Delete(_tempDir, recursive: true); } catch { }
        }

        // ── Helpers ─────────────────────────────────────────────────────────
        private static ImageResolution DpiToResolution(int dpi) => dpi switch
        {
            72  => ImageResolution.DPI_72,
            150 => ImageResolution.DPI_150,
            600 => ImageResolution.DPI_600,
            _   => ImageResolution.DPI_300   // default / 300
        };
    }
}
