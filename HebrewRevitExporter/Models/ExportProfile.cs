using System;

namespace HebrewRevitExporter.Models
{
    public class ExportProfile
    {
        public string         Name     { get; set; } = "New Profile";
        public ExportSettings Settings { get; set; } = new ExportSettings();
        public DateTime       Created  { get; set; } = DateTime.Now;
        public DateTime       Modified { get; set; } = DateTime.Now;
    }
}
