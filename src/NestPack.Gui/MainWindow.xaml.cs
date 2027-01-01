using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Microsoft.UI;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using NestPack.Bundle;
using NestPack.Localization;
using NestPack.Services;
using Windows.ApplicationModel.DataTransfer;
using Windows.Graphics;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.Storage.Streams;
using Windows.UI;
using WinRT.Interop;

namespace NestPack;

/// <summary>Row model for the cache ListView (classic Binding).</summary>
public sealed class CacheRow
{
    public string AppName { get; init; } = "";
    public string Subtitle { get; init; } = "";
    public string SizeText { get; init; } = "";
    public string DirectoryPath { get; init; } = "";
    public string OpenTip { get; init; } = "";
    public string DeleteTip { get; init; } = "";
}

public partial class MainWindow : Window
{
    public sealed class ExeOption
    {
        public string RelativePath { get; init; } = "";
        public string FullPath { get; init; } = "";
        public long Size { get; init; }
        public int Depth { get; init; }
        public string Display => $"{RelativePath}    ·    {Format.Bytes(Size)}";
    }

    private sealed class FolderData
    {
        public string FullPath { get; init; } = "";
        public int FileCount { get; set; }
        public int FolderCount { get; set; }
        public long TotalSize { get; set; }
        public List<ExeOption> Exes { get; } = new();
    }

    private readonly ObservableCollection<RecentItem> _recent = new();
    private readonly ObservableCollection<CacheRow> _cacheRows = new();
    private readonly List<LanguageOption> _languageChoices = new();
    private LanguageOption? _autoLanguageOption;
    private List<CacheEntryInfo> _cacheEntries = new();

    private FolderData? _folder;
    private byte[]? _customIconBytes;
    private bool _ready;
    private bool _updating;
    private bool _isBuilding;
    private bool _nameEdited;
    private bool _versionEdited;
    private bool _outputEdited;
    private bool _cacheRefreshRunning;
    private bool _selectingLanguage;
    private string? _lastOutputPath;
    private double _progressFraction;
    private long _cacheTotalBytes;
    private Brush? _dropNormalStroke;
    private Brush? _dropNormalBackground;

    public MainWindow()
    {
        InitializeComponent();
        Title = "NestPack";
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        try { SystemBackdrop = new MicaBackdrop { Kind = MicaKind.Base }; }
        catch { /* Windows 10 falls back to the default solid window background. */ }

        ConfigureWindow();
        RootGrid.Loaded += (_, _) => UpdateTitleBarColors();
        RootGrid.ActualThemeChanged += (_, _) => UpdateTitleBarColors();

        _dropNormalStroke = DropZoneDash.Stroke;
        _dropNormalBackground = DropZone.Background;
        RecentList.ItemsSource = _recent;
        CacheList.ItemsSource = _cacheRows;

        Loc.Changed += ApplyLanguage;
        _ready = true;
        NavView.SelectedItem = NavPack;
        InitializeLanguageChoices();
        ApplyLanguage();
        LoadRecent();
        UpdateIconPreview();
        UpdateBuildButtonState();
    }

