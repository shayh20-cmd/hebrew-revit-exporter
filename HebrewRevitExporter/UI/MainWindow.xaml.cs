using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;   // FolderBrowserDialog
using Autodesk.Revit.DB;
using HebrewRevitExporter.Export;
using HebrewRevitExporter.Helpers;
using HebrewRevitExporter.Models;
using PdfMode = HebrewRevitExporter.Models.PdfMode;

namespace HebrewRevitExporter.UI
{
    public partial class MainWindow : Window
    {
        private readonly Document          _doc;
        private readonly List<SheetInfo>   _allSheets;
        private CancellationTokenSource?   _cts;

        // ── Constructor ───────────────────────────────────────────────────
        public MainWindow(Document doc)
        {
            InitializeComponent();
            _doc       = doc;
            _allSheets = RevitHelper.GetAllSheets(doc);

            PopulateSheetList(_allSheets);
            RefreshProfiles();
        }

        // ── Sheet list ────────────────────────────────────────────────────
        private void PopulateSheetList(IEnumerable<SheetInfo> sheets)
        {
            SheetListView.ItemsSource = new List<SheetInfo>(sheets);
            UpdateCounts();
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            var q = SearchBox.Text.ToLowerInvariant();
            var filtered = string.IsNullOrWhiteSpace(q)
                ? _allSheets
                : _allSheets.Where(s =>
                    s.SheetNumber.ToLowerInvariant().Contains(q) ||
                    s.SheetName.ToLowerInvariant().Contains(q));
            PopulateSheetList(filtered);
        }

        private void SelectAll_Click(object sender, RoutedEventArgs e)
        {
            foreach (var s in CurrentList()) s.IsSelected = true;
            SheetListView.Items.Refresh();
            UpdateCounts();
        }

        private void ClearAll_Click(object sender, RoutedEventArgs e)
        {
            foreach (var s in _allSheets) s.IsSelected = false;
            SheetListView.Items.Refresh();
            UpdateCounts();
        }

        private void SelectAllHeader_Click(object sender, RoutedEventArgs e)
        {
            if (sender is System.Windows.Controls.CheckBox cb)
            {
                bool check = cb.IsChecked == true;
                foreach (var s in CurrentList()) s.IsSelected = check;
                SheetListView.Items.Refresh();
                UpdateCounts();
            }
        }

        private void Sheet_CheckChanged(object sender, RoutedEventArgs e) => UpdateCounts();

        private void UpdateCounts()
        {
            int count = _allSheets.Count(s => s.IsSelected);
            string txt = $"{count} sheet{(count != 1 ? "s" : "")} selected";
            SheetCountLabel.Text = txt;
            SelCountLabel.Text   = txt;
        }

        // ── Settings panel ────────────────────────────────────────────────
        private void Format_Changed(object sender, RoutedEventArgs e)
        {
            if (GrpPdf == null) return;
            GrpPdf.Visibility = ChkPdf.IsChecked == true ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
            GrpDwg.Visibility = ChkDwg.IsChecked == true ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
        }

        private void Merge_Changed(object sender, RoutedEventArgs e)
        {
            if (PnlMergeName == null) return;
            PnlMergeName.Visibility = ChkMerge.IsChecked == true ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
        }

        private void PdfMode_Changed(object sender, RoutedEventArgs e)
        {
            if (PnlImageOpts == null) return;
            bool vector = RbModeVector.IsChecked == true;
            PnlImageOpts.Visibility  = vector ? System.Windows.Visibility.Collapsed : System.Windows.Visibility.Visible;
            PnlVectorInfo.Visibility = vector ? System.Windows.Visibility.Visible   : System.Windows.Visibility.Collapsed;
        }

        private void BrowseFolder_Click(object sender, RoutedEventArgs e)
        {
            using var dlg = new FolderBrowserDialog
            {
                Description  = "Select export output folder",
                ShowNewFolderButton = true
            };
            if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                TxtFolder.Text = dlg.SelectedPath;
        }

        // ── Profiles ──────────────────────────────────────────────────────
        private void RefreshProfiles()
        {
            CmbProfiles.ItemsSource     = null;
            CmbProfiles.ItemsSource     = ProfileManager.LoadAll();
            CmbProfiles.SelectedIndex   = -1;
        }

