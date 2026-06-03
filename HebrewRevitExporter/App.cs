using System;
using System.IO;
using System.Reflection;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.UI;

namespace HebrewRevitExporter
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public class App : IExternalApplication
    {
        public static string AssemblyPath { get; private set; } = string.Empty;
        public static string AssemblyDir  { get; private set; } = string.Empty;

        public Result OnStartup(UIControlledApplication application)
        {
            AssemblyPath = Assembly.GetExecutingAssembly().Location;
            AssemblyDir  = Path.GetDirectoryName(AssemblyPath) ?? string.Empty;

            // Help .NET resolve our DLL (and dependencies) when Revit invokes commands.
            // Revit's button-click pipeline looks the assembly up by name, not by path —
            // and our DLLs live in a subfolder, so we must point the resolver there.
            AppDomain.CurrentDomain.AssemblyResolve += ResolveLocalAssembly;

            CreateRibbon(application);
            return Result.Succeeded;
        }

        private static Assembly? ResolveLocalAssembly(object? sender, ResolveEventArgs args)
        {
            try
            {
                var name = new AssemblyName(args.Name).Name + ".dll";
                var path = Path.Combine(AssemblyDir, name);
                return File.Exists(path) ? Assembly.LoadFrom(path) : null;
            }
            catch { return null; }
        }

        public Result OnShutdown(UIControlledApplication application)
        {
            return Result.Succeeded;
        }

        private static void CreateRibbon(UIControlledApplication app)
        {
            const string tabName = "Hebrew Tools";

            try { app.CreateRibbonTab(tabName); }
            catch { /* Tab may already exist */ }

            RibbonPanel panel = app.CreateRibbonPanel(tabName, "Export");

            var buttonData = new PushButtonData(
                name:               "HebExport",
                text:               "Export\n(Hebrew Fix)",
                assemblyName:       AssemblyPath,
                className:          "HebrewRevitExporter.Commands.ExportCommand")
            {
                ToolTip        = "Export sheets to PDF / DWG / DWF with correct Hebrew text rendering",
                LongDescription = "Uses image-based rendering to bypass Revit's vector-export Hebrew bug.\n" +
                                  "PDF output is pixel-perfect. DWG/DWF use Revit's native engine."
            };

            panel.AddItem(buttonData);
        }
    }
}
