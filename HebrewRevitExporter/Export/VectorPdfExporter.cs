using System;
using System.IO;
using Autodesk.Revit.DB;
using HebrewRevitExporter.Models;

namespace HebrewRevitExporter.Export
{
    /// <summary>
    /// Vector PDF export via Revit's PrintManager → "Microsoft Print to PDF".
    ///
    /// FLOW:
    ///   Revit view → Windows GDI → MS Print to PDF driver → Vector PDF
    ///
    /// Hebrew support depends on Revit's print pipeline. Windows GDI usually
    /// handles BiDi text correctly, but this is not guaranteed for all Revit
    /// builds.
    ///
    /// LIMITATIONS:
    ///   • "Microsoft Print to PDF" must be installed (default on Win10/11).
    ///   • The driver may not support all sheet sizes (esp. A1/A0 require
    ///     custom paper sizes to be pre-defined in Windows).
    ///   • One sheet per call (CombinedFile = false).
    /// </summary>
    public class VectorPdfExporter
    {
        private const string PdfDriverName = "Microsoft Print to PDF";

        private readonly Document       _doc;
        private readonly ExportSettings _settings;

        public VectorPdfExporter(Document doc, ExportSettings settings)
        {
            _doc      = doc;
            _settings = settings;
        }

        public void PrintSheet(SheetInfo sheet, string outputPath)
        {
            // Ensure destination folder exists
            var dir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            // Remove any existing file so the driver writes cleanly
            if (File.Exists(outputPath))
            {
                try { File.Delete(outputPath); } catch { }
            }

            var pm = _doc.PrintManager;

            // ── 1. Switch to Microsoft Print to PDF ─────────────────────────
            try
            {
                pm.SelectNewPrintDriver(PdfDriverName);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"\"{PdfDriverName}\" is not installed.\n" +
                    "Enable it from: Settings → Apps → Optional features → Add → \"Microsoft Print to PDF\".",
                    ex);
            }

            // ── 2. Configure output ─────────────────────────────────────────
            pm.PrintToFile     = true;
            pm.PrintToFileName = outputPath;
            pm.PrintRange      = PrintRange.Current;   // Print only the current view

            // ── 3. Make the sheet the active view ───────────────────────────
            //    PrintManager prints whichever view is active when CombinedFile=false
            //    and PrintRange=Current, so we point it at the sheet element.
            var view = _doc.GetElement(sheet.Id) as View;
            if (view == null)
                throw new InvalidOperationException($"Could not resolve sheet: {sheet.DisplayName}");

            var uiDoc = new Autodesk.Revit.UI.UIDocument(_doc);
            uiDoc.ActiveView = view;

            // ── 4. Apply minimal print parameters ───────────────────────────
            var prm = pm.PrintSetup.CurrentPrintSetting.PrintParameters;
            prm.ZoomType          = ZoomType.Zoom;
            prm.Zoom              = 100;
            prm.PaperPlacement    = PaperPlacementType.Center;
            prm.HiddenLineViews   = HiddenLineViewsType.VectorProcessing;
            prm.ColorDepth        = ColorDepthType.Color;
            prm.RasterQuality     = RasterQualityType.High;

            try { pm.PrintSetup.SaveAs("HebExp_TempSetup_" + Guid.NewGuid().ToString("N").Substring(0, 6)); }
            catch { /* If the name already exists or save isn't required, ignore */ }

            // ── 5. Submit ───────────────────────────────────────────────────
            pm.Apply();
            pm.SubmitPrint(view);
        }
    }
}
