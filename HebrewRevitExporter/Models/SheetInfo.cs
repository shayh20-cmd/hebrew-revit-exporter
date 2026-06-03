using Autodesk.Revit.DB;

namespace HebrewRevitExporter.Models
{
    public class SheetInfo
    {
        public ElementId    Id          { get; set; } = ElementId.InvalidElementId;
        public string       SheetNumber { get; set; } = string.Empty;
        public string       SheetName   { get; set; } = string.Empty;
        public bool         IsSelected  { get; set; }
        public double       WidthMm     { get; set; }
        public double       HeightMm    { get; set; }

        public string DisplayName => $"{SheetNumber} - {SheetName}";

        public string SizeDisplay
        {
            get
            {
                if (WidthMm > 0 && HeightMm > 0)
                    return $"{(int)WidthMm}×{(int)HeightMm}mm";
                return "Auto";
            }
        }
    }
}