    private void ConfigureWindow()
    {
        try
        {
            DisplayArea area = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary);
            RectInt32 wa = area.WorkArea;
            int w = Math.Min(1180, Math.Max(900, wa.Width - 40));
            int h = Math.Min(800, Math.Max(640, wa.Height - 40));
            AppWindow.Resize(new SizeInt32(w, h));
            AppWindow.Move(new PointInt32(wa.X + (wa.Width - w) / 2, wa.Y + (wa.Height - h) / 2));
            string icon = Path.Combine(AppContext.BaseDirectory, "Assets", "app.ico");
            if (File.Exists(icon)) AppWindow.SetIcon(icon);
        }
        catch
        {
            // Keep the default window placement if the display API is unavailable.
        }
    }

    private void UpdateTitleBarColors()
    {
        try
        {
            var bar = AppWindow.TitleBar;
            bool dark = RootGrid.ActualTheme == ElementTheme.Dark;
            Color fg = dark ? Color.FromArgb(255, 255, 255, 255) : Color.FromArgb(255, 27, 27, 27);
            Color inactive = dark ? Color.FromArgb(255, 140, 140, 140) : Color.FromArgb(255, 120, 120, 120);
            bar.ButtonBackgroundColor = Colors.Transparent;
            bar.ButtonInactiveBackgroundColor = Colors.Transparent;
            bar.ButtonForegroundColor = fg;
            bar.ButtonInactiveForegroundColor = inactive;
            bar.ButtonHoverForegroundColor = fg;
            bar.ButtonPressedForegroundColor = fg;
            bar.ButtonHoverBackgroundColor = dark ? Color.FromArgb(30, 255, 255, 255) : Color.FromArgb(15, 0, 0, 0);
            bar.ButtonPressedBackgroundColor = dark ? Color.FromArgb(50, 255, 255, 255) : Color.FromArgb(25, 0, 0, 0);
        }
        catch
        {
            // Caption colors are cosmetic.
        }
    }

    // ------------------------------------------------------------------
    // Navigation / localization
    // ------------------------------------------------------------------

    private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (!_ready) return;
        if (args.SelectedItem is NavigationViewItem item && item.Tag is string tag) ShowPage(tag);
    }

    private void ShowPage(string tag)
    {
        PagePack.Visibility = tag == "pack" ? Visibility.Visible : Visibility.Collapsed;
        PageCache.Visibility = tag == "cache" ? Visibility.Visible : Visibility.Collapsed;
        PageAbout.Visibility = tag == "about" ? Visibility.Visible : Visibility.Collapsed;
        PackInfoBar.IsOpen = false;
        CacheInfoBar.IsOpen = false;
        if (tag == "cache") _ = RefreshCacheAsync();
    }

    private void ApplyLanguage()
    {
        if (!_ready) return;
        bool prev = _updating;
        _updating = true;

        RootGrid.FlowDirection = Loc.IsRtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

        // Navigation
        PaneHeaderText.Text = Loc.T("nav.workspace");
        NavPack.Content = Loc.T("nav.pack");
        NavCache.Content = Loc.T("nav.cache");
        NavAbout.Content = Loc.T("nav.about");
        PaneFooterSub.Text = Loc.T("app.tagline");

        // Pack page
        PackTitle.Text = Loc.T("pack.title");
        PackSubtitle.Text = Loc.T("pack.subtitle");
        Card1Title.Text = Loc.T("pack.card1.title");
        Card1Hint.Text = Loc.T("pack.card1.hint");
        DropTitle.Text = Loc.T("pack.drop.title");
        DropSubtitle.Text = Loc.T("pack.drop.subtitle");
        DropChangeText.Text = Loc.T("pack.drop.change");
        MainExeLabel.Text = Loc.T("pack.mainexe");
        MainExeSubLabel.Text = Loc.T("pack.mainexe.sub");
        Card2Title.Text = Loc.T("pack.card2.title");
        AppNameLabel.Text = Loc.T("pack.appname");
        VersionLabel.Text = Loc.T("pack.version");
        OutputLabel.Text = Loc.T("pack.output");
        BrowseOutputBtn.Content = Loc.T("pack.browse");
        OutputHint.Text = Loc.T("pack.output.hint");
        CompressionLabel.Text = Loc.T("pack.compression");
        CompNoneTitle.Text = Loc.T("pack.comp.none");
        CompNoneDesc.Text = Loc.T("pack.comp.none.desc");
        CompOptimalTitle.Text = Loc.T("pack.comp.optimal");
        CompOptimalDesc.Text = Loc.T("pack.comp.optimal.desc");
        CompSmallestTitle.Text = Loc.T("pack.comp.smallest");
        CompSmallestDesc.Text = Loc.T("pack.comp.smallest.desc");
        SummaryTitle.Text = Loc.T("pack.summary.title");
        SummaryFilesLabel.Text = Loc.T("pack.summary.files");
        SummarySizeLabel.Text = Loc.T("pack.summary.size");
        SummaryFoldersLabel.Text = Loc.T("pack.summary.folders");
        ChangeIconBtn.Content = Loc.T("pack.icon.change");
        ResetIconBtn.Content = Loc.T("pack.icon.reset");
        if (!_isBuilding) BuildButtonText.Text = Loc.T("pack.build");
        OpenOutputBtn.Content = Loc.T("pack.open_folder");
        CopyPathBtn.Content = Loc.T("pack.copy.path");
        PackFootnote.Text = Loc.T("pack.footnote");
        PackDisclaimer.Text = Loc.T("pack.disclaimer");
        RecentTitle.Text = Loc.T("pack.recent");

        // Cache page
        CacheTitle.Text = Loc.T("cache.title");
        CacheSubtitle.Text = Loc.T("cache.subtitle");
        CacheTotalLabel.Text = Loc.T("cache.total");
        OpenCacheFolderBtn.Content = Loc.T("cache.open_folder");
        ClearCacheBtn.Content = Loc.T("cache.clear");
        ToolTipService.SetToolTip(RefreshCacheBtn, Loc.T("cache.refresh_tip"));
        CachePathText.Text = CacheService.CacheRoot;
        CacheListHint.Text = Loc.T("cache.list.hint");
        CacheEmptyTitle.Text = Loc.T("cache.empty.title");
        CacheEmptyText.Text = Loc.T("cache.empty.text");

        // About page
        AboutTitle.Text = Loc.T("about.title");
        AboutSubtitle.Text = Loc.T("about.subtitle");
        AboutTagline.Text = Loc.T("about.tagline");
        AboutDesc.Text = Loc.T("about.desc");
        AboutBadge1.Text = Loc.T("about.badge1");
        AboutBadge2.Text = Loc.T("about.badge2");
        AboutBadge3.Text = Loc.T("about.badge3");
        AboutHowTitle.Text = Loc.T("about.how.title");
        AboutHow1Title.Text = Loc.T("about.how.1.title");
        AboutHow1Text.Text = Loc.T("about.how.1.text");
        AboutHow2Title.Text = Loc.T("about.how.2.title");
        AboutHow2Text.Text = Loc.T("about.how.2.text");
        AboutHow3Title.Text = Loc.T("about.how.3.title");
        AboutHow3Text.Text = Loc.T("about.how.3.text");
        AboutNotesTitle.Text = Loc.T("about.notes.title");
        AboutNote1.Text = Loc.T("about.note.1");
        AboutNote2.Text = Loc.T("about.note.2");
        AboutNote3.Text = Loc.T("about.note.3");
        AboutNote4.Text = Loc.T("about.note.4");
        AboutLangTitle.Text = Loc.T("about.lang.title");
        AboutLangLabel.Text = Loc.T("about.lang.label");
        AboutLangHint.Text = Loc.T("about.lang.hint");
        AboutSecurityTitle.Text = Loc.T("about.security.title");
        AboutSecurityText.Text = Loc.T("about.security.body");
        AboutSecurityNote.Text = Loc.T("about.security.note");
        AboutLicenseTitle.Text = Loc.T("about.license.title");
        AboutLicenseText.Text = Loc.T("about.license.text");
        AboutComponent.Text = Loc.T("about.component");
        AboutFooter.Text = Loc.T("about.footer");

        _updating = prev;

        if (_autoLanguageOption is not null) _autoLanguageOption.Name = Loc.T("about.lang.auto");
        UpdateSummaryIdentity();
        UpdateMainExeHint();
        UpdateIconPreview();
        UpdateBuildButtonState();
        RenderRecent();
        RenderCacheRows();
        PackInfoBar.IsOpen = false;
        CacheInfoBar.IsOpen = false;
    }

    private void InitializeLanguageChoices()
    {
        _selectingLanguage = true;
        _languageChoices.Clear();
        _autoLanguageOption = new LanguageOption("auto", Loc.T("about.lang.auto"));
        _languageChoices.Add(_autoLanguageOption);
        _languageChoices.AddRange(Languages.All.Select(l => new LanguageOption(l.Code, l.NativeName)));
        LanguageCombo.ItemsSource = _languageChoices;
        string current = string.IsNullOrWhiteSpace(LanguageSettings.OverrideCode) ? "auto" : LanguageSettings.OverrideCode;
        LanguageCombo.SelectedItem = _languageChoices.FirstOrDefault(i => i.Code.Equals(current, StringComparison.OrdinalIgnoreCase)) ?? _autoLanguageOption;
        _selectingLanguage = false;
    }

    private void LanguageCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_ready || _selectingLanguage) return;
        if (LanguageCombo.SelectedItem is not LanguageOption option) return;
        if (string.Equals(option.Code, LanguageSettings.OverrideCode, StringComparison.OrdinalIgnoreCase)) return;
        LanguageSettings.OverrideCode = option.Code;
        LanguageSettings.Save();
        Loc.SetLanguage(option.Code);
    }

    private void ShowPackInfo(InfoBarSeverity severity, string message)
    {
        PackInfoBar.Severity = severity;
        PackInfoBar.Message = message;
        PackInfoBar.IsOpen = true;
    }

    private void ShowCacheInfo(InfoBarSeverity severity, string message)
    {
        CacheInfoBar.Severity = severity;
        CacheInfoBar.Message = message;
        CacheInfoBar.IsOpen = true;
    }

    // ------------------------------------------------------------------
    // Folder selection
    // ------------------------------------------------------------------

    private void DropZone_Tapped(object sender, TappedRoutedEventArgs e)
    {
        if (_isBuilding) return;
        _ = PickFolderAsync();
    }

    private async Task PickFolderAsync()
    {
        try
        {
            var picker = new FolderPicker { SuggestedStartLocation = PickerLocationId.Desktop };
            picker.FileTypeFilter.Add("*");
            InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(this));
            StorageFolder? folder = await picker.PickSingleFolderAsync();
            if (folder is not null) LoadFolder(folder.Path);
        }
        catch (Exception ex)
        {
            ShowPackInfo(InfoBarSeverity.Error, Loc.F("error.folder.read", ex.Message));
        }
    }

    private void DropZone_DragOver(object sender, DragEventArgs e)
    {
        bool ok = !_isBuilding
                  && e.DataView.Contains(StandardDataFormats.StorageItems);
        e.AcceptedOperation = ok ? DataPackageOperation.Copy : DataPackageOperation.None;
        e.Handled = true;
        SetDropHover(ok);
    }

    private void DropZone_DragLeave(object sender, DragEventArgs e) => SetDropHover(false);

    private void SetDropHover(bool hover)
    {
        if (hover)
        {
            DropZoneDash.Stroke = new SolidColorBrush(Color.FromArgb(255, 0, 120, 212));
            DropZoneDash.StrokeThickness = 2;
            DropZone.Background = new SolidColorBrush(Color.FromArgb(20, 0, 120, 212));
        }
        else
        {
            if (_dropNormalStroke is not null) DropZoneDash.Stroke = _dropNormalStroke;
            if (_dropNormalBackground is not null) DropZone.Background = _dropNormalBackground;
            DropZoneDash.StrokeThickness = 1.5;
        }
    }

    private async void DropZone_Drop(object sender, DragEventArgs e)
    {
        SetDropHover(false);
        if (_isBuilding) return;
        if (!e.DataView.Contains(StandardDataFormats.StorageItems)) return;
        try
        {
            IReadOnlyList<IStorageItem> items = await e.DataView.GetStorageItemsAsync();
            StorageFolder? folder = items.OfType<StorageFolder>().FirstOrDefault();
            if (folder is not null) LoadFolder(folder.Path);
            else ShowPackInfo(InfoBarSeverity.Error, Loc.T("error.drop.file"));
        }
        catch (Exception ex)
        {
            ShowPackInfo(InfoBarSeverity.Error, Loc.F("error.folder.read", ex.Message));
        }
    }

    private void LoadFolder(string path)
    {
        if (_isBuilding) return;
        string full;
        try
        {
            full = Path.GetFullPath(path.Trim().Trim('"'));
        }
        catch
        {
            ShowPackInfo(InfoBarSeverity.Error, Loc.T("error.folder.invalid"));
            return;
        }
        if (!Directory.Exists(full))
        {
            ShowPackInfo(InfoBarSeverity.Error, Loc.F("error.folder.missing", path));
            return;
        }

        try
        {
            FolderData data = ScanFolder(full);
            _folder = data;
            _nameEdited = false;
            _versionEdited = false;
            _outputEdited = false;
            _customIconBytes = null;

            _updating = true;
            DropEmptyPanel.Visibility = Visibility.Collapsed;
            DropSelectedPanel.Visibility = Visibility.Visible;
            string displayName = Path.GetFileName(full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            if (string.IsNullOrEmpty(displayName)) displayName = full;
            FolderNameText.Text = displayName;
            FolderPathText.Text = full;
            ToolTipService.SetToolTip(FolderPathText, full);
            FolderStatsText.Text = $"{data.FileCount:N0} · {data.FolderCount:N0} · {Format.Bytes(data.TotalSize)}";
            SummaryFiles.Text = data.FileCount.ToString("N0");
            SummarySize.Text = Format.Bytes(data.TotalSize);
            SummaryFolders.Text = data.FolderCount.ToString("N0");

            MainExeCombo.ItemsSource = data.Exes;
            ExeOption? def = data.Exes.Count > 0 ? data.Exes[0] : null;
            MainExeCombo.SelectedItem = def;
            if (def is not null)
            {
                ApplyMainExeDefaults(def);
            }
            else
            {
                AppNameBox.Text = "";
                VersionBox.Text = "1.0.0";
                OutputBox.Text = "";
            }
            _updating = false;

            UpdateSummaryIdentity();
            UpdateMainExeHint();
            UpdateIconPreview();
            HideBuildSuccess();
            PackInfoBar.IsOpen = false;
            UpdateBuildButtonState();
        }
        catch (Exception ex)
        {
            _updating = false;
            ShowPackInfo(InfoBarSeverity.Error, Loc.F("error.folder.read", ex.Message));
        }
    }

    private static FolderData ScanFolder(string root)
    {
        var data = new FolderData { FullPath = root };
        var stack = new Stack<(string Dir, string Rel, int Depth)>();
        stack.Push((root, "", 0));
        while (stack.Count > 0)
        {
            var (dir, rel, depth) = stack.Pop();
            IEnumerable<FileSystemInfo> infos;
            try { infos = new DirectoryInfo(dir).EnumerateFileSystemInfos(); }
            catch { continue; }

            foreach (FileSystemInfo info in infos)
            {
                try
                {
                    if ((info.Attributes & System.IO.FileAttributes.ReparsePoint) != 0) continue;
                    string childRel = rel.Length == 0 ? info.Name : rel + "\\" + info.Name;
                    if (info is DirectoryInfo d)
                    {
                        data.FolderCount++;
                        stack.Push((d.FullName, childRel, depth + 1));
                    }
                    else if (info is FileInfo f)
                    {
                        data.FileCount++;
                        data.TotalSize += f.Length;
                        if (f.Extension.Equals(".exe", StringComparison.OrdinalIgnoreCase) && data.Exes.Count < 500)
                        {
                            data.Exes.Add(new ExeOption
                            {
                                RelativePath = childRel,
                                FullPath = f.FullName,
                                Size = f.Length,
                                Depth = depth,
                            });
                        }
                    }
                }
                catch
                {
                    // Skip entries that disappear during the scan.
                }
            }
        }

        data.Exes.Sort((a, b) =>
        {
            int c = a.Depth.CompareTo(b.Depth);
            if (c != 0) return c;
            c = b.Size.CompareTo(a.Size);
            if (c != 0) return c;
            return StringComparer.OrdinalIgnoreCase.Compare(a.RelativePath, b.RelativePath);
        });
        return data;
    }

    private void MainExeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_ready || _updating || _isBuilding) return;
        if (MainExeCombo.SelectedItem is ExeOption exe)
        {
            _updating = true;
            ApplyMainExeDefaults(exe);
            _updating = false;
        }
        UpdateSummaryIdentity();
        UpdateMainExeHint();
        UpdateIconPreview();
        HideBuildSuccess();
        PackInfoBar.IsOpen = false;
        UpdateBuildButtonState();
    }

    private void ApplyMainExeDefaults(ExeOption exe)
    {
        if (!_nameEdited || string.IsNullOrWhiteSpace(AppNameBox.Text))
        {
            AppNameBox.Text = Path.GetFileNameWithoutExtension(exe.RelativePath);
        }
        if (!_versionEdited)
        {
            VersionBox.Text = ReadVersion(exe.FullPath);
        }
        if (!_outputEdited)
        {
            UpdateAutoOutput();
        }
    }

    private static string ReadVersion(string exePath)
    {
        try
        {
            FileVersionInfo info = FileVersionInfo.GetVersionInfo(exePath);
            string? v = info.FileVersion;
            if (string.IsNullOrWhiteSpace(v)) v = info.ProductVersion;
            if (!string.IsNullOrWhiteSpace(v))
            {
                v = v.Trim();
                int space = v.IndexOf(' ');
                if (space > 0) v = v[..space];
                int plus = v.IndexOf('+');
                if (plus > 0) v = v[..plus];
                if (v.Length > 0 && v.Length <= 40) return v;
            }
        }
        catch
        {
            // Use the default below.
        }
        return "1.0.0";
    }

    private static string GetDefaultOutputDir()
    {
        string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        if (string.IsNullOrEmpty(docs)) docs = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (string.IsNullOrEmpty(docs)) docs = Path.GetTempPath();
        return Path.Combine(docs, "NestPack");
    }

    private void UpdateAutoOutput()
    {
        if (_folder is null) return;
        string name = AppNameBox.Text.Trim();
        if (name.Length == 0) name = "MyApp";
        string path = Path.Combine(GetDefaultOutputDir(), Format.SafeFileName(name) + ".exe");
        bool prev = _updating;
        _updating = true;
        OutputBox.Text = path;
        _updating = prev;
    }

    // ------------------------------------------------------------------
    // Summary / icons / inputs
    // ------------------------------------------------------------------

    private void UpdateSummaryIdentity()
    {
        if (_folder is null)
        {
            SummaryAppName.Text = Loc.T("pack.summary.empty");
            SummarySubLine.Text = Loc.T("pack.summary.empty.sub");
            return;
        }

        string name = AppNameBox.Text.Trim();
        string version = VersionBox.Text.Trim();
        if (version.Length == 0) version = "1.0.0";
        SummaryAppName.Text = name.Length == 0 ? Loc.T("pack.summary.unnamed") : name;
        if (MainExeCombo.SelectedItem is ExeOption exe)
        {
            SummarySubLine.Text = Loc.F("cache.item.subtitle", Path.GetFileName(exe.RelativePath), "v" + version);
        }
        else
        {
            SummarySubLine.Text = Loc.T("pack.mainexe.empty");
        }
    }

    private void UpdateMainExeHint()
    {
        if (_folder is null)
        {
            MainExeHint.Text = Loc.T("pack.mainexe.hint");
        }
        else if (MainExeCombo.SelectedItem is ExeOption)
        {
            MainExeHint.Text = Loc.T("pack.mainexe.hint");
        }
        else
        {
            MainExeHint.Text = Loc.T("pack.mainexe.empty");
        }
    }

    private static ImageSource CreateDefaultIconSource() =>
        new BitmapImage(new Uri("ms-appx:///Assets/app-icon.png"));

    private static async Task<ImageSource> CreateIconSourceAsync(byte[] ico)
    {
        try
        {
            byte[]? png = null;
            if (IconCodec.TryParseIco(ico, out List<IconFrame> frames, out _))
            {
                IconFrame? best = frames
                    .OrderByDescending(f => f.PixelWidth)
                    .ThenByDescending(f => f.PixelHeight)
                    .FirstOrDefault(f => f.Data.Length > 8 && f.Data[0] == 0x89 && f.Data[1] == 0x50 && f.Data[2] == 0x4E && f.Data[3] == 0x47);
                if (best is not null) png = best.Data;
            }

            byte[]? payload = png ?? (ico.Length > 4 && ico[0] == 0 ? ico : null);
            if (payload is null) return CreateDefaultIconSource();

            var stream = new InMemoryRandomAccessStream();
            var writer = new DataWriter(stream.GetOutputStreamAt(0));
            writer.WriteBytes(payload);
            await writer.StoreAsync();
            await writer.FlushAsync();
            writer.DetachStream();
            stream.Seek(0);
            var bitmap = new BitmapImage();
            await bitmap.SetSourceAsync(stream);
            return bitmap;
        }
        catch
        {
            return CreateDefaultIconSource();
        }
    }

    private async void UpdateIconPreview()
    {
        ExeOption? exe = MainExeCombo.SelectedItem as ExeOption;
        byte[]? extracted = null;
        if (exe is not null)
        {
            try { extracted = IconExtractor.TryExtractIco(exe.FullPath); }
            catch { extracted = null; }
        }

        byte[]? effective = _customIconBytes ?? extracted;
        string sourceKey = _customIconBytes is not null
            ? "pack.icon.custom"
            : extracted is not null ? "pack.icon.main" : "pack.icon.default";
        IconSourceText.Text = Loc.F("pack.icon.label", Loc.T(sourceKey));
        ResetIconBtn.Visibility = _customIconBytes is not null ? Visibility.Visible : Visibility.Collapsed;

        ImageSource summary = effective is not null
            ? await CreateIconSourceAsync(effective)
            : CreateDefaultIconSource();
        SummaryIconImage.Source = summary;
        MainExeIconImage.Source = extracted is not null
            ? await CreateIconSourceAsync(extracted)
            : CreateDefaultIconSource();
    }

    private void ResetIconBtn_Click(object sender, RoutedEventArgs e)
    {
        _customIconBytes = null;
        UpdateIconPreview();
        OnInputsChanged();
    }

    private async void ChooseIcon_Click(object sender, RoutedEventArgs e)
    {
        if (_isBuilding) return;
        try
        {
            var picker = new FileOpenPicker { SuggestedStartLocation = PickerLocationId.DocumentsLibrary };
            picker.FileTypeFilter.Add(".ico");
            InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(this));
            StorageFile? file = await picker.PickSingleFileAsync();
            if (file is null) return;
            byte[] bytes = File.ReadAllBytes(file.Path);
            if (!IconCodec.TryParseIco(bytes, out _, out string? error))
            {
                ShowPackInfo(InfoBarSeverity.Error, Loc.F("error.icon.invalid", error ?? ""));
                return;
            }
            _customIconBytes = bytes;
            UpdateIconPreview();
            OnInputsChanged();
        }
        catch (Exception ex)
        {
            ShowPackInfo(InfoBarSeverity.Error, Loc.F("error.icon.read", ex.Message));
        }
    }

    private void AppNameBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_ready || _updating) return;
        _nameEdited = !string.IsNullOrWhiteSpace(AppNameBox.Text);
        if (!_outputEdited) UpdateAutoOutput();
        UpdateSummaryIdentity();
        OnInputsChanged();
    }

    private void VersionBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_ready || _updating) return;
        _versionEdited = true;
        UpdateSummaryIdentity();
        OnInputsChanged();
    }

    private void OutputBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_ready || _updating) return;
        _outputEdited = true;
        OnInputsChanged();
    }

    private void OutputBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (!_ready || _updating || _isBuilding) return;
        string text = OutputBox.Text.Trim().Trim('"');
        if (text.Length == 0)
        {
            if (_folder is not null)
            {
                _outputEdited = false;
                UpdateAutoOutput();
                UpdateBuildButtonState();
            }
            return;
        }

        try
        {
            string full = Path.GetFullPath(text);
            if (!full.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) full += ".exe";
            bool prev = _updating;
            _updating = true;
            OutputBox.Text = full;
            _updating = prev;
            _outputEdited = true;
            UpdateBuildButtonState();
        }
        catch
        {
            // Let the user correct the raw text.
        }
    }

    private async void BrowseOutput_Click(object sender, RoutedEventArgs e)
    {
        if (_isBuilding) return;
        try
        {
            string name = AppNameBox.Text.Trim();
            if (name.Length == 0) name = "MyApp";
            var picker = new FileSavePicker
            {
                SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
                SuggestedFileName = Format.SafeFileName(name),
            };
            picker.FileTypeChoices.Add("EXE", new List<string> { ".exe" });
            InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(this));
            StorageFile? file = await picker.PickSaveFileAsync();
            if (file is null) return;
            bool prev = _updating;
            _updating = true;
            OutputBox.Text = file.Path;
            _updating = prev;
            _outputEdited = true;
            OnInputsChanged();
        }
        catch (Exception ex)
        {
            ShowPackInfo(InfoBarSeverity.Error, ex.Message);
        }
    }

    private void OnInputsChanged()
    {
        if (_isBuilding) return;
        HideBuildSuccess();
        if (PackInfoBar.IsOpen) PackInfoBar.IsOpen = false;
        UpdateBuildButtonState();
    }

    private void UpdateBuildButtonState()
    {
        if (!_ready || BuildButton is null) return;
        BuildButton.IsEnabled = !_isBuilding
                                && _folder is not null
                                && MainExeCombo.SelectedItem is ExeOption
                                && !string.IsNullOrWhiteSpace(AppNameBox.Text)
                                && !string.IsNullOrWhiteSpace(OutputBox.Text);
    }

    private void HideBuildSuccess()
    {
        if (BuildSuccessPanel is not null) BuildSuccessPanel.Visibility = Visibility.Collapsed;
    }

    private void Comp_Checked(object sender, RoutedEventArgs e)
    {
        // Compression choice is read on demand by GetCompression().
    }

    // ------------------------------------------------------------------
    // Build
    // ------------------------------------------------------------------

    private BundleCompression GetCompression()
    {
        if (CompNone.IsChecked == true) return BundleCompression.None;
        if (CompSmallest.IsChecked == true) return BundleCompression.Smallest;
        return BundleCompression.Optimal;
    }

    private async void BuildButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isBuilding) return;
        PackInfoBar.IsOpen = false;

        if (_folder is null)
        {
            ShowPackInfo(InfoBarSeverity.Error, Loc.T("pack.no_folder.error"));
            return;
        }
        if (MainExeCombo.SelectedItem is not ExeOption exe)
        {
            ShowPackInfo(InfoBarSeverity.Error, Loc.T("pack.no_exe.error"));
            return;
        }
        string appName = AppNameBox.Text.Trim();
        if (appName.Length == 0)
        {
            ShowPackInfo(InfoBarSeverity.Error, Loc.T("pack.no_name.error"));
            return;
        }
        string version = VersionBox.Text.Trim();
        if (version.Length == 0) version = "1.0.0";

        string outText = OutputBox.Text.Trim().Trim('"');
        if (outText.Length == 0)
        {
            ShowPackInfo(InfoBarSeverity.Error, Loc.T("pack.no_output.error"));
            return;
        }
        string output;
        try { output = Path.GetFullPath(outText); }
        catch
        {
            ShowPackInfo(InfoBarSeverity.Error, Loc.T("pack.bad_output.error"));
            return;
        }
        if (!output.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) output += ".exe";
        if (string.Equals(output, exe.FullPath, StringComparison.OrdinalIgnoreCase))
        {
            ShowPackInfo(InfoBarSeverity.Error, Loc.T("pack.same_output.error"));
            return;
        }

        bool prev = _updating;
        _updating = true;
        OutputBox.Text = output;
        _updating = prev;
        _outputEdited = true;

        var options = new BundlePackOptions
        {
            SourceFolder = _folder.FullPath,
            MainExeRelativePath = exe.RelativePath,
            OutputPath = output,
            AppName = appName,
            AppVersion = version,
            Compression = GetCompression(),
            CustomIconBytes = _customIconBytes,
            WorkDirAtRoot = false,
        };

        if (File.Exists(output))
        {
            bool ok = await ConfirmAsync(
                Loc.T("pack.overwrite.title"),
                Loc.F("pack.overwrite.message", Path.GetFileName(output)),
                Loc.T("pack.overwrite.confirm"),
                danger: false);
            if (!ok) return;
        }

        await StartBuildAsync(options, appName);
    }

    private void SetBuilding(bool building)
    {
        _isBuilding = building;
        BuildButtonText.Text = building ? Loc.T("pack.building") : Loc.T("pack.build");
        BuildProgressPanel.Visibility = building ? Visibility.Visible : Visibility.Collapsed;
        if (building)
        {
            _progressFraction = 0;
            BuildProgressBar.Value = 0;
            BuildStatusText.Text = Loc.T("pack.progress.preparing");
            BuildPercentText.Text = "0%";
        }
        UpdateBuildButtonState();
    }

    private async Task StartBuildAsync(BundlePackOptions options, string appName)
    {
        if (_isBuilding) return;
        SetBuilding(true);
        HideBuildSuccess();
        PackInfoBar.IsOpen = false;

        var progress = new Progress<BundleProgress>(p =>
        {
            if (DispatcherQueue.HasThreadAccess) UpdateBuildProgress(p);
            else DispatcherQueue.TryEnqueue(() => UpdateBuildProgress(p));
        });

        try
        {
            BundlePackResult result = await BundlePacker.PackAsync(options, progress);
            _lastOutputPath = result.OutputPath;
            ShowBuildSuccess(result);
            AddRecent(result, appName);
            ShowPackInfo(InfoBarSeverity.Success, Loc.F("pack.done.info", Path.GetFileName(result.OutputPath), Format.Bytes(result.FileSize)));
        }
        catch (Exception ex)
        {
            ShowPackInfo(InfoBarSeverity.Error, Loc.F("pack.failed", ex.Message));
        }
        finally
        {
            SetBuilding(false);
        }
    }

    private void UpdateBuildProgress(BundleProgress p)
    {
        if (!_isBuilding) return;
        double f = Math.Clamp(p.Fraction, 0, 1);
        string status;
        switch (p.Stage)
        {
            case BundleStage.Preparing:
                f = Math.Min(f, 0.02);
                status = Loc.T("pack.progress.preparing");
                break;
            case BundleStage.Finalizing:
                f = 0.99;
                status = Loc.T("pack.progress.finalizing");
                break;
            case BundleStage.Completed:
                f = 1.0;
                status = Loc.T("pack.progress.done");
                break;
            default:
                f = Math.Min(f, 0.98);
                string item = string.IsNullOrEmpty(p.CurrentItem) ? "" : Path.GetFileName(p.CurrentItem);
                bool writing = GetCompression() == BundleCompression.None;
                if (item.Length > 0)
                {
                    status = Loc.F(writing ? "pack.progress.writing" : "pack.progress.compressing", item);
                }
                else
                {
                    status = Loc.T(writing ? "pack.progress.writing_plain" : "pack.progress.compressing_plain");
                }
                break;
        }

        if (f < _progressFraction) f = _progressFraction;
        _progressFraction = f;
        BuildStatusText.Text = status;
        BuildPercentText.Text = $"{(int)Math.Round(f * 100)}%";
        BuildProgressBar.Value = f * 100.0;
    }

    private void ShowBuildSuccess(BundlePackResult result)
    {
        BuildSuccessTitle.Text = Loc.F("pack.success.title", Path.GetFileName(result.OutputPath));
        BuildSuccessDetail.Text = Loc.F("pack.success.detail",
            Format.Bytes(result.FileSize), Format.Bytes(result.SourceSize), FormatDuration(result.Duration));
        BuildSuccessPanel.Visibility = Visibility.Visible;
    }

    private static string FormatDuration(TimeSpan t)
    {
        if (t.TotalSeconds < 60)
        {
            string value = Math.Max(0.1, t.TotalSeconds).ToString("0.0", CultureInfo.CurrentCulture);
            return Loc.F("duration.seconds", value);
        }
        return Loc.F("duration.minutes", (int)t.TotalMinutes, t.Seconds);
    }

    private void OpenOutputFolder_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(_lastOutputPath) && File.Exists(_lastOutputPath))
        {
            RevealInExplorer(_lastOutputPath);
        }
        else
        {
            ShowPackInfo(InfoBarSeverity.Error, Loc.T("pack.file_missing"));
        }
    }

    private void CopyOutputPath_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(_lastOutputPath)) return;
        try
        {
            var package = new DataPackage();
            package.SetText(_lastOutputPath);
            Clipboard.SetContent(package);
            ShowPackInfo(InfoBarSeverity.Success, Loc.T("pack.copied"));
        }
        catch (Exception ex)
        {
            ShowPackInfo(InfoBarSeverity.Error, Loc.F("pack.copy_failed", ex.Message));
        }
    }

    // ------------------------------------------------------------------
    // Recent outputs
    // ------------------------------------------------------------------

    private void LoadRecent()
    {
        _recent.Clear();
        foreach (RecentItem item in RecentService.Load()) _recent.Add(item);
        RenderRecent();
    }

    private void RenderRecent()
    {
        RecentList.ItemsSource = null;
        RecentList.ItemsSource = _recent;
        RecentCard.Visibility = _recent.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void AddRecent(BundlePackResult result, string appName)
    {
        RecentItem? existing = _recent.FirstOrDefault(r =>
            string.Equals(r.OutputPath, result.OutputPath, StringComparison.OrdinalIgnoreCase));
        if (existing is not null) _recent.Remove(existing);
        _recent.Insert(0, new RecentItem
        {
            AppName = appName,
            OutputPath = result.OutputPath,
            SizeBytes = result.FileSize,
            FileCount = result.FileCount,
            CreatedUtc = DateTime.UtcNow,
        });
        while (_recent.Count > 3) _recent.RemoveAt(_recent.Count - 1);
        RenderRecent();
        RecentService.Save(_recent);
    }

    private void RecentItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string path } && File.Exists(path))
        {
            RevealInExplorer(path);
        }
        else
        {
            ShowPackInfo(InfoBarSeverity.Error, Loc.T("pack.recent.missing"));
        }
    }

    private static void RevealInExplorer(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"") { UseShellExecute = true });
        }
        catch
        {
            // Explorer launch is best-effort.
        }
    }

    // ------------------------------------------------------------------
    // Cache page
    // ------------------------------------------------------------------

    private async Task RefreshCacheAsync()
    {
        if (_cacheRefreshRunning) return;
        _cacheRefreshRunning = true;
        try
        {
            _cacheEntries = await Task.Run(() => CacheService.Load());
            RenderCacheRows();
        }
        catch (Exception ex)
        {
            ShowCacheInfo(InfoBarSeverity.Error, Loc.F("cache.error.read", ex.Message));
        }
        finally
        {
            _cacheRefreshRunning = false;
        }
    }

    private void RenderCacheRows()
    {
        _cacheRows.Clear();
        long total = 0;
        foreach (CacheEntryInfo entry in _cacheEntries)
        {
            total += entry.SizeBytes;
            string exeName = string.IsNullOrEmpty(entry.MainExe) ? Loc.T("cache.item.unknown_exe") : Path.GetFileName(entry.MainExe);
            _cacheRows.Add(new CacheRow
            {
                AppName = string.IsNullOrWhiteSpace(entry.AppName) ? Loc.T("cache.item.unknown_app") : entry.AppName,
                Subtitle = Loc.F("cache.item.subtitle", exeName, Format.LocalTime(entry.PreparedUtc)),
                SizeText = Format.Bytes(entry.SizeBytes),
                DirectoryPath = entry.DirectoryPath,
                OpenTip = Loc.T("cache.tip.open"),
                DeleteTip = Loc.T("cache.tip.delete"),
            });
        }

        _cacheTotalBytes = total;
        CacheTotalText.Text = Format.Bytes(total);
        CacheCountText.Text = Loc.F("cache.count", _cacheEntries.Count);
        CacheListTitle.Text = _cacheEntries.Count == 0
            ? Loc.T("cache.list.title")
            : Loc.F("cache.list.title_count", _cacheEntries.Count);
        CachePathText.Text = CacheService.CacheRoot;
        bool empty = _cacheEntries.Count == 0;
        CacheEmptyPanel.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
        CacheList.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
        ClearCacheBtn.IsEnabled = !empty;
    }

    private void OpenCacheFolder_Click(object sender, RoutedEventArgs e) => OpenFolder(CacheService.CacheRoot);

    private void OpenFolder(string dir)
    {
        try
        {
            Directory.CreateDirectory(dir);
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{dir}\"") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            ShowCacheInfo(InfoBarSeverity.Error, Loc.F("cache.error.open", ex.Message));
        }
    }

    private async void RefreshCache_Click(object sender, RoutedEventArgs e)
    {
        await RefreshCacheAsync();
        ShowCacheInfo(InfoBarSeverity.Informational, Loc.T("cache.refreshed"));
    }

    private void CacheOpenItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string dir } && Directory.Exists(dir)) OpenFolder(dir);
        else ShowCacheInfo(InfoBarSeverity.Error, Loc.T("cache.error.missing"));
    }

    private async void CacheDeleteItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: CacheRow row }) return;
        bool confirmed = await ConfirmAsync(
            Loc.T("cache.delete.confirm.title"),
            Loc.F("cache.delete.confirm.message", row.AppName, row.SizeText),
            Loc.T("cache.delete.confirm.button"),
            danger: true);
        if (!confirmed) return;

        bool deleted = await Task.Run(() => CacheService.TryDeleteDirectory(row.DirectoryPath));
        await RefreshCacheAsync();
        if (deleted) ShowCacheInfo(InfoBarSeverity.Success, Loc.F("cache.delete.success", row.AppName));
        else ShowCacheInfo(InfoBarSeverity.Error, Loc.T("cache.delete.failed"));
    }

    private async void ClearCache_Click(object sender, RoutedEventArgs e)
    {
        if (_cacheEntries.Count == 0) return;
        int count = _cacheEntries.Count;
        bool confirmed = await ConfirmAsync(
            Loc.T("cache.clear.confirm.title"),
            Loc.F("cache.clear.confirm.message", count, Format.Bytes(_cacheTotalBytes)),
            Loc.T("cache.clear.confirm.button"),
            danger: true);
        if (!confirmed) return;

        ClearCacheResult result = await Task.Run(() => CacheService.ClearAll());
        await RefreshCacheAsync();
        if (result.Failed > 0) ShowCacheInfo(InfoBarSeverity.Warning, Loc.F("cache.clear.partial", result.Failed));
        else ShowCacheInfo(InfoBarSeverity.Success, Loc.T("cache.clear.success"));
    }

    // ------------------------------------------------------------------
    // Native ContentDialog
    // ------------------------------------------------------------------

    private async Task<bool> ConfirmAsync(string title, string message, string primaryText, bool danger)
    {
        var dialog = new ContentDialog
        {
            XamlRoot = RootGrid.XamlRoot,
            Title = title,
            Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, MaxWidth = 420 },
            PrimaryButtonText = primaryText,
            CloseButtonText = Loc.T("dialog.cancel"),
            DefaultButton = danger ? ContentDialogButton.Close : ContentDialogButton.Primary,
        };
        if (danger && Application.Current.Resources.TryGetValue("DangerButtonStyle", out object? style) && style is Style s)
        {
            dialog.PrimaryButtonStyle = s;
        }
        ContentDialogResult result = await dialog.ShowAsync();
        return result == ContentDialogResult.Primary;
    }
}
