using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using GARbro.Application;
using GARbro.Media;
using GARbro.Domain;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace GARbro.Desktop;

public sealed partial class MainWindow : AppWindow
{
    readonly SettingsStore store;
    internal AppSettings Settings;
    internal DesktopText Text;
    readonly Dictionary<string, DeskCommand> commands = new();
    readonly StackPanel menu = new() { Orientation = Orientation.Horizontal, Name = "IconMenus", Spacing = 2 };
    readonly WrapPanel toolbar = new() { Orientation = Orientation.Horizontal, ItemSpacing = 8 };
    readonly StackPanel footer = new() { Spacing = 6 };
    readonly TextBox search = new() { Name = "Search", Width = 220 };
    readonly Button scheme = new() { Name = "Scheme", HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left };
    readonly TextBox options = new() { Name = "Options", AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 64, PlaceholderText = "{\"Password\": \"…\"}" };
    readonly TextBox path = new() { Name = "Location", HorizontalAlignment = HorizontalAlignment.Stretch };
    readonly StackPanel breadcrumbs = new() { Orientation = Orientation.Horizontal, Spacing = 2 };
    readonly ScrollViewer breadcrumbBar = new()
    {
        Name = "BreadcrumbBar",
        HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
        VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
        IsVisible = false
    };
    readonly ListBox folders = new() { Name = "Folders" };
    readonly ListBox files = new() { Name = "Files", SelectionMode = SelectionMode.Multiple, ItemsSource = Array.Empty<BrowserEntry>(), IsEnabled = false };
    readonly Image image = new() { Name = "PreviewImage", Stretch = Stretch.Uniform };
    readonly Border imageFrame = new() { CornerRadius = new CornerRadius(12), ClipToBounds = true, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    readonly ScrollViewer imageScroll = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch, CornerRadius = new CornerRadius(12), ClipToBounds = true };
    readonly ComboBox previewEncoding = new() { Name = "PreviewEncoding", MinWidth = 112, IsVisible = false };
    readonly Grid browser = new() { ColumnSpacing = 2 };
    readonly GridSplitter leftSplitter = new() { Classes = { "paneSplitter" }, ResizeBehavior = GridResizeBehavior.PreviousAndNext };
    readonly GridSplitter rightSplitter = new() { Classes = { "paneSplitter" }, ResizeBehavior = GridResizeBehavior.PreviousAndNext };
    Border folderSurface, listSurface, previewSurface;
    readonly TextBox text = new() { IsReadOnly = true, AcceptsReturn = true, FontFamily = FontFamily.Parse("monospace"), FontSize = 13 };
    readonly CheckBox wrap = new() { IsVisible = false, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) };
    readonly TextBlock previewInfo = new() { TextWrapping = TextWrapping.Wrap, MaxHeight = 90, Classes = { "muted" }, FontSize = 12, IsVisible = false }, status = new() { TextTrimming = TextTrimming.CharacterEllipsis };
    readonly TextBlock emptyTitle = new() { FontSize = 20, FontWeight = FontWeight.SemiBold, TextAlignment = TextAlignment.Center }, emptyBody = new() { TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, MaxWidth = 360, Classes = { "muted" } };
    readonly StackPanel fileEmpty = new() { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Spacing = 12, Margin = new Thickness(16) };
    readonly StackPanel emptyActions = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Spacing = 8 };
    readonly TextBlock previewPrompt = new() { TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Classes = { "muted" } };
    readonly ProgressBar progress = new() { Minimum = 0, Maximum = 1, Height = 4 };
    readonly StackPanel audioControls = new() { Spacing = 8, Margin = new Thickness(0, 6, 0, 0), IsVisible = false };
    readonly WrapPanel imageControls = new() { Orientation = Orientation.Horizontal, ItemSpacing = 6, LineSpacing = 6, Margin = new Thickness(0, 6, 0, 0), IsVisible = false };
    readonly WrapPanel pageControls = new() { Orientation = Orientation.Horizontal, ItemSpacing = 6, LineSpacing = 6, Margin = new Thickness(0, 6, 0, 0), IsVisible = false };
    Button jumpToOffset, prevPageButton, nextPageButton, fitToggle, gridToggle, searchClear;
    readonly Slider position = new() { Minimum = 0, Maximum = 1 }, volume = new() { Minimum = 0, Maximum = 1, Value = 1 };
    readonly TextBlock playbackInfo = new();
    readonly Dictionary<string, (Button Button, string Key)> sortHeaders = new(StringComparer.Ordinal);
    readonly Button advancedButton = new() { Name = "AdvancedOptions", Classes = { "advancedToggle" } };
    readonly Flyout advancedFlyout = new() { Placement = PlacementMode.BottomEdgeAlignedRight };
    readonly TextBlock advancedButtonLabel = new() { VerticalAlignment = VerticalAlignment.Center };
    readonly ComboBox textEncoding = new() { Name = "Encoding", IsEditable = true, HorizontalAlignment = HorizontalAlignment.Stretch };
    readonly TextBlock encodingError = new() { Classes = { "error" }, FontSize = 12, TextWrapping = TextWrapping.Wrap, IsVisible = false };
    readonly CancellationTokenSource lifetime = new();
    List<ResourceLocation> history => currentTab.History;
    List<ResourceLocation> roots => currentTab.Roots;
    Dictionary<string, string> typeOverrides => currentTab.Types;
    readonly Dictionary<string, Dictionary<string, string>> sessionOptions = new(StringComparer.Ordinal);
    CancellationTokenSource active, previewCancellation, navigationCancellation, filterCancellation;
    int navigationGeneration, filterGeneration;
    bool loading, changingEncoding, changingTextEncoding, updatingRows;
    readonly PreviewMemoryCache previewCache = new(64L << 20);
    BrowserListing listing {get=>currentTab.Listing;set=>currentTab.Listing=value;}
    ResourceFormatInfo[] catalog;
    Bitmap bitmap;
    IAudioOutput player;
    IVideoOutput videoPlayer;
    string audioDirectory;
    ResourcePreview preview;
    BrowserEntry previewEntry;
    int historyIndex {get=>currentTab.HistoryIndex;set=>currentTab.HistoryIndex=value;}
    int generation;
    bool isClosed, busy, changingPosition;
    public int VisibleEntryCount => files.ItemCount;
    public string ArchiveTag => listing?.Tag;
    public ResourceLocation CurrentLocation => listing?.Location;

    public MainWindow() : this(new SettingsStore()) { }
    public MainWindow(SettingsStore settingsStore)
    {
        store = settingsStore; Settings = store.Load(); Text = new(Settings.EffectiveLanguage);
        UiPlatform.CurrentText = Text;
        UiPlatform.ActivePage = this; path.IsReadOnly = UiPlatform.IsMobile;
        if (UiPlatform.IsMobile && !File.Exists(store.Path)) Settings.ToolbarVisible = false;
        Width = Math.Clamp(Settings.Width, 850, 2400); Height = Math.Clamp(Settings.Height, 540, 1800);
        MinWidth = 850; MinHeight = 540; Title = "GARbro";
        if (!UiPlatform.IsMobile)
            try { Icon = new WindowIcon(Avalonia.Platform.AssetLoader.Open(new Uri("avares://GARbro.UI/Assets/app-icon.ico"))); } catch (FileNotFoundException) { }
        CreateCommands();
        var layout = new Grid { RowDefinitions = new("Auto,Auto,*,Auto,Auto"), Margin = new Thickness(14, 8, 14, 10), RowSpacing = 6 };
        Classes.Add("page");
        var heading = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 8 };
        var compactNavigation = new Grid { ColumnDefinitions = new("*,*,*"), ColumnSpacing = 4 };
        foreach (string key in new[] { "FolderPanel", "BrowsePanel", "PreviewPanel" })
        {
            var navigationContent = new StackPanel { Spacing = 4, HorizontalAlignment = HorizontalAlignment.Center };
            navigationContent.Children.Add(MaterialIcons.Create(key)); var caption = Label(key); caption.FontSize = 12; navigationContent.Children.Add(caption);
            var button = new Button { Content = navigationContent, HorizontalAlignment = HorizontalAlignment.Stretch, Classes = { "navigationItem" } };
            button.Classes.Set("selected", key == compactPanel);
            button.Bind(ToolTip.TipProperty, Bind(key));
            button.Click += (_, _) => { compactPanel = key; ArrangeBrowser(); foreach (var child in compactNavigation.Children.OfType<Button>()) child.Classes.Set("selected", ReferenceEquals(child, button)); }; Grid.SetColumn(button, compactNavigation.Children.Count); compactNavigation.Children.Add(button);
        }
        Grid.SetRow(compactNavigation, 4); layout.Children.Add(compactNavigation); layout.Children.Add(heading);
        var advancedContent = new StackPanel { Width = 320, Spacing = 8 };
        var encodingHeader = Label("Encoding"); encodingHeader.Classes.Add("muted"); encodingHeader.FontSize = 12;
        advancedContent.Children.Add(encodingHeader);
        advancedContent.Children.Add(textEncoding);
        advancedContent.Children.Add(encodingError);
        var schemeHeader = Label("Scheme"); schemeHeader.Classes.Add("muted"); schemeHeader.FontSize = 12; schemeHeader.Margin = new Thickness(0, 4, 0, 0);
        scheme.Command = commands["ChangeGameScheme"];
        advancedContent.Children.Add(schemeHeader);
        advancedContent.Children.Add(scheme);
        var optionsHeader = Label("Options"); optionsHeader.Classes.Add("muted"); optionsHeader.FontSize = 12; optionsHeader.Margin = new Thickness(0, 4, 0, 0);
        options.TextChanged += (_, _) => UpdateAdvancedBadge();
        advancedContent.Children.Add(optionsHeader);
        advancedContent.Children.Add(options);
        advancedFlyout.Content = advancedContent;
        advancedButtonLabel.Bind(TextBlock.TextProperty, Bind("Advanced"));
        var advancedButtonContent = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
        advancedButtonContent.Children.Add(MaterialIcons.Create("Advanced", 18));
        advancedButtonContent.Children.Add(advancedButtonLabel);
        advancedButton.Content = advancedButtonContent;
        advancedButton.Bind(ToolTip.TipProperty, Bind("Advanced"));
        advancedButton.Bind(Avalonia.Automation.AutomationProperties.NameProperty, Bind("Advanced"));
        advancedButton.Flyout = advancedFlyout;
        textEncoding.SelectionChanged += (_, _) =>
        {
            if (changingTextEncoding || textEncoding.SelectedItem is not UiChoice choice) return;
            ApplyTextEncoding(choice.Value);
        };
        textEncoding.PropertyChanged += (_, e) =>
        {
            if (changingTextEncoding || e.Property != ComboBox.TextProperty) return;
            ApplyTextEncoding(textEncoding.Text);
        };
        menu.VerticalAlignment = VerticalAlignment.Center;
        heading.Children.Add(menu);
        Grid.SetColumn(advancedButton, 1);
        heading.Children.Add(advancedButton); BuildMenus();
        var operations = new StackPanel { Spacing = 6 };
        operations.Children.Add(BuildTabs());
        foreach (string key in new[] { "Back", "Forward", "Parent" }) toolbar.Children.Add(IconButton(key));
        toolbar.Children.Add(new Border { Classes = { "toolbarSeparator" } });
        foreach (string key in new[] { "Open", "OpenFolder" }) toolbar.Children.Add(IconButton(key));
        toolbar.Children.Add(new Border { Classes = { "toolbarSeparator" } });
        var archiveActions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = toolbar.ItemSpacing };
        foreach (string key in ArchiveCommands) archiveActions.Children.Add(IconButton(key));
        toolbar.Children.Add(archiveActions);
        toolbar.Children.Add(new Border { Classes = { "toolbarSeparator" } });
        toolbar.Children.Add(IconButton("Cancel"));
        search.Bind(TextBox.PlaceholderTextProperty, Bind("Search"));
        searchClear = new Button { Name = "ClearSearch", Classes = { "searchClear" }, Content = MaterialIcons.Create("Close", 14), IsVisible = false, Focusable = false };
        searchClear.Bind(ToolTip.TipProperty, Bind("ClearSearch"));
        searchClear.Bind(Avalonia.Automation.AutomationProperties.NameProperty, Bind("ClearSearch"));
        searchClear.Click += (_, _) => { search.Text = ""; if (files.IsEnabled) files.Focus(); };
        search.InnerRightContent = searchClear;
        operations.Children.Add(toolbar);
        search.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                if (!string.IsNullOrEmpty(search.Text)) search.Text = "";
                if (files.IsEnabled) files.Focus();
                e.Handled = true;
            }
            else if (e.Key == Key.Enter && files.IsEnabled && files.ItemCount > 0)
            {
                if (files.SelectedIndex < 0) files.SelectedIndex = 0;
                files.Focus();
                e.Handled = true;
            }
        };
        path.KeyDown += async (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                path.Text = LocationText(CurrentLocation);
                if (files.IsEnabled) files.Focus();
                e.Handled = true;
            }
            else if (!busy && e.Key == Key.Enter)
            {
                e.Handled = true;
                await Guard(() => NavigateInput(path.Text));
            }
        };
        var locationRow = new Grid { ColumnDefinitions = new("*,220"), RowDefinitions = new("Auto,Auto"), ColumnSpacing = 8, RowSpacing = 6 };
        locationRow.Children.Add(path); Grid.SetColumn(search, 1); locationRow.Children.Add(search); operations.Children.Add(locationRow);
        breadcrumbBar.Content = breadcrumbs; operations.Children.Add(breadcrumbBar);
        Grid.SetRow(operations, 1); layout.Children.Add(operations);
        var folderPanel = new DockPanel(); var foldersLabel = Label("Folders"); foldersLabel.Classes.Add("sectionTitle"); DockPanel.SetDock(foldersLabel, Dock.Top);
        folderPanel.Children.Add(foldersLabel); folderPanel.Children.Add(folders);
        folderSurface = new Border { Child = folderPanel, Classes = { "surface" } };
        var list = new Grid { RowDefinitions = new("Auto,*"), RowSpacing = 6 };
        var headings = new Grid { ColumnDefinitions = new("*,140,90"), Margin = new Thickness(10, 0) };
        foreach (var item in new[] { ("Name", 0), ("Type", 1), ("Size", 2) })
        {
            var label = new Button { Classes = { "columnHeader" }, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = item.Item2 == 2 ? HorizontalAlignment.Right : HorizontalAlignment.Left };
            string sort = item.Item1.ToLowerInvariant();
            sortHeaders[sort] = (label, item.Item1);
            label.Click += (_, _) => SetSort(sort);
            Grid.SetColumn(label, item.Item2); headings.Children.Add(label);
        }
        headings.SizeChanged+=(_,_)=>FitFileColumns(headings,headings.Children[1],files.Bounds.Width);
        files.SizeChanged+=(_,_)=>FitFileColumns(headings,headings.Children[1],files.Bounds.Width);
        list.Children.Add(headings);
        files.ItemTemplate = new FuncDataTemplate<BrowserEntry>((entry, _) =>
        {
            if (entry == null) return new Control();
            var row = new Grid { Name="BrowserEntryRow",ColumnDefinitions = new("*,140,90"), Margin = new Thickness(6, 2) };
            var name = new Grid { ColumnDefinitions = new("Auto,*"), ColumnSpacing = 10,ClipToBounds=true };
            name.Children.Add(MaterialIcons.Create(entry.IsDirectory ? "Folders" : entry.Type switch { "image" => "Images", "audio" => "Audio", "video" => "Video", "script" => "Text", "archive" => "Process", _ => "Other" }, 20));
            var filename = new TextBlock { Name="EntryFilename",Text = entry.DisplayName, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center }; Grid.SetColumn(filename, 1); name.Children.Add(filename); row.Children.Add(name);
            ToolTip.SetTip(name, entry.DisplayName);
            var kind = new TextBlock { Text = entry.IsDirectory ? Text["Folder"] : ResourceType(entry), Opacity = .65, FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(kind, 1); row.Children.Add(kind);
            var size = new TextBlock { Text = entry.IsDirectory ? "" : FormatSize(entry.Size), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, FontSize = 12 };
            Grid.SetColumn(size, 2); row.Children.Add(size);
            row.SizeChanged+=(_,_)=>FitFileColumns(row,kind,files.Bounds.Width);return row;
        });
        files.DoubleTapped += async (_, e) =>
        {
            if (EntryAt(e.Source) is not BrowserEntry entry
                || !commands["OpenSelected"].CanExecute(null)) return;
            if (!ReferenceEquals(files.SelectedItem, entry)) files.SelectedItem = entry;
            await Guard(OpenSelected);
        };
        files.AddHandler(PointerPressedEvent, (_, e) =>
        {
            if (e.GetCurrentPoint(files).Properties.PointerUpdateKind != PointerUpdateKind.MiddleButtonPressed
                || EntryAt(e.Source) is not BrowserEntry entry || !commands["OpenInNewTab"].CanExecute(entry)) return;
            e.Handled = true;
            commands["OpenInNewTab"].Execute(entry);
        }, RoutingStrategies.Tunnel);
        files.AddHandler(ContextRequestedEvent, (_, e) =>
        {
            var item = files.ContextMenu?.Items.OfType<MenuItem>().FirstOrDefault(i => i.Command == commands["OpenInNewTab"]);
            if (item != null) item.CommandParameter = EntryAt(e.Source);
        }, RoutingStrategies.Tunnel);
        files.SelectionChanged += async (_, _) =>
        {
            if (updatingRows) return;
            currentTab.Selection = files.SelectedItems.Cast<BrowserEntry>().Select(e => e.Name).ToArray();
            currentTab.Focused = (files.SelectedItem as BrowserEntry)?.Name;
            UpdateTabHeaders(); UpdateCommands();
            if (!busy && !loading) UpdateListingStatus();
            await Guard(() => PreviewSelection());
        };
        Grid.SetRow(files, 1); list.Children.Add(files);
        fileEmpty.Children.Add(MaterialIcons.Create("OpenFolder", 48)); fileEmpty.Children.Add(emptyTitle); fileEmpty.Children.Add(emptyBody);
        foreach (string key in new[] { "Open", "OpenFolder" }) { var button = Button(key); button.Name = null; if (key == "Open") button.Classes.Add("primary"); emptyActions.Children.Add(button); }
        fileEmpty.Children.Add(emptyActions); Grid.SetRow(fileEmpty, 1); list.Children.Add(fileEmpty);
        listSurface = new Border { Child = list, Classes = { "surface" } };
        var previewPanel = new Grid { RowDefinitions = new("Auto,Auto,*"), RowSpacing = 6 };
        var previewHeader = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 8 };
        var previewLabel = Label("Preview"); previewLabel.Classes.Add("sectionTitle"); previewLabel.Margin = new Thickness(4, 0, 0, 0); previewLabel.VerticalAlignment = VerticalAlignment.Center;
        previewHeader.Children.Add(previewLabel);
        previewEncoding.Classes.Add("previewMode");
        previewEncoding.Bind(ToolTip.TipProperty, Bind("PreviewEncoding"));
        previewEncoding.Bind(Avalonia.Automation.AutomationProperties.NameProperty, Bind("PreviewEncoding"));
        Grid.SetColumn(previewEncoding, 1); previewHeader.Children.Add(previewEncoding);
        previewPanel.Children.Add(previewHeader);
        previewInfo.Margin = new Thickness(4, 0, 4, 0);
        Grid.SetRow(previewInfo, 1); previewPanel.Children.Add(previewInfo);
        var content = new Grid { ClipToBounds = true };
        imageFrame.Child = image; imageScroll.Content = imageFrame;
        imageScroll.DoubleTapped += (_, _) => { if (preview?.Kind == "image") commands["FitImage"].Execute(null); };
        content.Children.Add(imageScroll); content.Children.Add(text); previewPrompt.Bind(TextBlock.TextProperty, Bind("SelectPreview")); content.Children.Add(previewPrompt);
        BuildPlayback(); DockPanel.SetDock(audioControls, Dock.Bottom);
        fitToggle = new Button { Name = "ToggleFitImage", Classes = { "previewToggle" }, Command = commands["FitImage"] };
        gridToggle = new Button { Name = "ToggleCheckerboard", Classes = { "previewToggle" } };
        gridToggle.Click += (_, _) => { Settings.ImageCheckerboard = !Settings.ImageCheckerboard; UpdateImagePreviewChrome(); SaveState(); };
        imageControls.Children.Add(fitToggle); imageControls.Children.Add(gridToggle);
        DockPanel.SetDock(imageControls, Dock.Bottom);
        var previewStack = new DockPanel();
        DockPanel.SetDock(pageControls, Dock.Bottom);
        previewStack.Children.Add(audioControls);
        previewStack.Children.Add(imageControls);
        previewStack.Children.Add(pageControls);
        previewStack.Children.Add(content);
        Grid.SetRow(previewStack, 2); previewPanel.Children.Add(previewStack);
        previewSurface = new Border { Child = previewPanel, Classes = { "surface" } };
        leftSplitter.DragCompleted += (_, _) =>
        {
            if (leftSplitter.IsVisible && browser.ColumnDefinitions.Count == 5 && browser.ColumnDefinitions[0].Width.IsAbsolute)
            { Settings.FolderPaneWidth = Math.Clamp(browser.ColumnDefinitions[0].Width.Value, 120, 360); SaveState(); }
        };
        rightSplitter.DragCompleted += (_, _) =>
        {
            if (rightSplitter.IsVisible && browser.ColumnDefinitions.Count == 5 && browser.ColumnDefinitions[4].Width.IsAbsolute)
            { Settings.PreviewPaneWidth = Math.Clamp(browser.ColumnDefinitions[4].Width.Value, 240, 720); SaveState(); }
        };
        leftSplitter.DoubleTapped += (_, _) => { Settings.FolderPaneWidth = 175; ArrangeBrowser(); SaveState(); };
        rightSplitter.DoubleTapped += (_, _) => { Settings.PreviewPaneWidth = 380; ArrangeBrowser(); SaveState(); };
        browser.Children.Add(folderSurface); browser.Children.Add(leftSplitter); browser.Children.Add(listSurface); browser.Children.Add(rightSplitter); browser.Children.Add(previewSurface);
        Grid.SetRow(browser, 2); layout.Children.Add(browser);
        SizeChanged += (_, _) =>
        {
            bool narrow = Bounds.Width < 600;
            bool compactMenu = Bounds.Width < 720;
            compactNavigation.IsVisible = Bounds.Width < 1000;
            advancedButtonLabel.IsVisible = !narrow;
            advancedButton.Padding = narrow ? new Thickness(9, 6) : new Thickness(12, 6);
            foreach (var label in menu.GetLogicalDescendants().OfType<TextBlock>().Where(t => t.Name == "MenuLabel"))
                label.IsVisible = !compactMenu;
            foreach (var btn in menu.Children.OfType<Button>())
                btn.Padding = compactMenu ? new Thickness(8, 4) : new Thickness(10, 4);
            menu.Spacing = narrow ? 0 : 2; locationRow.ColumnDefinitions = new(narrow ? "*" : "*,220");
            foreach (var sep in toolbar.Children.OfType<Border>()) sep.IsVisible = !narrow;
            Grid.SetColumn(search, narrow ? 0 : 1); Grid.SetRow(search, narrow ? 1 : 0); search.Width = narrow ? double.NaN : 220;
            ArrangeBrowser();
        };
        footer.Children.Add(progress); footer.Children.Add(status); Grid.SetRow(footer, 3); layout.Children.Add(footer); Content = layout;
        prevPageButton = IconButton("PreviousPage"); prevPageButton.Name = "PreviousPage"; pageControls.Children.Add(prevPageButton);
        nextPageButton = IconButton("NextPage"); nextPageButton.Name = "NextPage"; pageControls.Children.Add(nextPageButton);
        var copyContent = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, VerticalAlignment = VerticalAlignment.Center };
        copyContent.Children.Add(MaterialIcons.Create("Copy", 15));
        var copyLabel = Label("Copy"); copyLabel.VerticalAlignment = VerticalAlignment.Center; copyContent.Children.Add(copyLabel);
        var copyButton = new Button { Name = "Copy", Command = commands["Copy"], Content = copyContent, Classes = { "previewToggle" }, VerticalAlignment = VerticalAlignment.Center };
        ToolTip.SetTip(copyButton, CommandTip("Copy"));
        copyButton.Bind(Avalonia.Automation.AutomationProperties.NameProperty, Bind("Copy"));
        pageControls.Children.Add(copyButton);
        jumpToOffset = Button("JumpToOffset"); jumpToOffset.Classes.Add("previewToggle"); jumpToOffset.IsVisible = false; pageControls.Children.Add(jumpToOffset);
        wrap.IsChecked = Settings.WrapText; wrap.Bind(ContentControl.ContentProperty, Bind("Wrap"));
        wrap.IsCheckedChanged += (_, _) => { Settings.WrapText = wrap.IsChecked == true; ApplyPreviewWrap(); };
        pageControls.Children.Add(wrap);
        previewEncoding.SelectionChanged += async (_, _) => { if (!changingEncoding && previewEntry != null) await Guard(() => ShowPreviewPage(0)); };
        text.PropertyChanged += (_, e) => { if (e.Property == IsVisibleProperty) ApplyPreviewWrap(); };
        search.PropertyChanged += (_, e) =>
        {
            if (e.Property == TextBox.TextProperty)
            {
                searchClear.IsVisible = !string.IsNullOrEmpty(search.Text);
                if (!updatingRows) RefreshFiles(100);
            }
        };
        folders.SelectionChanged += async (_, _) =>
        {
            if (!updatingRows && folders.SelectedItem is FolderNode { Location: ResourceLocation location } && location != CurrentLocation)
                await Guard(() => LoadLocationAsync(location));
        };
        folders.ItemTemplate = new FuncDataTemplate<FolderNode>((node, _) => new TextBlock { Text = node?.Title, Margin = new Thickness(node?.Child == true ? 16 : 0, 8, 0, 8), TextTrimming = TextTrimming.CharacterEllipsis });
        DragDrop.SetAllowDrop(this, true);
        AddHandler(DragDrop.DragOverEvent, (_, e) => e.DragEffects = !busy && e.DataTransfer.Contains(DataFormat.File) ? DragDropEffects.Copy : DragDropEffects.None);
        AddHandler(DragDrop.DropEvent, async (_, e) =>
        {
            if (busy) return;
            var paths = e.DataTransfer.TryGetFiles()?.Select(f => f.TryGetLocalPath()).Where(p => p != null).ToArray();
            if (paths?.Length > 0) await Guard(() => LoadInputsAsync(paths));
        });
        ActualThemeVariantChanged += (_, _) => UpdateImagePreviewChrome();
        KeyDown += OnKeyDown; WaylandTextInput.Attach(this); ApplySettings(false);
        status.Text = store.LoadError == null ? Text["Welcome"] : Text["Error"] + ": " + Text.ErrorMessage(store.LoadError);
        text.IsVisible = imageScroll.IsVisible = progress.IsVisible = false;
        Closed += (_, _) =>
        {
            isClosed = true; lifetime.Cancel(); browsingReady?.TrySetCanceled(lifetime.Token); active?.Cancel(); navigationCancellation?.Cancel(); previewCancellation?.Cancel(); filterCancellation?.Cancel(); previewCache.Clear(); StopAudio(); bitmap?.Dispose();
            Settings.Width = Width; Settings.Height = Height;
            try { store.Save(Settings); } catch (IOException error) { DesktopServices.Log(error); }
        };
        Opened += (_,_) => _ = PrewarmFormats();
        ArrangeBrowser();
        UpdateCommands();
    }
    async Task PrewarmFormats()
    {
        try
        {
            var types=await Request<Dictionary<string,string>>(new("resource-warm",null),lifetime.Token);
            LightweightResources.RegisterTypes(types);
            if(!loading && listing?.Physical==true)
            {
                var source=listing;
                var entries=await Task.Run(()=>source.Entries.Select(e=>e.IsDirectory?e:e with {Type=LightweightResources.Type(e.Name)}).ToArray(),lifetime.Token);
                if(listing==source && !loading && !isClosed){listing=source with {Entries=entries};RefreshFiles();}
            }
        }
        catch(OperationCanceledException){}
        catch(Exception error){DesktopServices.Log(error);}
    }

    Binding Bind(string key) => new("[" + key + "]") { Source = Text };
    TextBlock Label(string key) { var label = new TextBlock(); label.Bind(TextBlock.TextProperty, Bind(key)); return label; }
    Button Button(string key, bool textContent = true) { var button = new Button { Command = commands[key], Name = key == "Open" ? "OpenArchive" : key == "Cancel" ? "CancelOperation" : null }; if (textContent) button.Bind(ContentControl.ContentProperty, Bind(key)); ToolTip.SetTip(button, CommandTip(key)); return button; }
    internal Button ActionButton(string key, Func<Task> run) { var b = new Button(); b.Bind(ContentControl.ContentProperty, Bind(key)); b.Click += async (_, _) => await Guard(run); return b; }
    string compactPanel = "BrowsePanel";
    void ArrangeBrowser()
    {
        if (folderSurface == null) return;
        double width = Bounds.Width > 0 ? Bounds.Width : Width;
        bool wide = width >= 1000, medium = width >= 600 && !wide;
        double folderW = Math.Clamp(Settings.FolderPaneWidth, 120, 360);
        double previewW = Math.Clamp(Settings.PreviewPaneWidth, 240, Math.Max(260, width * 0.55));
        if (wide)
        {
            browser.ColumnDefinitions = new()
            {
                new ColumnDefinition(folderW, GridUnitType.Pixel) { MinWidth = 120, MaxWidth = 360 },
                new ColumnDefinition(8, GridUnitType.Pixel),
                new ColumnDefinition(1, GridUnitType.Star) { MinWidth = 240 },
                new ColumnDefinition(8, GridUnitType.Pixel),
                new ColumnDefinition(previewW, GridUnitType.Pixel) { MinWidth = 240, MaxWidth = 720 },
            };
            folderSurface.IsVisible = leftSplitter.IsVisible = listSurface.IsVisible = rightSplitter.IsVisible = previewSurface.IsVisible = true;
            Grid.SetColumn(folderSurface, 0); Grid.SetColumn(leftSplitter, 1); Grid.SetColumn(listSurface, 2); Grid.SetColumn(rightSplitter, 3); Grid.SetColumn(previewSurface, 4);
        }
        else if (medium)
        {
            bool showFolder = compactPanel == "FolderPanel";
            browser.ColumnDefinitions = showFolder
                ? new()
                {
                    new ColumnDefinition(folderW, GridUnitType.Pixel) { MinWidth = 120, MaxWidth = 320 },
                    new ColumnDefinition(8, GridUnitType.Pixel),
                    new ColumnDefinition(1, GridUnitType.Star) { MinWidth = 240 },
                    new ColumnDefinition(0, GridUnitType.Pixel),
                    new ColumnDefinition(0, GridUnitType.Pixel),
                }
                : new()
                {
                    new ColumnDefinition(0, GridUnitType.Pixel),
                    new ColumnDefinition(0, GridUnitType.Pixel),
                    new ColumnDefinition(1, GridUnitType.Star) { MinWidth = 240 },
                    new ColumnDefinition(8, GridUnitType.Pixel),
                    new ColumnDefinition(Math.Min(previewW, width * 0.48), GridUnitType.Pixel) { MinWidth = 220, MaxWidth = 520 },
                };
            folderSurface.IsVisible = leftSplitter.IsVisible = showFolder;
            listSurface.IsVisible = true;
            rightSplitter.IsVisible = previewSurface.IsVisible = !showFolder;
            Grid.SetColumn(folderSurface, 0); Grid.SetColumn(leftSplitter, 1); Grid.SetColumn(listSurface, 2); Grid.SetColumn(rightSplitter, 3); Grid.SetColumn(previewSurface, 4);
        }
        else
        {
            browser.ColumnDefinitions = new("*");
            leftSplitter.IsVisible = rightSplitter.IsVisible = false;
            folderSurface.IsVisible = compactPanel == "FolderPanel";
            listSurface.IsVisible = compactPanel == "BrowsePanel";
            previewSurface.IsVisible = compactPanel == "PreviewPanel";
            Grid.SetColumn(folderSurface, 0); Grid.SetColumn(listSurface, 0); Grid.SetColumn(previewSurface, 0);
        }
    }
    static void FitFileColumns(Grid row,Control type,double width)
    {
        bool compact=width<480;
        type.IsVisible=!compact;
        double typeWidth=compact?0:140,sizeWidth=compact?76:90;
        if(row.ColumnDefinitions[1].Width.Value!=typeWidth)row.ColumnDefinitions[1].Width=new(typeWidth);
        if(row.ColumnDefinitions[2].Width.Value!=sizeWidth)row.ColumnDefinitions[2].Width=new(sizeWidth);
    }
    Button IconButton(string key)
    {
        var button = Button(key, false);
        if (ArchiveCommands.Contains(key)) button.Name = key;
        button.Content = MaterialIcons.Create(key); button.Classes.Add("iconMenu");
        ToolTip.SetTip(button, CommandTip(key)); button.Bind(Avalonia.Automation.AutomationProperties.NameProperty, Bind(key)); return button;
    }
    static Control GearIcon() => new PathIcon { Width = 20, Height = 20, Data = Geometry.Parse("M10,0 L14,0 L15,3 L18,4 L21,3 L24,7 L22,10 L22,13 L24,16 L21,20 L18,19 L15,21 L14,24 L10,24 L9,21 L6,19 L3,20 L0,16 L2,13 L2,10 L0,7 L3,3 L6,4 L9,3 Z M12,7 A5,5 0 1 0 12,17 A5,5 0 1 0 12,7") };
    static string FormatSize(long n) => n < 1024 ? n + " B" : n < 1048576 ? (n / 1024d).ToString("F1") + " KiB" : n < 1073741824 ? (n / 1048576d).ToString("F1") + " MiB" : (n / 1073741824d).ToString("F2") + " GiB";
    void UpdateSortHeaders()
    {
        foreach (var pair in sortHeaders)
        {
            bool active = Settings.Sort == pair.Key;
            pair.Value.Button.Content = active ? Text[pair.Value.Key] + (Settings.SortDescending ? " ↓" : " ↑") : Text[pair.Value.Key];
            pair.Value.Button.Classes.Set("sorted", active);
        }
    }
    string ResourceType(BrowserEntry e) => typeOverrides.GetValueOrDefault(e.Name, e.Type) switch { "image" => Text["Images"], "audio" => Text["Audio"], "video" => Text["Video"], "script" => Text["Scripts"], "archive" => Text["Archives"], "binary" => Text["Binary"], _ => Text["OtherType"] };

    internal async Task<T> Request<T>(WorkerRequest request, CancellationToken cancellation = default, IProgress<ExtractionProgress> updates = null)
    {
        string root = request.Location?.RootPath ?? request.Path ?? "";
        if (!sessionOptions.TryGetValue(root, out var profile)) sessionOptions[root] = profile = new();
        bool catalogOperation = request.Operation is "resource-catalog" or "resource-validate-schemes";
        bool creationOperation=request.Operation is "resource-create" or "resource-pack";
        request = request with { Context = (request.Context ?? Settings.Context) with { OptionsByFormat = new(profile) },
            OptionsJson = catalogOperation ? null : creationOperation?request.OptionsJson:request.OptionsJson ?? (string.IsNullOrWhiteSpace(options.Text) ? null : options.Text),
            Scheme = catalogOperation ? null : creationOperation ? request.Scheme : request.Scheme ?? "none",
            OptionsFormatId = request.Location?.Chain.Length == 0 && request.Location.InputFormatId != null ? request.Location.InputFormatId :
                listing?.Location.RootPath == root ? listing.ProviderId : request.OptionsFormatId };
        while (true)
        {
            try { return await UiPlatform.Worker.ExecuteAsync<T>(request, Settings.Limits, updates, cancellation); }
            catch (WorkerOperationException e) when (e.RemoteType == nameof(InvalidSchemeDatabaseException) && request.Context.SchemesFile != null)
            {
                DesktopServices.Log(e); Settings.SchemesFile = null;
                request = request with { Context = request.Context with { SchemesFile = null } };
                store.Save(Settings);
            }
            catch (WorkerOperationException e) when (e.FormatId != null && !isClosed && !cancellation.IsCancellationRequested)
            {
                catalog ??= await Request<ResourceFormatInfo[]>(new("resource-catalog", null), cancellation);
                var value = await Dialogs.Parameters(this, Text, e.OptionsJson ?? "{}", e.Message, catalog.FirstOrDefault(f => f.Id == e.FormatId)?.Schemes);
                if (value == null) throw new OperationCanceledException();
                profile[e.ContextKey ?? e.FormatId] = value;
                RefreshSchemeButton();
                request = request with { Context = request.Context with { OptionsByFormat = new(profile) },
                    CompletedPaths = (request.CompletedPaths ?? Array.Empty<string>()).Concat(e.CompletedPaths ?? Array.Empty<string>()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray() };
            }
        }
    }

    public void StopPreviewAudio() => StopAudio();
    public void SaveState() { try { store.Save(Settings); } catch (IOException error) { DesktopServices.Log(error); } }
    public bool HandleBack() { if (Bounds.Width < 1000 && compactPanel != "BrowsePanel") { compactPanel = "BrowsePanel"; ArrangeBrowser(); return true; } if (historyIndex <= 0 || busy) return false; commands["Back"].Execute(null); return true; }
    public Task LoadArchiveAsync(string path) => LoadInputsAsync(new[] { path });
    public Task LoadInputsAsync(IEnumerable<string> inputs) => LoadInputsAsync(inputs, null);
    async Task LoadInputsAsync(IEnumerable<string> inputs, string inputFormatId)
    {
        ObjectDisposedException.ThrowIf(isClosed, this);
        await WaitForBrowsingAsync();
        foreach(string input in inputs)
        {
            var source=await UiPlatform.Storage.RestoreAsync(input);
            if(source==null || isClosed)continue;
            string full=Path.GetFullPath(source.LocalPath);
            var comparer=OperatingSystem.IsWindows()?StringComparer.OrdinalIgnoreCase:StringComparer.Ordinal;
            var existing=openTabs.FirstOrDefault(t=>comparer.Equals(t.Input,full) && t.InputFormatId == inputFormatId);
            if(existing!=null){await SelectTab(existing);if(existing.InputComplete)continue;}
            else if(currentTab.Input!=null || listing!=null)await NewTab();
            await LoadInput(full, inputFormatId);
        }
        BuildMenus();SaveState();
    }
    async Task NavigateInput(string input)
    {
        if (string.IsNullOrWhiteSpace(input) || CurrentLocation != null && input == LocationText(CurrentLocation)) return;
        var source=await UiPlatform.Storage.RestoreAsync(input);
        if(source!=null)await LoadInput(Path.GetFullPath(source.LocalPath));
    }
    static string LocationText(ResourceLocation location) =>
        location == null ? "" : (location with { RootPath = UiPlatform.Storage.DisplayPath(location.RootPath) }).DisplayPath;
    async Task LoadInput(string full, string inputFormatId = null)
    {
        var tab=currentTab;tab.Input=full;tab.InputFormatId=inputFormatId;tab.InputComplete=false;UpdateTabHeaders();
        try
        {
            if(inputFormatId == null && File.Exists(full) && LightweightResources.IsOrdinaryName(full))
                await LoadLocationAsync(new(Path.GetDirectoryName(full)), selectFile: Path.GetFileName(full));
            else await LoadLocationAsync(new(full, InputFormatId: inputFormatId));
        }
        catch(WorkerOperationException e)when(inputFormatId == null && e.RemoteType=="UnknownFormatException" && File.Exists(full))
        {
            await LoadLocationAsync(new(Path.GetDirectoryName(full)), selectFile: Path.GetFileName(full));
        }
        if(currentTab!=tab || isClosed)throw new OperationCanceledException();
        tab.InputComplete=true;
        if(CurrentLocation==null)return;
        if(!roots.Any(r=>r.RootPath==CurrentLocation.RootPath))roots.Add(CurrentLocation);
        string recentId=UiPlatform.Storage.PersistentId(full);Settings.Recent.Remove(recentId);Settings.Recent.Insert(0,recentId);Settings.Recent=Settings.Recent.Take(20).ToList();
        SaveTabView();BuildFolders();UpdateTabHeaders();
        if(path.IsFocused && files.IsEnabled)files.Focus();
    }
    async Task LoadLocationAsync(ResourceLocation location, bool recordHistory = true, bool refresh = false, string selectFile = null, string selectedType = null)
    {
        ObjectDisposedException.ThrowIf(isClosed, this);
        navigationCancellation?.Cancel(); StopAudio(); previewCancellation?.Cancel();
        int ticket = ++navigationGeneration;
        DesktopServices.Activity("load", location.DisplayPath);
        using var operation = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
        navigationCancellation = operation; loading = true; progress.IsVisible = progress.IsIndeterminate = true; UpdateCommands(); status.Text = Text["Opening"];
        try
        {
            var opened = await Request<BrowserListing>(new("resource-list", null, Location: location, Refresh: refresh), operation.Token);
            operation.Token.ThrowIfCancellationRequested(); if (isClosed || ticket != navigationGeneration) return;
            bool sameLocation = CurrentLocation is { } previous && previous.RootPath == opened.Location.RootPath
                && previous.Directory == opened.Location.Directory && previous.InputFormatId == opened.Location.InputFormatId
                && previous.Chain.SequenceEqual(opened.Location.Chain);
            string previousFile = currentTab.Focused;
            if (!sameLocation || selectFile != null)
            {
                currentTab.Focused = null;
                currentTab.Selection = [];
                updatingRows = true;
                try { search.Text = ""; }
                finally { updatingRows = false; }
            }
            listing = opened;
            RefreshSchemeButton(); path.Text = LocationText(listing.Location); UpdateBreadcrumbs();
            ClearPreview(); previewCache.Clear();
            if (!sameLocation) typeOverrides.Clear();
            currentTab.ContextKey = WorkerProtocol.Serialize(Settings.Context);
            await RefreshFilesAsync(updatePreview: false);
            operation.Token.ThrowIfCancellationRequested(); if (ticket != navigationGeneration) return;
            BuildFolders(); UpdateTabHeaders();
            if (recordHistory)
            {
                if (historyIndex + 1 < history.Count) history.RemoveRange(historyIndex + 1, history.Count - historyIndex - 1);
                history.Add(listing.Location); historyIndex = history.Count - 1;
            }
            UpdateListingStatus();
            if (!sameLocation && selectFile == null && opened.Tag == "media" && location.InputFormatId != null)
                selectFile = opened.Entries.Single().Name;
            if (selectFile != null && files.Items.OfType<BrowserEntry>().FirstOrDefault(e => e.Name == selectFile) is { } entry)
            {
                if (selectedType != null) typeOverrides[entry.Name] = selectedType;
                files.SelectedItem = entry;
                files.ScrollIntoView(entry);
            }
            else if (currentTab.Focused != null)
                _ = PreviewSelection(resetEncoding: !sameLocation || currentTab.Focused != previousFile);
        }
        finally
        {
            if (ReferenceEquals(navigationCancellation, operation)) { navigationCancellation = null; loading = false; progress.IsVisible = progress.IsIndeterminate = busy; UpdateCommands(); }
        }
    }
    void UpdateBreadcrumbs()
    {
        breadcrumbs.Children.Clear();
        var location = listing?.Location;
        if (location == null) { breadcrumbBar.IsVisible = false; return; }
        var segments = new List<(string Label, ResourceLocation Target)>();
        if (listing.Physical)
        {
            var chain = new List<(string Label, string Full)>();
            string current = location.RootPath;
            while (!string.IsNullOrEmpty(current))
            {
                string name = Path.GetFileName(current.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                chain.Add((string.IsNullOrEmpty(name) ? current : name, current));
                string parent = UiPlatform.Storage.ParentPath(current);
                if (string.IsNullOrEmpty(parent) || string.Equals(parent, current, StringComparison.Ordinal)) break;
                current = parent;
                if (chain.Count >= 5) break;
            }
            chain.Reverse();
            foreach (var item in chain) segments.Add((item.Label, new ResourceLocation(item.Full)));
        }
        else
        {
            string parent = UiPlatform.Storage.ParentPath(location.RootPath);
            if (!string.IsNullOrEmpty(parent))
            {
                string parentName = Path.GetFileName(parent.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                segments.Add((string.IsNullOrEmpty(parentName) ? parent : parentName, new ResourceLocation(parent)));
            }
            string rootName = Path.GetFileName(location.RootPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            segments.Add((string.IsNullOrEmpty(rootName) ? location.RootPath : rootName, new ResourceLocation(location.RootPath, InputFormatId: location.InputFormatId)));
            for (int i = 0; i < location.Chain.Length; i++)
            {
                string part = Path.GetFileName(location.Chain[i].TrimEnd('/'));
                segments.Add((string.IsNullOrEmpty(part) ? location.Chain[i] : part,
                    new ResourceLocation(location.RootPath, location.Chain[..(i + 1)], "", InputFormatId: location.InputFormatId)));
            }
            if (!string.IsNullOrEmpty(location.Directory))
            {
                string[] dirs = location.Directory.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
                string prefix = "";
                foreach (string dir in dirs)
                {
                    prefix += dir + "/";
                    segments.Add((dir, new ResourceLocation(location.RootPath, location.Chain, prefix, InputFormatId: location.InputFormatId)));
                }
            }
        }
        breadcrumbBar.IsVisible = segments.Count > 1;
        for (int i = 0; i < segments.Count; i++)
        {
            if (i > 0)
                breadcrumbs.Children.Add(new TextBlock { Text = "›", Opacity = 0.45, VerticalAlignment = VerticalAlignment.Center, FontSize = 12, Margin = new Thickness(1, 0) });
            var seg = segments[i];
            bool isLast = i == segments.Count - 1;
            var btn = new Button { Content = seg.Label, Classes = { "crumb" } };
            if (isLast) btn.Classes.Add("current");
            else btn.Click += async (_, _) => { if (!busy) await Guard(() => LoadLocationAsync(seg.Target)); };
            breadcrumbs.Children.Add(btn);
        }
    }
    void UpdateListingStatus()
    {
        if (listing == null) return;
        string scope = listing.Physical ? Text["Folders"] : listing.Tag == "media" ? Text["Media"] : listing.Tag;
        string count = !string.IsNullOrEmpty(search.Text) && files.ItemCount != listing.Entries.Length
            ? $"{files.ItemCount} / {listing.Entries.Length}"
            : listing.Entries.Length == 1 ? Text["OneEntry"] : Text.Format("EntryCount", listing.Entries.Length);
        var selected = files.SelectedItems.Cast<BrowserEntry>().ToArray();
        string selectionBadge = selected.Length > 0
            ? " · " + Text.Format("SelectedCount", selected.Length, FormatSize(selected.Where(e => !e.IsDirectory).Sum(e => Math.Max(0L, e.Size))))
            : "";
        string encodingBadge = string.Equals(Settings.TextEncoding, "auto", StringComparison.OrdinalIgnoreCase) ? "" : " · " + Settings.TextEncoding;
        status.Text = scope + " · " + count + selectionBadge + encodingBadge;
    }
    sealed record FolderNode(string Title, ResourceLocation Location, bool Child = false);
    void BuildFolders()
    {
        if (listing == null) { folders.ItemsSource = Array.Empty<FolderNode>(); return; }
        // Data only: ListBox virtualizes the current level instead of creating a control per directory.
        var nodes = new List<FolderNode>();
        foreach (var root in roots.Where(r => r.RootPath != listing.Location.RootPath)) nodes.Add(new(Path.GetFileName(root.RootPath), root));
        int currentIndex = nodes.Count;
        nodes.Add(new(Text["AllFiles"], listing.Location));
        foreach (var entry in listing.Entries.Where(e => e.IsDirectory))
            nodes.Add(new(entry.DisplayName, listing.Physical ? new(Path.Combine(listing.Location.RootPath, entry.Name)) : listing.Location.EnterDirectory(entry.Name), true));
        bool previous = updatingRows;
        updatingRows = true;
        try { folders.ItemsSource = nodes; folders.SelectedIndex = currentIndex; }
        finally { updatingRows = previous; }
    }
    void RefreshFiles(int delay = 0) => _ = Guard(() => RefreshFilesAsync(delay));
    async Task RefreshFilesAsync(int delay = 0, BrowserTab restoring = null, bool updatePreview = true)
    {
        filterCancellation?.Cancel(); using var cancel = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token); filterCancellation = cancel;
        int ticket = ++filterGeneration;
        try
        {
            if (delay > 0) await Task.Delay(delay,cancel.Token);
            emptyTitle.Text = listing == null ? Text["WelcomeTitle"] : string.IsNullOrEmpty(search.Text) ? Text["EmptyFolder"] : Text["NoMatches"];
            emptyBody.Text = listing == null ? Text["WelcomeHint"] : string.IsNullOrEmpty(search.Text) ? Text["EmptyHint"] : Text["SearchHint"];
            emptyActions.IsVisible = listing == null;
            if (listing == null) { fileEmpty.IsVisible = true; return; }
            var source=listing; string query=search.Text??"",sort=Settings.Sort,culture=Text.Language; bool descending=Settings.SortDescending;
            var rows=await Task.Run(()=>
            {
                var data=source.Entries.Select((e,i)=>new BrowseRow(i,e.DisplayName,e.Type,e.Size,e.IsDirectory)).ToArray();
                return BrowsePlanning.Visible(data,query,sort,descending,culture).Select(i=>source.Entries[i]).ToArray();
            },cancel.Token);
            if(cancel.IsCancellationRequested || ticket!=filterGeneration || listing!=source || isClosed)return;
            var selected=currentTab.Selection.ToHashSet(StringComparer.Ordinal);
            var scroll=files.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault();var scrollOffset=restoring?.Scroll??scroll?.Offset??default;
            updatingRows=true;
            try
            {
                files.Selection.Clear();files.ItemsSource=rows;files.IsEnabled=!busy && rows.Length>0;
                files.Selection.BeginBatchUpdate();
                try
                {
                files.Selection.Clear();
                int focused=Array.FindIndex(rows,e=>e.Name==currentTab.Focused && selected.Contains(e.Name));
                if(focused>=0)files.Selection.Select(focused);
                for(int i=0;i<rows.Length;i++)
                    if(selected.Contains(rows[i].Name))
                    {
                        int first=i;while(i+1<rows.Length && selected.Contains(rows[i+1].Name))i++;
                        files.Selection.SelectRange(first,i);
                    }
                }
                finally {files.Selection.EndBatchUpdate();}
            }
            finally {updatingRows=false;}
            if(scroll!=null)
            {
                scroll.Offset=scrollOffset;
                if(restoring!=null)Dispatcher.UIThread.Post(()=>
                {
                    if(!isClosed && currentTab==restoring && ticket==filterGeneration)scroll.Offset=scrollOffset;
                },DispatcherPriority.Loaded);
            }
            currentTab.Selection=files.SelectedItems.Cast<BrowserEntry>().Select(e=>e.Name).ToArray();
            var selectedEntry = files.SelectedItem as BrowserEntry;
            currentTab.Focused = selectedEntry?.Name;
            UpdateTabHeaders();
            fileEmpty.IsVisible=rows.Length==0;UpdateCommands();
            if (!busy && !loading) UpdateListingStatus();
            if (updatePreview && restoring == null && previewEntry?.Name != (selectedEntry?.IsDirectory == false ? selectedEntry.Name : null))
                _ = PreviewSelection();
        }
        catch(OperationCanceledException)when(cancel.IsCancellationRequested){}
        finally {if(ReferenceEquals(filterCancellation,cancel))filterCancellation=null;}
    }
    static BrowserEntry EntryAt(object source) => source is Control control
        ? (control as ListBoxItem ?? control.FindAncestorOfType<ListBoxItem>())?.DataContext as BrowserEntry : null;

    bool OpensInPreview(BrowserEntry entry) => !entry.IsDirectory &&
        (listing.Physical && LightweightResources.IsOrdinaryName(entry.Name) || typeOverrides.GetValueOrDefault(entry.Name, entry.Type) == "video" || listing.Tag == "media");

    ResourceLocation EntryLocation(BrowserEntry entry) => listing.Physical ? new(Path.Combine(listing.Location.RootPath, entry.Name)) :
        entry.IsDirectory ? listing.Location.EnterDirectory(entry.Name) : listing.Location.EnterArchive(entry.Name);

    async Task OpenSelected()
    {
        if (files.SelectedItem is not BrowserEntry entry) return;
        if (OpensInPreview(entry)) { await PreviewSelection(); return; }
        try { await LoadLocationAsync(EntryLocation(entry)); }
        catch (WorkerOperationException e) when (!entry.IsDirectory && e.RemoteType == "UnknownFormatException") { await PreviewSelection(); }
    }
    async Task PreviewSelection(bool resetEncoding = true,long offset = 0)
    {
        if (updatingRows) return;
        string code = resetEncoding ? "auto" : (previewEncoding.SelectedItem as UiChoice)?.Value;
        ClearPreview();
        if (files.SelectedItem is not BrowserEntry { IsDirectory: false } entry || listing == null) return;
        UpdatePreviewEncodings(code, entry);
        previewPrompt.IsVisible = false; previewInfo.Text = Text["Preparing"]; previewInfo.IsVisible = true;
        previewEntry = entry; previewEncoding.IsVisible = true;
        currentTab.Selection=files.SelectedItems.Cast<BrowserEntry>().Select(e=>e.Name).ToArray();UpdateTabHeaders();
        await ShowPreviewPage(offset, debounce: true);
    }
    void ClearPreview()
    {
        ++generation; previewCancellation?.Cancel(); StopAudio();
        previewEntry = null; preview = null; previewPrompt.IsVisible = true; bitmap?.Dispose(); bitmap = null; image.Source = null;
        imageScroll.IsVisible = imageControls.IsVisible = text.IsVisible = audioControls.IsVisible = pageControls.IsVisible = previewEncoding.IsVisible = previewInfo.IsVisible = false;
        text.Text = previewInfo.Text = "";
        UpdateCommands();
    }
    async Task ShowPreviewPage(long offset, bool debounce = false, bool keepPageOnError = false, bool forceHex = false)
    {
        if (previewEntry == null || listing == null) return;
        previewCancellation?.Cancel(); using var cancel = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token); previewCancellation = cancel;
        UpdateCommands();
        int ticket = ++generation;
        try
        {
            StopAudio();
            var location=listing.Location; var entry=previewEntry;
            string code=forceHex ? "hex" : (previewEncoding.SelectedItem as UiChoice)?.Value??"auto";
            string forced=typeOverrides.GetValueOrDefault(entry.Name);
            string sourcePath=listing.Physical?Path.Combine(location.RootPath,entry.Name):location.RootPath;
            var fingerprint=await Task.Run(()=>ArchiveFingerprint.Read(sourcePath),cancel.Token);
            string cacheKey=WorkerProtocol.Serialize(new {location,entry.Name,fingerprint,code,forced,offset,Settings.Context,Settings.FitImage,OptionsJson=options.Text,Profile=sessionOptions.GetValueOrDefault(location.RootPath)});
            ResourcePreview result;
            if(!previewCache.TryGet(cacheKey,out result))
            {
                // Cached previews are already cheap; debounce only decoder work.
                if(debounce)await Task.Delay(120,cancel.Token);
                cancel.Token.ThrowIfCancellationRequested();
                Directory.CreateDirectory(DesktopServices.CacheDirectory);
                string output=Path.Combine(DesktopServices.CacheDirectory,"preview-"+Guid.NewGuid().ToString("N")+".bgra");
                using(File.Create(output)){}
                try
                {
                    result=await Request<ResourcePreview>(new("resource-preview",null,Location:location,Entry:entry.Name,ForcedType:forced,Offset:offset,
                        PreviewMode:code is "hex" or "script" or "text"?code:"auto",PreviewEncoding:null,Output:output,
                        PreviewWidth:Settings.FitImage?Math.Max(320,(int)imageScroll.Bounds.Width*2):0,
                        PreviewHeight:Settings.FitImage?Math.Max(320,(int)imageScroll.Bounds.Height*2):0),cancel.Token);
                    if(result.Pixels is { } pixels)
                    {
                        if(pixels.Path!=output || pixels.Width<=0 || pixels.Height<=0 || (long)pixels.Width*pixels.Height*4!=pixels.Bytes || pixels.Bytes>100L<<20 || new FileInfo(output).Length!=pixels.Bytes)throw new InvalidDataException("Invalid preview artifact.");
                        result=result with {Image=await File.ReadAllBytesAsync(output,cancel.Token)};
                    }
                    if(ticket==generation)previewCache.Put(cacheKey,result);
                }
                finally { _ = Task.Run(()=> { try {File.Delete(output);}catch(IOException){} }); }
            }
            Bitmap prepared=null;
            if(result.Image!=null)prepared=await Task.Run(()=>PrepareBitmap(result),cancel.Token);
            if(ticket!=generation || isClosed) {prepared?.Dispose();return;}
            preview=result;previewPrompt.IsVisible=false;bitmap?.Dispose();bitmap=prepared;image.Source=bitmap;
            imageScroll.IsVisible=result.Kind is "image" or "video";
            imageControls.IsVisible = result.Kind == "image";
            audioControls.IsVisible=result.Kind is "audio" or "video";
            text.IsVisible=result.Kind is "text" or "binary";pageControls.IsVisible=text.IsVisible;
            bool paged = result.Offset > 0 || result.More;
            prevPageButton.IsVisible = nextPageButton.IsVisible = paged;
            jumpToOffset.IsVisible = result.Kind == "binary";
            if (forceHex || result.Script != null) UpdatePreviewEncodings(forceHex ? "hex" : code, entry, result.Script);
            previewInfo.Text = FormatPreviewInfo(result);
            previewInfo.IsVisible = !string.IsNullOrEmpty(previewInfo.Text);
            text.Text = result.Text;
            UpdateImagePreviewChrome();
            ApplyPreviewWrap();
            UpdateCommands();
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested) { }
        catch (Exception e)
        {
            if (ticket == generation)
            {
                if (!keepPageOnError)
                {
                    preview = null;
                    image.Source = null; bitmap?.Dispose(); bitmap = null;
                    imageScroll.IsVisible = imageControls.IsVisible = audioControls.IsVisible = text.IsVisible = pageControls.IsVisible = false;
                }
                previewPrompt.IsVisible = false;
                string message = forceHex && (e is WorkerOperationException { RemoteType: "ArgumentOutOfRangeException" } or ArgumentOutOfRangeException)
                    ? Text["HexOffsetOutOfRange"] : Text.ErrorMessage(e.Message);
                previewInfo.Text = Text["Error"] + ": " + message;
                previewInfo.IsVisible = true;
            }
        }
        finally { if (ReferenceEquals(previewCancellation, cancel)) previewCancellation = null; UpdateCommands(); }
    }
    static IBrush CreateCheckerboardBrush(bool dark)
    {
        var a = new SolidColorBrush(dark ? Color.FromRgb(42, 42, 46) : Color.FromRgb(234, 234, 238));
        var b = new SolidColorBrush(dark ? Color.FromRgb(56, 56, 62) : Color.FromRgb(248, 248, 250));
        var group = new DrawingGroup();
        group.Children.Add(new GeometryDrawing { Brush = a, Geometry = new RectangleGeometry(new Rect(0, 0, 16, 16)) });
        group.Children.Add(new GeometryDrawing { Brush = b, Geometry = new RectangleGeometry(new Rect(0, 0, 8, 8)) });
        group.Children.Add(new GeometryDrawing { Brush = b, Geometry = new RectangleGeometry(new Rect(8, 8, 8, 8)) });
        return new DrawingBrush(group)
        {
            TileMode = TileMode.Tile,
            SourceRect = new RelativeRect(0, 0, 16, 16, RelativeUnit.Absolute),
            DestinationRect = new RelativeRect(0, 0, 16, 16, RelativeUnit.Absolute)
        };
    }
    void UpdateImagePreviewChrome()
    {
        if (fitToggle == null) return;
        bool dark = Avalonia.Application.Current?.ActualThemeVariant == ThemeVariant.Dark;
        imageFrame.Background = Settings.ImageCheckerboard && preview?.Kind == "image" ? CreateCheckerboardBrush(dark) : Brushes.Transparent;
        fitToggle.Content = Settings.FitImage ? Text["FitImage"] : Text["ActualSize"];
        fitToggle.Classes.Set("active", Settings.FitImage);
        gridToggle.Content = Text["Checkerboard"];
        gridToggle.Classes.Set("active", Settings.ImageCheckerboard);
    }
    void ApplySettings(bool save = true)
    {
        bool languageChanged = Text.Language != Settings.EffectiveLanguage;
        Text.Change(Settings.EffectiveLanguage);
        SyncTextEncoding();
        RefreshSchemeButton();
        if (languageChanged || !previewEncoding.Items.OfType<UiChoice>().Any())
        {
            UpdatePreviewEncodings((previewEncoding.SelectedItem as UiChoice)?.Value, previewEntry, preview?.Script);
            if (preview != null) previewInfo.Text = FormatPreviewInfo(preview);
        }
        MaterialTheme.Apply(Settings);
        menu.IsVisible = true; toolbar.IsVisible = Settings.ToolbarVisible; footer.IsVisible = Settings.StatusVisible;
        image.Stretch = Settings.FitImage ? Stretch.Uniform : Stretch.None;
        UpdateImagePreviewChrome();
        wrap.IsChecked = Settings.WrapText; ApplyPreviewWrap();
        imageScroll.HorizontalScrollBarVisibility = imageScroll.VerticalScrollBarVisibility = Settings.FitImage ?
            Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled : Avalonia.Controls.Primitives.ScrollBarVisibility.Auto;
        if (languageChanged && !busy && !loading) UpdateListingStatus();
        ApplyShortcutBindings(); if (save) store.Save(Settings); BuildMenus(); files.ContextMenu = BuildContextMenu();
        UpdateSortHeaders(); RefreshFiles(); BuildFolders(); UpdateTabHeaders();
    }
    void SyncTextEncoding()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var values = new[] { "auto", "gbk", "shift_jis", "utf-8", "utf-16", "utf-16BE", "gb18030", "big5" }
            .Concat(Encoding.GetEncodings().Select(e => e.Name)).Distinct().ToArray();
        var choices = values.Select(value => new UiChoice(value, value == "auto" ? Text["Auto"] : value)).ToArray();
        changingTextEncoding = true;
        try
        {
            textEncoding.ItemsSource = choices;
            var match = choices.FirstOrDefault(c => string.Equals(c.Value, Settings.TextEncoding, StringComparison.OrdinalIgnoreCase));
            textEncoding.SelectedItem = match;
            if (match == null) textEncoding.Text = Settings.TextEncoding;
            encodingError.Text = "";
            encodingError.IsVisible = false;
        }
        finally { changingTextEncoding = false; }
        UpdateAdvancedBadge();
    }
    void ApplyTextEncoding(string raw)
    {
        string trimmed = raw?.Trim() ?? "";
        string normalized = trimmed.Length == 0 || trimmed == Text["Auto"] ? "auto" : trimmed;
        try { new DecoderContext(TextEncoding: normalized).ResolveEncoding(); }
        catch (Exception e) when (e is ArgumentException or NotSupportedException)
        {
            encodingError.Text = Text.ErrorMessage(e.Message);
            encodingError.IsVisible = true;
            return;
        }
        encodingError.Text = "";
        encodingError.IsVisible = false;
        if (string.Equals(Settings.TextEncoding, normalized, StringComparison.Ordinal)) return;
        Settings.TextEncoding = normalized;
        SaveState();
        previewCache.Clear();
        UpdateAdvancedBadge();
        if (!busy && !loading) UpdateListingStatus();
        if (listing != null && !listing.Physical)
        {
            var selected = files.SelectedItem as BrowserEntry;
            var target = listing.Location with { Fingerprint = null };
            _ = Guard(async () =>
            {
                await LoadLocationAsync(target, false, true);
                if (selected != null && listing != null)
                    files.SelectedItem = listing.Entries.FirstOrDefault(e => selected.Index >= 0 ? e.Index == selected.Index : e.Name == selected.Name);
            });
        }
        else if (previewEntry != null)
        {
            long offset = preview?.Offset ?? 0;
            _ = Guard(() => ShowPreviewPage(offset));
        }
    }
    void UpdateAdvancedBadge()
    {
        var source = listing;
        string schemeName = source?.ProviderId == null ? "" : SchemeName(sessionOptions.GetValueOrDefault(source.Location.RootPath)
            ?.GetValueOrDefault(ScopedOptionsProvider.FormatKey(source.Location, source.ProviderId)));
        bool active = !string.Equals(Settings.TextEncoding, "auto", StringComparison.OrdinalIgnoreCase)
            || !string.IsNullOrWhiteSpace(options.Text)
            || !string.IsNullOrEmpty(schemeName);
        advancedButton.Classes.Set("active", active);
    }
    void ApplyPreviewWrap()
    {
        bool hex = preview?.Kind == "binary";
        bool wrapText = !hex && Settings.WrapText;
        wrap.IsVisible = text.IsVisible && !hex;
        text.TextWrapping = wrapText ? TextWrapping.Wrap : TextWrapping.NoWrap;
        ScrollViewer.SetHorizontalScrollBarVisibility(text, wrapText
            ? Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled
            : Avalonia.Controls.Primitives.ScrollBarVisibility.Auto);
    }
    string FormatPreviewInfo(ResourcePreview item)
    {
        if (item == null) return "";
        if (item.Kind is not ("text" or "binary")) return item.Text;
        if (item.Script is not { } scriptInfo) return item.Title;
        string capKey = scriptInfo.Capability is "roundtrip" or "export" or "text" or "identify"
            ? "ScriptCap." + scriptInfo.Capability
            : "ScriptCap.identify";
        return $"{item.Title} · {scriptInfo.Engine} ({scriptInfo.Format}) · {Text[capKey]}";
    }
    void UpdatePreviewEncodings(string code, BrowserEntry entry, ScriptPreviewInfo detected = null)
    {
        var choices = new List<UiChoice> { new("auto", Text["Automatic"]), new("text", Text["TextPreview"]) };
        bool allowDecompile = entry is { IsDirectory: false } && !(listing?.Tag == "media" && listing.Location.InputFormatId != null) &&
            (detected != null
                ? detected.Capability is "roundtrip" or "export" || ScriptOutputFormats.ForInput(entry.Name) != null
                : ScriptOutputFormats.ForInput(entry.Name) != null || ScriptOutputFormats.NeedsSignature(entry.Name));
        if (allowDecompile)
            choices.Add(new("script", Text["DecompiledPreview"]));
        choices.Add(new("hex", Text["HexPreview"]));
        changingEncoding = true;
        try { previewEncoding.ItemsSource = choices; previewEncoding.SelectedItem = choices.FirstOrDefault(choice => choice.Value == code) ?? choices[0]; }
        finally { changingEncoding = false; }
    }
    void SetBusy(bool value)
    {
        busy = value; progress.IsIndeterminate = progress.IsVisible = value; footer.IsVisible = Settings.StatusVisible || value; status.Classes.Remove("error");
        path.IsEnabled = search.IsEnabled = folders.IsEnabled = breadcrumbBar.IsEnabled = !value;
        files.IsEnabled = !value && files.ItemCount > 0;
        advancedButton.IsEnabled = pageControls.IsEnabled = imageControls.IsEnabled = previewEncoding.IsEnabled = audioControls.IsEnabled = !value;
        if (value) advancedFlyout.Hide();
        UpdateCommands();
    }
    void UpdateCommands()
    {
        tabStrip.IsEnabled=!busy && !choosingOperation;
        if(!busy && !choosingOperation){browsingReady?.TrySetResult();browsingReady=null;}
        foreach(var command in commands.Values)command.Update();
    }
    public async Task Guard(Func<Task> action)
    {
        var tab=currentTab;
        try { await action(); }
        catch (OperationCanceledException) { if(currentTab==tab && !loading && !busy)status.Text = Text["Cancelled"]; }
        catch (Exception error) { if(currentTab!=tab){DesktopServices.Log(error);return;} footer.IsVisible = true; status.Classes.Add("error"); status.Text = Text["Error"] + ": " + Text.ErrorMessage(error.Message); DesktopServices.Log(error); }
    }
}
