using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Autodesk.Revit.DB;
using HebrewRevitExporter.Models;

namespace HebrewRevitExporter.Export
{
    public class ProgressArgs : EventArgs
    {
        public int    Current  { get; set; }
        public int    Total    { get; set; }
        public string Message  { get; set; } = string.Empty;
        public double Percent  => Total > 0 ? (double)Current / Total * 100 : 0;
    }

    public class ExportEngine
    {
        private readonly Document       _doc;
        private readonly ExportSettings _settings;

        public event EventHandler<ProgressArgs>? ProgressChanged;

        public ExportEngine(Document doc, ExportSettings settings)
        {
            _doc      = doc;
            _settings = settings;
        }

        /// <summary>
        /// Runs the full export pipeline.
        /// IMPORTANT: must be called on the Revit API thread (i.e. from a modal dialog).
        /// Revit API calls (ExportImage, Export DWG/DWF) stay synchronous on this thread.
        /// Only PDF compilation is moved to a background Task.
        /// </summary>
        public async Task ExportAsync(List<SheetInfo> sheets, CancellationToken ct = default)
        {
            Directory.CreateDirectory(_settings.OutputFolder);

            int totalSteps =
                (sheets.Count * (_settings.ExportPdf ? 1 : 0)) +   // render each sheet
                (_settings.ExportPdf ? 1 : 0) +                     // compile PDF
                (sheets.Count * (_settings.ExportDwg ? 1 : 0)) +
                (_settings.ExportDwf ? 1 : 0);

            int step = 0;

            // ── PDF ──────────────────────────────────────────────────────
            if (_settings.ExportPdf)
            {
                if (_settings.PdfMode == PdfMode.VectorPrint)
                {
                    // Vector PDF via Microsoft Print to PDF (one file per sheet)
                    var vec = new VectorPdfExporter(_doc, _settings);
                    foreach (var sheet in sheets)
                    {
                        ct.ThrowIfCancellationRequested();
                        Report(++step, totalSteps, $"Printing sheet (vector): {sheet.DisplayName}");
                        ForceUIRefresh();

                        var outPath = Path.Combine(_settings.OutputFolder,
                            _settings.BuildFilename(sheet) + ".pdf");
                        vec.PrintSheet(sheet, outPath);
                    }
                    // Compilation step is a no-op for vector mode
                    Report(++step, totalSteps, "Vector PDF done.");
                    ForceUIRefresh();
                }
                else
                {
                    // Image-based PDF (Hebrew-safe)
                    var exporter = new PdfExporter(_doc, _settings);
                    var rendered = new List<(SheetInfo, string)>();

                    foreach (var sheet in sheets)
                    {
                        ct.ThrowIfCancellationRequested();
                        Report(++step, totalSteps, $"Rendering sheet: {sheet.DisplayName}");
                        ForceUIRefresh();

                        var imgPath = exporter.RenderSheetToImage(sheet);
                        rendered.Add((sheet, imgPath));
                    }

                    ct.ThrowIfCancellationRequested();
                    Report(++step, totalSteps, "Compiling PDF…");
                    ForceUIRefresh();

                    if (_settings.MergePdfs)
                    {
                        var outPath = Path.Combine(_settings.OutputFolder,
                            _settings.MergedPdfName.Trim() + ".pdf");
                        await Task.Run(() => exporter.CompileToPdf(rendered, outPath), ct);
                    }
                    else
                    {
                        await Task.Run(() =>
                        {
                            foreach (var (sheet, imgPath) in rendered)
                            {
                                var outPath = Path.Combine(_settings.OutputFolder,
                                    _settings.BuildFilename(sheet) + ".pdf");
                                exporter.CompileToPdf(new List<(SheetInfo, string)> { (sheet, imgPath) }, outPath);
                            }
                        }, ct);
                    }

                    exporter.Cleanup();
                }
            }

            // ── DWG ──────────────────────────────────────────────────────
            if (_settings.ExportDwg)
            {
                var dwgExp = new DwgDwfExporter(_doc, _settings);
                foreach (var sheet in sheets)
                {
                    ct.ThrowIfCancellationRequested();
                    Report(++step, totalSteps, $"Exporting DWG: {sheet.DisplayName}");
                    ForceUIRefresh();
                    dwgExp.ExportDwg(sheet);
                }
            }

            // ── DWF ──────────────────────────────────────────────────────
            if (_settings.ExportDwf)
            {
                ct.ThrowIfCancellationRequested();
                Report(++step, totalSteps, "Exporting DWF…");
                ForceUIRefresh();
                var dwfExp = new DwgDwfExporter(_doc, _settings);
                dwfExp.ExportDwf(sheets);
            }

            if (_settings.OpenFolderAfter)
                System.Diagnostics.Process.Start("explorer.exe", _settings.OutputFolder);
        }

        // ── Helpers ─────────────────────────────────────────────────────────
        private void Report(int current, int total, string message)
        {
            ProgressChanged?.Invoke(this, new ProgressArgs
            {
                Current = current,
                Total   = total,
                Message = message
            });
        }

        // Forces a WPF render pass so the progress bar and status text update
        // while Revit API calls are running synchronously on the UI thread.
        private static void ForceUIRefresh()
        {
            Application.Current?.Dispatcher?.Invoke(
                System.Windows.Threading.DispatcherPriority.Render,
                new Action(() => { }));
        }
    }
}
