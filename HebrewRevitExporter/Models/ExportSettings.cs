using System.IO;

namespace HebrewRevitExporter.Models
{
    public enum PdfMode
    {
        ImageBased,   // Render → PNG → embed in PDF.  Reliable, raster only.
        VectorPrint   // Use Revit's PrintManager → "Microsoft Print to PDF". Vector.
    }

    public class ExportSettings
    {
        // ── Format toggles ──────────────────────────────────────────────────
        public bool ExportPdf { get; set; } = true;
        public bool ExportDwg { get; set; } = false;
        public bool ExportDwf { get; set; } = false;

        // ── PDF ─────────────────────────────────────────────────────────────
        public PdfMode PdfMode       { get; set; } = PdfMode.ImageBased;
        public int     PdfDpi        { get; set; } = 300;
        public bool    MergePdfs     { get; set; } = true;
        public string  MergedPdfName { get; set; } = "Merged_Sheets";

        // ── DWG ─────────────────────────────────────────────────────────────
        public string DwgVersion { get; set; } = "R2018";

        // ── Output ──────────────────────────────────────────────────────────
        public string OutputFolder      { get; set; } = string.Empty;
        public string FilenameTemplate  { get; set; } = "{SheetNumber} - {SheetName}";
        public bool   OpenFolderAfter   { get; set; } = true;

        // ── Helpers ─────────────────────────────────────────────────────────
        public string BuildFilename(SheetInfo sheet)
        {
            var name = FilenameTemplate
                .Replace("{SheetNumber}", sheet.SheetNumber)
                .Replace("{SheetName}",   sheet.SheetName);

            foreach (var c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');

            return name;
        }
    }
}
