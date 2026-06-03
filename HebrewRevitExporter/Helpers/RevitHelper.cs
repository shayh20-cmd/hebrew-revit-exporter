using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using HebrewRevitExporter.Models;

namespace HebrewRevitExporter.Helpers
{
    public static class RevitHelper
    {
        public static List<SheetInfo> GetAllSheets(Document doc)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(ViewSheet))
                .Cast<ViewSheet>()
                .Where(s => !s.IsPlaceholder)
                .OrderBy(s => s.SheetNumber)
                .Select(s => new SheetInfo
                {
                    Id          = s.Id,
                    SheetNumber = s.SheetNumber,
                    SheetName   = s.Name,
                    WidthMm     = GetSheetDimMm(s, doc, BuiltInParameter.SHEET_WIDTH),
                    HeightMm    = GetSheetDimMm(s, doc, BuiltInParameter.SHEET_HEIGHT)
                })
                .ToList();
        }

        private static double GetSheetDimMm(ViewSheet sheet, Document doc, BuiltInParameter param)
        {
            try
            {
                var titleBlock = new FilteredElementCollector(doc, sheet.Id)
                    .OfCategory(BuiltInCategory.OST_TitleBlocks)
                    .FirstElement() as FamilyInstance;

                if (titleBlock == null) return 0;

                var p = titleBlock.get_Parameter(param);
                if (p == null) return 0;

                // UnitTypeId.Millimeters works in Revit 2022+ (which covers all targets: 2023-2027)
                return UnitUtils.ConvertFromInternalUnits(p.AsDouble(), UnitTypeId.Millimeters);
            }
            catch
            {
                return param == BuiltInParameter.SHEET_WIDTH ? 841 : 594; // A1 fallback
            }
        }
    }
}