        private void Profile_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CmbProfiles.SelectedItem is ExportProfile profile)
                ApplyProfile(profile);
        }

        private void SaveProfile_Click(object sender, RoutedEventArgs e)
        {
            var name = TxtProfileName.Text.Trim();
            if (string.IsNullOrWhiteSpace(name)) return;

            ProfileManager.Save(new ExportProfile { Name = name, Settings = BuildSettings() });
            RefreshProfiles();
        }

        private void DeleteProfile_Click(object sender, RoutedEventArgs e)
        {
            if (CmbProfiles.SelectedItem is ExportProfile p)
            {
                ProfileManager.Delete(p.Name);
                RefreshProfiles();
            }
        }

        private void ApplyProfile(ExportProfile profile)
        {
            var s = profile.Settings;
            ChkPdf.IsChecked   = s.ExportPdf;
            ChkDwg.IsChecked   = s.ExportDwg;
            ChkDwf.IsChecked   = s.ExportDwf;
            ChkMerge.IsChecked = s.MergePdfs;
            TxtMergedName.Text = s.MergedPdfName;
            TxtTemplate.Text   = s.FilenameTemplate;
            ChkOpenAfter.IsChecked = s.OpenFolderAfter;
            if (!string.IsNullOrEmpty(s.OutputFolder))
                TxtFolder.Text = s.OutputFolder;

            CmbDpi.SelectedIndex = s.PdfDpi switch
            {
                150 => 0, 600 => 2, _ => 1
            };
            CmbDwgVer.SelectedIndex = s.DwgVersion switch
            {
                "R2010" => 0, "R2013" => 1, _ => 2
            };
        }

        // ── Export ────────────────────────────────────────────────────────
        private async void Export_Click(object sender, RoutedEventArgs e)
        {
            var sheets = _allSheets.Where(s => s.IsSelected).ToList();
            if (sheets.Count == 0)
            {
                Msg("Please select at least one sheet.", "No Sheets Selected", MessageBoxImage.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(TxtFolder.Text))
            {
                Msg("Please select an output folder.", "No Output Folder", MessageBoxImage.Warning);
                return;
            }
            var settings = BuildSettings();
            if (!settings.ExportPdf && !settings.ExportDwg && !settings.ExportDwf)
            {
                Msg("Please select at least one format (PDF / DWG / DWF).", "No Format", MessageBoxImage.Warning);
                return;
            }

            BtnExport.IsEnabled = false;
            _cts = new CancellationTokenSource();

            try
            {
                var engine = new ExportEngine(_doc, settings);
                engine.ProgressChanged += (_, args) =>
                {
                    TxtStatus.Text      = args.Message;
                    ProgressBar.Value   = args.Percent;
                };

                await engine.ExportAsync(sheets, _cts.Token);

                TxtStatus.Text    = $"Export complete — {sheets.Count} sheet(s) exported.";
                ProgressBar.Value = 100;
                Msg(
                    $"Export completed successfully!\n\n" +
                    $"{sheets.Count} sheet(s) exported to:\n{settings.OutputFolder}",
                    "Export Complete", MessageBoxImage.Information);
            }
            catch (OperationCanceledException)
            {
                TxtStatus.Text    = "Export cancelled.";
                ProgressBar.Value = 0;
            }
            catch (Exception ex)
            {
                TxtStatus.Text = $"Error: {ex.Message}";
                Msg($"Export failed:\n\n{ex.Message}", "Export Error", MessageBoxImage.Error);
            }
            finally
            {
                BtnExport.IsEnabled = true;
                _cts = null;
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e) => Close();

        // ── Helpers ───────────────────────────────────────────────────────
        private ExportSettings BuildSettings()
        {
            int[] dpiMap = { 150, 300, 600 };

            return new ExportSettings
            {
                ExportPdf        = ChkPdf.IsChecked == true,
                ExportDwg        = ChkDwg.IsChecked == true,
                ExportDwf        = ChkDwf.IsChecked == true,
                PdfMode          = RbModeVector.IsChecked == true ? PdfMode.VectorPrint : PdfMode.ImageBased,
                PdfDpi           = dpiMap[Math.Max(0, CmbDpi.SelectedIndex)],
                MergePdfs        = ChkMerge.IsChecked == true,
                MergedPdfName    = TxtMergedName.Text.Trim(),
                DwgVersion       = ((CmbDwgVer.SelectedItem as ComboBoxItem)?.Tag as string) ?? "R2018",
                OutputFolder     = TxtFolder.Text,
                FilenameTemplate = TxtTemplate.Text,
                OpenFolderAfter  = ChkOpenAfter.IsChecked == true
            };
        }

        private List<SheetInfo> CurrentList() =>
            SheetListView.ItemsSource as List<SheetInfo> ?? new List<SheetInfo>();

        private void Msg(string text, string title, MessageBoxImage icon) =>
            System.Windows.MessageBox.Show(this, text, title, MessageBoxButton.OK, icon);
    }
}
