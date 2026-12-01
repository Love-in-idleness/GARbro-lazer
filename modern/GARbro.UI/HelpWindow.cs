using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input.Platform;
using Avalonia.Layout;
using Avalonia.Media;
using GARbro.Application;

namespace GARbro.Desktop;

public sealed class HelpWindow : AppWindow
{
    sealed record FormatRow(string Tag, string Mode, string Extensions, string Description, string Status);

    public HelpWindow(DesktopText text, AppSettings settings, ResourceFormatInfo[] formats, string page, SettingsStore store = null)
    {
        Title = text["Help"]; Width = 860; Height = 660; WindowStartupLocation = WindowStartupLocation.CenterOwner; WaylandTextInput.Attach(this);
        var tabs = new TabControl();
        Control Reader(string content) => MarkdownView.Create(content);
        var manual = new TabItem { Header = text["Manual"], Content = Reader(DesktopServices.ReadResource("manual." + text.Language + ".md")) }; tabs.Items.Add(manual);
        var about = new Grid { RowDefinitions = new("Auto,*"), RowSpacing = 10, Margin = new Thickness(12) };
        var aboutHeader = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 12 };
        var aboutMeta = new StackPanel { Spacing = 4 };
        aboutMeta.Children.Add(new TextBlock { Text = "GARbro " + DesktopServices.Version, FontSize = 20, FontWeight = FontWeight.SemiBold });
        aboutMeta.Children.Add(new TextBlock { Text = text["Authors"], Classes = { "muted" } });
        aboutMeta.Children.Add(new TextBlock { Text = text["Registered"] + ": " + formats.Length + " · " + text["RegisteredOnly"], Classes = { "muted" }, FontSize = 12, TextWrapping = TextWrapping.Wrap });
        aboutHeader.Children.Add(aboutMeta);
        var site = new Button { Content = DesktopServices.Repository, VerticalAlignment = VerticalAlignment.Top }; site.Click += (_, _) => DesktopServices.OpenUrl(DesktopServices.Repository);
        Grid.SetColumn(site, 1); aboutHeader.Children.Add(site);
        about.Children.Add(aboutHeader);
        var formatTabs = new TabControl();
        using var ledger = JsonDocument.Parse(DesktopServices.ReadResource("portable-status.json"));
        var verified = ledger.RootElement.GetProperty("compiled").EnumerateArray().ToDictionary(r => r.GetProperty("class").GetString() + "/" + r.GetProperty("tag").GetString(), r => r.Clone());
        string Details(ResourceFormatInfo format)
        {
            if (!verified.TryGetValue(format.Id.Split(':', 2).Last() + "/" + format.Tag, out var status)) return text["NotVerified"];
            bool tested = new[] { "recognition", "list", "raw_extract", "conversion" }.Any(k => status.GetProperty(k).GetString() == "fixture-verified");
            bool created = status.TryGetProperty("creation", out var creation) && creation.GetString() == "fixture-verified";
            var parts = new[]
            {
                tested ? text["FixtureVerified"] : created ? text["CreationVerified"] : text["NotVerified"],
                string.Join(", ", status.GetProperty("fixtures").EnumerateArray().Select(f => f.GetString())),
                string.Join(" ", status.GetProperty("limitations").EnumerateArray().Select(f => text.Limitation(f.GetString())))
            }.Where(s => !string.IsNullOrWhiteSpace(s));
            return string.Join(" · ", parts);
        }
        var rowTemplate = new FuncDataTemplate<FormatRow>((row, _) =>
        {
            if (row == null) return new Control();
            var stack = new StackPanel { Spacing = 2, Margin = new Thickness(4, 4) };
            var head = new Grid { ColumnDefinitions = new("Auto,Auto,*"), ColumnSpacing = 8 };
            head.Children.Add(new TextBlock { Text = row.Tag, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center });
            var mode = new TextBlock { Text = row.Mode, FontSize = 11.5, Classes = { "muted" }, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(mode, 1); head.Children.Add(mode);
            var ext = new TextBlock { Text = row.Extensions, FontSize = 11.5, Classes = { "muted" }, TextTrimming = TextTrimming.CharacterEllipsis, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(ext, 2); head.Children.Add(ext);
            stack.Children.Add(head);
            stack.Children.Add(new TextBlock { Text = row.Description + " · MIT", FontSize = 12.5, TextWrapping = TextWrapping.Wrap });
            stack.Children.Add(new TextBlock { Text = row.Status, FontSize = 11.5, Classes = { "muted" }, TextWrapping = TextWrapping.Wrap });
            return stack;
        });
        foreach (var type in new[] { ("archive", "Archives"), ("image", "Images"), ("audio", "Audio"), ("script", "Scripts") })
        {
            var panel = new DockPanel(); var search = new TextBox { PlaceholderText = text["Search"], Margin = new Thickness(0, 0, 0, 8) }; DockPanel.SetDock(search, Dock.Top); panel.Children.Add(search);
            var listing = new ListBox { ItemTemplate = rowTemplate }; panel.Children.Add(listing);
            void Refresh() => listing.ItemsSource = formats.Where(f => f.Type == type.Item1 && (f.Tag + " " + f.Description + " " + string.Join(" ", f.Extensions)).Contains(search.Text ?? "", StringComparison.OrdinalIgnoreCase))
                .Select(f => new FormatRow(f.Tag, f.CanWrite ? text["ReadWrite"] : text["ReadOnly"], string.Join(", ", f.Extensions.Select(e => "." + e)), f.Description, Details(f))).ToArray();
            search.TextChanged += (_, _) => Refresh(); Refresh(); formatTabs.Items.Add(new TabItem { Header = text[type.Item2], Content = panel });
        }
        formatTabs.Items.Add(new TabItem { Header = text["Video"], Content = Reader(text["VideoFormatsInfo"]) });
        Grid.SetRow(formatTabs, 1); about.Children.Add(formatTabs); var aboutTab = new TabItem { Header = text["About"], Content = about }; tabs.Items.Add(aboutTab);
        var license = new TabItem { Header = text["License"], Content = Reader(text["LegalNotice"] + "\n\n```\n" + DesktopServices.ReadResource("LICENSE").Trim() + "\n```\n\n" + DesktopServices.ReadResource("third-party.md")) }; tabs.Items.Add(license);
        string sysInfo = "GARbro " + DesktopServices.Version + "\n" + RuntimeInformation.OSDescription + "\n" + RuntimeInformation.FrameworkDescription + "\n" + RuntimeInformation.ProcessArchitecture;
        var diagPanel = new DockPanel();
        var diagCard = new Border { CornerRadius = new CornerRadius(12), Padding = new Thickness(12, 10), Margin = new Thickness(16, 12, 16, 4) };
        diagCard.Bind(Border.BackgroundProperty, diagCard.GetResourceObservable("M3SurfaceContainerLow"));
        var diagGrid = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 12 };
        diagGrid.Children.Add(new SelectableTextBlock { Text = sysInfo.Replace("\n", " · "), FontSize = 12, Classes = { "muted" }, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
        var copyDiag = new Button { Name = "CopyDiagnostics", Content = text["CopyDiagnostics"], VerticalAlignment = VerticalAlignment.Center };
        copyDiag.Click += async (_, _) =>
        {
            if (Clipboard != null) await Clipboard.SetTextAsync(sysInfo);
            copyDiag.Content = text["Copied"];
        };
        Grid.SetColumn(copyDiag, 1); diagGrid.Children.Add(copyDiag);
        diagCard.Child = diagGrid;
        DockPanel.SetDock(diagCard, Dock.Top); diagPanel.Children.Add(diagCard);
        diagPanel.Children.Add(Reader(DesktopServices.ReadResource("troubleshoot." + text.Language + ".md")));
        var diagnostics = new TabItem { Header = text["Troubleshoot"], Content = diagPanel }; tabs.Items.Add(diagnostics);
        var updates = new StackPanel { Spacing = 12, Margin = new Avalonia.Thickness(12) }; var message = new TextBlock { TextWrapping = TextWrapping.Wrap }; updates.Children.Add(message);
        var check = new Button { Content = text["Updates"] }; var database = new Button { Content = text["DatabaseUpdate"] };
        var import = new Button { Content = text["ImportSchemes"], Name = "ImportSchemes" };
        updates.Children.Add(check); updates.Children.Add(database); updates.Children.Add(import);
        var cancellation = new CancellationTokenSource();
        Closed += (_, _) => { cancellation.Cancel(); cancellation.Dispose(); };
        var token = cancellation.Token;
        async Task RunUpdate(Func<Task> run)
        {
            check.IsEnabled = database.IsEnabled = import.IsEnabled = false; message.Text = text["Working"];
            try { await run(); }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { }
            catch (Exception error) { message.Text = text["Error"] + ": " + text.ErrorMessage(error.Message); DesktopServices.Log(error); }
            finally { check.IsEnabled = database.IsEnabled = import.IsEnabled = true; }
        }
        void Activate((string Path, GameRes.SchemeImportReport Report) candidate)
        {
            token.ThrowIfCancellationRequested();
            var report = candidate.Report;
            message.Text = text.Format("SchemeImportReport", report.Version, report.Applied.Length, report.Unported.Length, report.Failed.Count);
            if (candidate.Path == null)
            {
                message.Text += "\n" + text["Error.Format database contains incompatible schemes."] + " " + string.Join(", ", report.Failed.Keys);
                return;
            }
            string previous = settings.SchemesFile;
            settings.SchemesFile = candidate.Path;
            try { (store ?? new SettingsStore()).Save(settings); message.Text += "\n" + text["DatabaseUpdated"]; }
            catch { settings.SchemesFile = previous; throw; }
        }
        Button download = null;
        check.Click += async (_, _) => await RunUpdate(async () =>
        {
            var release = await UpdateService.CheckAsync(token);
            token.ThrowIfCancellationRequested();
            if (download != null) { updates.Children.Remove(download); download = null; }
            bool newer = UpdateService.IsNewer(release.Version, DesktopServices.Version);
            message.Text = newer ? text.Format("UpdateAvailable", release.Version) : text["UpdateNone"];
            if (newer)
            {
                download = new Button { Content = release.Version };
                download.Click += (_, _) => DesktopServices.OpenUrl(release.Url);
                updates.Children.Add(download);
            }
        });
        database.Click += async (_, _) => await RunUpdate(async () => Activate(await UpdateService.UpdateDatabaseAsync(await UpdateService.CheckAsync(token), settings, token)));
        import.Click += async (_, _) => await RunUpdate(async () =>
        {
            var selection = await UiPlatform.Storage.PickInputsAsync(false, token, allowMultiple: false, title: text["ImportSchemes"], patterns: ["*.json", "*.json.gz"]);
            if (selection.Length == 0) { message.Text = ""; return; }
            var source = selection.Single();
            await UiPlatform.Storage.PrepareAsync(source, token);
            Activate(await UpdateService.ImportDatabaseAsync(source.LocalPath, settings, token));
        });
        var updateTab = new TabItem { Header = text["Updates"], Content = updates }; tabs.Items.Add(updateTab);
        foreach (var tab in tabs.Items.OfType<TabItem>().Concat(formatTabs.Items.OfType<TabItem>())) { tab.FontSize = 14; tab.Padding = new Thickness(12, 8); }
        tabs.SelectedItem = page switch { "About" => aboutTab, "License" => license, "Troubleshoot" => diagnostics, "Updates" => updateTab, _ => manual };
        var root = new DockPanel { Margin = new Thickness(12) }; var close = new Button { Content = text["Close"], IsCancel = true, Margin = new Thickness(0, 10, 0, 0), HorizontalAlignment = HorizontalAlignment.Right }; close.Click += (_, _) => Close(); DockPanel.SetDock(close, Dock.Bottom); root.Children.Add(close); root.Children.Add(Dialogs.ResponsivePages(tabs)); Content = root;
    }
}
