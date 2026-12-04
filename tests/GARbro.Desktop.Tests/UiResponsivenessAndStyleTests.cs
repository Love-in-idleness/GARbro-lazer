using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using GARbro.Application;
using GARbro.Desktop;
using Xunit;

public sealed class UiResponsivenessAndStyleTests
{
    static async Task Until(Func<bool> condition)
    {
        for (int i = 0; i < 200 && !condition(); i++)
            await Task.Delay(20, TestContext.Current.CancellationToken);
        Assert.True(condition());
        await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
    }

    sealed class BlockingProbeWorker : IWorkerClient
    {
        public TaskCompletionSource Started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public int ListCalls;
        public async Task<T> ExecuteAsync<T>(WorkerRequest request, WorkerLimits limits,
            IProgress<ExtractionProgress> progress = null, CancellationToken cancellation = default)
        {
            if (request.Operation == "resource-warm")
                return (T)(object)new System.Collections.Generic.Dictionary<string, string>();
            if (request.Operation == "resource-list")
            {
                Interlocked.Increment(ref ListCalls);
                Started.TrySetResult();
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellation);
            }
            throw new OperationCanceledException(cancellation);
        }
    }

    [AvaloniaFact]
    public async Task ExplicitCancelAndTabSwitchingWorkDuringSlowAutoDetection()
    {
        string root = Directory.CreateTempSubdirectory("garbro-slow-detect-").FullName;
        string target = Path.Combine(root, "slow.arc");
        File.WriteAllBytes(target, new byte[64]);
        var original = UiPlatform.Worker;
        var blocker = new BlockingProbeWorker();
        UiPlatform.Worker = blocker;
        var window = new MainWindow(new SettingsStore(Path.Combine(root, "settings.json")));
        window.Show();
        try
        {
            var loading = window.LoadArchiveAsync(target);
            await blocker.Started.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

            // Explicit Cancel must stop the load and prevent auto-reloading when returning to the tab.
            var cancelBtn = window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "CancelOperation");
            Assert.True(cancelBtn.IsEnabled);
            cancelBtn.Command.Execute(null);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => loading);
            int callsAfterCancel = blocker.ListCalls;

            var tabs = window.GetVisualDescendants().OfType<ListBox>().Single(c => c.Name == "ResourceTabs");
            var primary = OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control;
            window.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.T, KeyModifiers = primary });
            await Until(() => tabs.ItemCount == 2 && tabs.SelectedIndex == 1);

            // Switching back via keyboard shortcut must work and must not re-run the explicitly cancelled load.
            window.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Tab, KeyModifiers = KeyModifiers.Control | KeyModifiers.Shift });
            await Until(() => tabs.SelectedIndex == 0);
            await Task.Delay(60, TestContext.Current.CancellationToken);
            Assert.Equal(callsAfterCancel, blocker.ListCalls);
        }
        finally
        {
            window.Close();
            UiPlatform.Worker = original;
            Directory.Delete(root, true);
        }
    }

    [AvaloniaFact]
    public async Task FormatSpecificEditableEncodingSavesTypedCodePage()
    {
        var owner = new Window();
        owner.Show();
        var settings = new AppSettings();
        var format = new ResourceFormatInfo(
            "ArcFormats.Portable:GameRes.Formats.Test.SampleOpener",
            "SAMPLE", "archive", "Sample archive", new[] { "arc" }, false,
            new[] { new FormatSettingInfo("Encoding", "Encoding", "Text encoding", "encoding", JsonSerializer.SerializeToElement(932)) },
            null);
        try
        {
            var dialog = new SettingsWindow(settings, new DesktopText("en-US"), new[] { format }, "Formats");
            var result = dialog.ShowDialog<bool>(owner);
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
            var list = dialog.GetVisualDescendants().OfType<ListBox>().Single(l => l.Name == "FormatList");
            list.SelectedIndex = 0;
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
            var combo = dialog.GetVisualDescendants().OfType<ComboBox>().Single(c => c.Name == "SettingEncoding");
            combo.SelectedItem = "932";
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
            combo.Text = "not-a-codepage";
            combo.SelectedItem = null;
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
            var save = dialog.GetVisualDescendants().OfType<Button>().Single(b => b.Content as string == "Save");
            save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
            Assert.False(result.IsCompleted);
            combo.Text = "949";
            combo.SelectedItem = null;
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
            save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.True(await result);
            string key = format.Id + "/Encoding";
            Assert.True(settings.FormatSettings.ContainsKey(key));
            Assert.Equal(949, settings.FormatSettings[key].GetInt32());
        }
        finally { owner.Close(); }
    }

    [AvaloniaFact]
    public async Task RoundedCornerStylesApplyAcrossMainAndSettingsWindows()
    {
        string snapshots = Environment.GetEnvironmentVariable("GARBRO_UI_AUDIT_SCREENSHOTS");
        if (snapshots != null) Directory.CreateDirectory(snapshots);

        string root = Directory.CreateTempSubdirectory("garbro-style-audit-").FullName;
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Fixtures", "colors-rgba.png"), Path.Combine(root, "sample.png"));
        File.WriteAllText(Path.Combine(root, "notes.txt"), "Rounded UI verification");
        var store = new SettingsStore(Path.Combine(root, "settings.json"));
        store.Save(new AppSettings { Language = "zh-CN", Theme = "light", DynamicColors = false, Width = 1280, Height = 800 });
        var window = new MainWindow(store);
        window.Show();
        var host = window.DesktopHost;
        try
        {
            await window.LoadArchiveAsync(root);
            var files = window.GetVisualDescendants().OfType<ListBox>().Single(l => l.Name == "Files");
            files.SelectedIndex = files.Items.OfType<BrowserEntry>().ToList().FindIndex(e => e.Name == "notes.txt");
            await Until(() => window.GetVisualDescendants().OfType<TextBox>().Any(t => t.IsReadOnly && t.IsVisible && t.Text?.Contains("Rounded UI verification") == true));

            var advancedButton = window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "AdvancedOptions");
            var flyout = Assert.IsType<Flyout>(advancedButton.Flyout);
            var progress = window.GetVisualDescendants().OfType<ProgressBar>().Single();
            var colHeader = window.GetVisualDescendants().OfType<Button>().First(b => b.Classes.Contains("columnHeader"));
            var previewMode = window.GetVisualDescendants().OfType<ComboBox>().Single(c => c.Name == "PreviewEncoding");
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
            await Task.Delay(60, TestContext.Current.CancellationToken);

            Assert.True(advancedButton.CornerRadius.TopLeft >= 16);
            Assert.True(previewMode.CornerRadius.TopLeft >= 10);
            Assert.True(progress.CornerRadius.TopLeft >= 2);
            Assert.True(colHeader.CornerRadius.TopLeft >= 8);
            files.ContextMenu.Open(files);
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
            Assert.True(files.ContextMenu.CornerRadius.TopLeft >= 16);
            var menuItem = files.ContextMenu.Items.OfType<MenuItem>().First();
            Assert.True(menuItem.CornerRadius.TopLeft >= 10);
            files.ContextMenu.Close();
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);

            var settingsDialog = new SettingsWindow(store.Load(), new DesktopText("zh-CN"), Array.Empty<ResourceFormatInfo>(), "General");
            var pending = settingsDialog.ShowDialog<bool>(window);
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
            await Task.Delay(60, TestContext.Current.CancellationToken);
            var tabItem = settingsDialog.GetVisualDescendants().OfType<TabItem>().First();
            Assert.True(tabItem.CornerRadius.TopLeft >= 12);
            Assert.NotNull(settingsDialog.GetLogicalDescendants().OfType<TextBox>().Single(t => t.Name == "FormatSearch"));
            if (snapshots != null)
            {
                using (var sframe = settingsDialog.DesktopHost.CaptureRenderedFrame())
                    sframe.Save(Path.Combine(snapshots, "settings-desktop-light.png"), new PngBitmapEncoderOptions());
            }
            settingsDialog.Close(false);
            await pending;

            var helpDialog = new HelpWindow(new DesktopText("zh-CN"), store.Load(), Array.Empty<ResourceFormatInfo>(), "Manual", store);
            var helpPending = helpDialog.ShowDialog(window);
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
            await Task.Delay(60, TestContext.Current.CancellationToken);
            Assert.NotEmpty(helpDialog.GetVisualDescendants().OfType<SelectableTextBlock>());
            if (snapshots != null)
            {
                using (var hframe = helpDialog.DesktopHost.CaptureRenderedFrame())
                    hframe.Save(Path.Combine(snapshots, "help-manual-light.png"), new PngBitmapEncoderOptions());
            }
            var helpTabs = helpDialog.GetVisualDescendants().OfType<TabControl>().First();
            helpTabs.SelectedIndex = 3; // Troubleshoot
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
            await Task.Delay(60, TestContext.Current.CancellationToken);
            Assert.NotNull(helpDialog.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "CopyDiagnostics"));
            if (snapshots != null)
            {
                using (var tframe = helpDialog.DesktopHost.CaptureRenderedFrame())
                    tframe.Save(Path.Combine(snapshots, "help-troubleshoot-light.png"), new PngBitmapEncoderOptions());
            }
            helpDialog.Close();
            await helpPending;

            Assert.Equal(2, window.GetVisualDescendants().OfType<GridSplitter>().Count());
            Assert.True(window.GetVisualDescendants().OfType<ScrollViewer>().Single(s => s.Name == "BreadcrumbBar").IsVisible);
            Assert.False(window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PreviousPage").IsVisible);
            Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(), tb => tb.Text?.Contains("已选 1 项") == true);

            if (snapshots != null)
            {
                using (var frame = host.CaptureRenderedFrame())
                    frame.Save(Path.Combine(snapshots, "main-desktop-light.png"), new PngBitmapEncoderOptions());

                // Top-right Advanced flyout open screenshot.
                flyout.ShowAt(advancedButton);
                await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
                await Task.Delay(60, TestContext.Current.CancellationToken);
                using (var aframe = host.CaptureRenderedFrame())
                    aframe.Save(Path.Combine(snapshots, "main-advanced-open.png"), new PngBitmapEncoderOptions());
                flyout.Hide();

                // Dark theme verification screenshot with image preview + checkerboard toggles.
                files.SelectedIndex = files.Items.OfType<BrowserEntry>().ToList().FindIndex(e => e.Name == "sample.png");
                await Until(() => window.GetVisualDescendants().OfType<Image>().Any(i => i.Name == "PreviewImage" && i.Source != null));
                Assert.True(window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "ToggleCheckerboard").IsVisible);
                MaterialTheme.Apply(new AppSettings { Language = "zh-CN", Theme = "dark", DynamicColors = false });
                await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
                await Task.Delay(60, TestContext.Current.CancellationToken);
                using (var dframe = host.CaptureRenderedFrame())
                    dframe.Save(Path.Combine(snapshots, "main-desktop-dark.png"), new PngBitmapEncoderOptions());
                MaterialTheme.Apply(new AppSettings { Language = "zh-CN", Theme = "light", DynamicColors = false });

                // Compact/mobile width screenshot.
                window.MinWidth = 360;
                window.Width = 430;
                await Until(() => window.Bounds.Width < 600);
                await Task.Delay(60, TestContext.Current.CancellationToken);
                using (var cframe = host.CaptureRenderedFrame())
                    cframe.Save(Path.Combine(snapshots, "main-compact-light.png"), new PngBitmapEncoderOptions());
            }
        }
        finally
        {
            window.Close();
            MaterialTheme.Apply(new AppSettings());
            Directory.Delete(root, true);
        }
    }

    [AvaloniaFact]
    public async Task KeyboardFocusSortIndicatorAndFilteredStatusWork()
    {
        string root = Directory.CreateTempSubdirectory("garbro-ux-ergonomics-").FullName;
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Fixtures", "colors-rgba.png"), Path.Combine(root, "sample.png"));
        File.WriteAllText(Path.Combine(root, "notes.txt"), "hello");
        var store = new SettingsStore(Path.Combine(root, "settings.json"));
        store.Save(new AppSettings { Language = "en-US", Theme = "light", DynamicColors = false });
        var window = new MainWindow(store);
        window.Show();
        try
        {
            await window.LoadArchiveAsync(root);
            var headers = window.GetVisualDescendants().OfType<Button>().Where(b => b.Classes.Contains("columnHeader")).ToArray();
            var sorted = Assert.Single(headers, b => b.Classes.Contains("sorted"));
            Assert.Contains("↑", sorted.Content as string);
            sorted.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
            Assert.Contains("↓", sorted.Content as string);

            var primary = OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control;
            var search = window.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "Search");
            var path = window.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "Location");

            window.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.F, KeyModifiers = primary });
            Assert.True(search.IsFocused);
            search.Text = "sample";
            await Until(() => window.VisibleEntryCount == 1);
            Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(), tb => tb.Text?.Contains("1 / 3") == true);

            search.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Escape });
            await Until(() => string.IsNullOrEmpty(search.Text) && window.VisibleEntryCount == 3);

            window.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.L, KeyModifiers = primary });
            Assert.True(path.IsFocused);

            var navButtons = window.GetVisualDescendants().OfType<Button>().Where(b => b.Classes.Contains("navigationItem")).ToArray();
            Assert.Single(navButtons, b => b.Classes.Contains("selected"));
        }
        finally
        {
            window.Close();
            Directory.Delete(root, true);
        }
    }

    [AvaloniaFact]
    public async Task PreviewModeOffersOnlyViewModesAndAdvancedFlyoutControlsTextEncoding()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        string root = Directory.CreateTempSubdirectory("garbro-preview-mode-").FullName;
        // Include a NUL control byte so auto-detection defaults to hex, letting us verify forced Text mode + Shift_JIS decoding.
        byte[] payload = [.. Encoding.GetEncoding(932).GetBytes("こんにちは世界"), 0x00, 0x01];
        File.WriteAllBytes(Path.Combine(root, "dialogue.dat"), payload);
        var store = new SettingsStore(Path.Combine(root, "settings.json"));
        store.Save(new AppSettings { Language = "en-US", Theme = "light", DynamicColors = false });
        var window = new MainWindow(store);
        window.Show();
        try
        {
            await window.LoadArchiveAsync(root);
            var files = window.GetVisualDescendants().OfType<ListBox>().Single(l => l.Name == "Files");
            files.SelectedIndex = 0;
            var previewBox = window.GetVisualDescendants().OfType<TextBox>().Single(t => t.IsReadOnly);
            await Until(() => previewBox.IsVisible && previewBox.Text?.Contains("00000000") == true);

            var previewMode = window.GetVisualDescendants().OfType<ComboBox>().Single(c => c.Name == "PreviewEncoding");
            var values = previewMode.Items.OfType<UiChoice>().Select(c => c.Value).ToArray();
            Assert.Equal(["auto", "text", "hex"], values);

            var advancedButton = window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "AdvancedOptions");
            Assert.DoesNotContain("active", advancedButton.Classes);
            var flyout = Assert.IsType<Flyout>(advancedButton.Flyout);
            var encoding = Assert.IsAssignableFrom<Control>(flyout.Content).GetLogicalDescendants().OfType<ComboBox>().Single(c => c.Name == "Encoding");
            encoding.SelectedItem = encoding.Items.OfType<UiChoice>().Single(c => c.Value == "shift_jis");
            Assert.Equal("shift_jis", store.Load().TextEncoding);
            Assert.Contains("active", advancedButton.Classes);

            previewMode.SelectedItem = previewMode.Items.OfType<UiChoice>().Single(c => c.Value == "text");
            await Until(() => previewBox.Text?.Contains("こんにちは世界") == true);
            Assert.Contains("こんにちは世界", previewBox.Text);
        }
        finally
        {
            window.Close();
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public void PlainTextProbeThrowsUnknownFormatNotObjectDisposed()
    {
        string path = Path.Combine(Path.GetTempPath(), $"garbro-probe-{Guid.NewGuid():N}.txt");
        File.WriteAllText(path, "hello");
        try { Assert.Throws<GameRes.UnknownFormatException>(() => ArchiveService.ProbeResource(path)); }
        finally { File.Delete(path); }
    }

    [AvaloniaFact]
    public async Task ScriptRecognitionBannerShowsEngineAndCapabilityInPreview()
    {
        string root = Path.Combine(Path.GetTempPath(), "garbro-script-banner-" + Path.GetRandomFileName());
        Directory.CreateDirectory(root);
        File.WriteAllBytes(Path.Combine(root, "scene01.mjo"),
            System.Text.Encoding.ASCII.GetBytes("MajiroObjX1.000\0\x10\x00\x00\x00\x01\x02\x03\x04"));
        var store = new SettingsStore(Path.Combine(root, "settings.json"));
        store.Save(new AppSettings { Language = "zh-CN", Theme = "light", DynamicColors = false, Width = 1280, Height = 800 });
        var window = new MainWindow(store);
        window.Show();
        try
        {
            await window.LoadArchiveAsync(root);
            var files = window.GetVisualDescendants().OfType<ListBox>().Single(c => c.Name == "Files");
            await Until(() => files.ItemCount >= 1);
            var entry = files.Items.OfType<BrowserEntry>().Single(e => e.Name == "scene01.mjo");
            Assert.Equal("script", entry.Type);
            files.SelectedItem = entry;
            await Until(() => window.GetVisualDescendants().OfType<TextBlock>().Any(tb => tb.Text?.Contains("Majiro (MAJIRO)") == true));
            Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(), tb => tb.Text?.Contains("已识别（暂不支持反编译）") == true);
            var previewMode = window.GetVisualDescendants().OfType<ComboBox>().Single(c => c.Name == "PreviewEncoding");
            Assert.Equal(["auto", "text", "hex"], previewMode.Items.OfType<UiChoice>().Select(c => c.Value).ToArray());
            string snapshots = Environment.GetEnvironmentVariable("GARBRO_UI_AUDIT_SCREENSHOTS");
            if (snapshots != null)
            {
                await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
                await Task.Delay(60, TestContext.Current.CancellationToken);
                using var frame = window.DesktopHost.CaptureRenderedFrame();
                frame.Save(Path.Combine(snapshots, "script-identify-light.png"), new PngBitmapEncoderOptions());
            }
        }
        finally
        {
            window.Close();
            MaterialTheme.Apply(new AppSettings());
            Directory.Delete(root, true);
        }
    }
}
