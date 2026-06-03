using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HebrewRevitExporter.Models;
using Newtonsoft.Json;

namespace HebrewRevitExporter.Helpers
{
    public static class ProfileManager
    {
        private static readonly string ProfilesDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "HebrewRevitExporter",
            "Profiles");

        public static void Save(ExportProfile profile)
        {
            Directory.CreateDirectory(ProfilesDir);
            profile.Modified = DateTime.Now;
            var json = JsonConvert.SerializeObject(profile, Formatting.Indented);
            File.WriteAllText(GetPath(profile.Name), json, System.Text.Encoding.UTF8);
        }

        public static List<ExportProfile> LoadAll()
        {
            if (!Directory.Exists(ProfilesDir))
                return new List<ExportProfile>();

            return Directory
                .GetFiles(ProfilesDir, "*.json")
                .Select(f =>
                {
                    try { return JsonConvert.DeserializeObject<ExportProfile>(File.ReadAllText(f)); }
                    catch { return null; }
                })
                .Where(p => p != null)
                .OrderBy(p => p!.Name)
                .ToList()!;
        }

        public static void Delete(string name)
        {
            var path = GetPath(name);
            if (File.Exists(path))
                File.Delete(path);
        }

        private static string GetPath(string name)
        {
            var safe = string.Concat(name.Split(Path.GetInvalidFileNameChars()));
            return Path.Combine(ProfilesDir, safe + ".json");
        }
    }
}
