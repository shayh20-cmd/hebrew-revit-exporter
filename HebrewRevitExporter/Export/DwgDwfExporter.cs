using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using HebrewRevitExporter.Models;

namespace HebrewRevitExporter.Export
{
    /// <summary>
    /// Wraps Revit's native DWG and DWF export.
    ///
    /// NOTE ON HEBREW:
    ///   Revit's DWG/DWF vector engines have the same BiDi limitation as the
    ///   PDF engine. These formats are exported using Revit's built-in pipeline;
    ///   Hebrew text quality will match standard Revit output.
    ///   PDF (image-based) is the recommended format for Hebrew text accuracy.
    /// </summary>
    public class DwgDwfExporter
    {
        private readonly Document       _doc;
        private readonly ExportSettings _settings;

        public DwgDwfExporter(Document doc, ExportSettings settings)
        {
            _doc      = doc;
            _settings = settings;
        }

        // ── DWG ─────────────────────────────────────────────────────────────
        public void ExportDwg(SheetInfo sheet)
        {
            var options  = BuildDwgOptions();
            var viewIds  = new List<ElementId> { sheet.Id };
            var filename = _settings.BuildFilename(sheet);

            _doc.Export(_settings.OutputFolder, filename, viewIds, options);
        }

        // ── DWF ─────────────────────────────────────────────────────────────
        public void ExportDwf(List<SheetInfo> sheets)
        {
            var options = new DWFExportOptions
            {
                ExportObjectData = true,
                MergedViews      = false,
            };

            // DWF export requires a ViewSet (not ICollection<ElementId>)
            var viewSet = new ViewSet();
            foreach (var sheet in sheets)
            {
                if (_doc.GetElement(sheet.Id) is View v)
                    viewSet.Insert(v);
            }

            _doc.Export(_settings.OutputFolder, "Export_DWF", viewSet, options);
        }

        // ── Helpers ─────────────────────────────────────────────────────────
        private DWGExportOptions BuildDwgOptions()
        {
            var version = _settings.DwgVersion switch
            {
                "R2010" => ACADVersion.R2010,
                "R2013" => ACADVersion.R2013,
                "R2018" => ACADVersion.R2018,
                _       => ACADVersion.R2018
            };

            return new DWGExportOptions
            {
                FileVersion    = version,
                ExportingAreas = false,
                MergedViews    = false,
            };
        }
    }
}
