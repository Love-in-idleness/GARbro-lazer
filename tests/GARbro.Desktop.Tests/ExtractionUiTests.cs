using System;
using System.IO;
using System.Linq;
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

public sealed class ExtractionUiTests
{
    [AvaloniaFact]
    public async Task PackingDialogKeepsMediaOriginalsByDefaultAndReturnsIndependentFormats()
    {
        var owner=new AppWindow();owner.Show();var text=new DesktopText("en-US");
        try
        {
            var format=new ResourceFormatInfo("XFL","XFL","archive","test",new[]{"xfl"},true,Array.Empty<FormatSettingInfo>(),"null");
            var wcg=new ResourceFormatInfo("wcg-writer","WCG","image","test",new[]{"wcg"},true,null,null);
            var tlg=new ResourceFormatInfo("tlg-reader","TLG","image","test",new[]{"tlg"},false,null,null);
            var pending=Dialogs.Creation(owner,text,new[]{format,wcg,tlg},Path.GetTempPath(),2,true);
            var host=Assert.Single(owner.DesktopHost.OwnedWindows);var controls=host.GetVisualDescendants().ToArray();
            var discard=controls.OfType<CheckBox>().Single(c=>c.Name=="PackingDiscardOriginalMedia");Assert.False(discard.IsEnabled);Assert.False(discard.IsChecked==true);
            Assert.DoesNotContain(controls.OfType<ComboBox>().Single(c=>c.Name=="ImageOutputFormat").Items.OfType<UiChoice>(),c=>c.Value==tlg.Id);
            foreach(var pair in new[]{("ImageOutputFormat",wcg.Id),("AudioOutputFormat","WAV"),("VideoOutputFormat","MP4"),("ScriptOutputFormat","GSC")})
            {
                var picker=controls.OfType<ComboBox>().Single(c=>c.Name==pair.Item1);Assert.Equal("",((UiChoice)picker.SelectedItem).Value);
                picker.SelectedItem=picker.Items.OfType<UiChoice>().Single(c=>c.Value==pair.Item2);
            }
            Assert.True(discard.IsEnabled);discard.IsChecked=true;
            Assert.Contains(controls.OfType<TextBlock>(),c=>c.Text?.Contains(text.Format("PackingSelectedScope",2))==true);
            Dialogs.SetPath(controls.OfType<TextBox>().Single(c=>c.Name=="ArchiveOutputPath"),Path.Combine(Path.GetTempPath(),"packing-ui.xfl"));
            controls.OfType<Button>().Single(c=>c.Content as string==text["Create"]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var choice=await pending;Assert.Equal(wcg.Id,choice.PackingOptions.ImageFormat);Assert.Equal("WAV",choice.PackingOptions.AudioFormat);Assert.Equal("MP4",choice.PackingOptions.VideoFormat);Assert.True(choice.PackingOptions.DiscardOriginalMedia);
            Assert.True(choice.PackingOptions.ConvertScripts);Assert.Equal("GSC",choice.PackingOptions.ScriptFormat);
        }
        finally {owner.Close();}
    }
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PackingCommandsCaptureTheirOwnScopeAndPreventOverlappingDataDialogs(bool selectedOnly)
    {
        string root=Path.Combine(Path.GetTempPath(),"garbro-create-snapshot-"+Guid.NewGuid()),input=Path.Combine(root,"input");Directory.CreateDirectory(input);
        var store=new SettingsStore(Path.Combine(root,"settings.json"));store.Save(new AppSettings {Language="en-US"});var window=new MainWindow(store);window.Show();var text=new DesktopText("en-US");
        try
        {
            foreach(string name in new[]{"one.txt","two.txt","leave.txt"})File.WriteAllText(Path.Combine(input,name),name);
            var advancedButton=window.GetVisualDescendants().OfType<Button>().Single(c=>c.Name=="AdvancedOptions");
            var flyout=Assert.IsType<Flyout>(advancedButton.Flyout);
            flyout.ShowAt(advancedButton);
            await Dispatcher.UIThread.InvokeAsync(()=>{},DispatcherPriority.Background);
            Assert.IsAssignableFrom<Control>(flyout.Content).GetLogicalDescendants().OfType<TextBox>().Single(c=>c.Name=="Options").Text="{\"Password\":\"reader-only\"}";
            flyout.Hide();
            await window.LoadArchiveAsync(input);var list=await VisibleFiles(window,3);
            var buttons=window.GetVisualDescendants().OfType<Button>().ToArray();
            var packSelected=buttons.Single(c=>c.Name=="PackSelected");
            var packAll=buttons.Single(c=>c.Name=="PackAll");
            Assert.False(packSelected.Command.CanExecute(null));
            Assert.True(packAll.Command.CanExecute(null));
            if(!selectedOnly)
            {
                window.GetVisualDescendants().OfType<TextBox>().Single(c=>c.Name=="Search").Text="one";
                await VisibleFiles(window,1);
            }
            foreach(var entry in list.Items.OfType<BrowserEntry>().Where(e=>e.Name!="leave.txt"))list.SelectedItems.Add(entry);
            var pack=selectedOnly?packSelected:packAll;
            Assert.True(pack.Command.CanExecute(null));
            pack.Command.Execute(null);
            Assert.False(buttons.Single(c=>c.Name=="ExtractAll").Command.CanExecute(null));
            for(int i=0;i<100 && !window.DesktopHost.OwnedWindows.Any();i++)await Task.Delay(100);
            var dialog=Assert.Single(window.DesktopHost.OwnedWindows);var controls=dialog.GetVisualDescendants().ToArray();
            Assert.Equal(text[pack.Name],dialog.Title);
            var format=controls.OfType<ComboBox>().Single(c=>c.Name=="ArchiveOutputFormat");format.SelectedItem=format.Items.OfType<ResourceFormatInfo>().Single(f=>f.Tag=="XFL");
            var output=controls.OfType<TextBox>().Single(c=>c.Name=="ArchiveOutputPath");
            Assert.Equal(Path.Combine(input,"archive.xfl"),Dialogs.PathValue(output));
            string archive=Path.Combine(root,"result.xfl");Dialogs.SetPath(output,archive);
            list.SelectedItems.Clear();
            controls.OfType<Button>().Single(c=>c.Content as string==text["Create"]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            for(int i=0;i<150 && !File.Exists(archive);i++)await Task.Delay(100);
            Assert.True(File.Exists(archive),string.Join(" | ",window.GetVisualDescendants().OfType<TextBlock>().Select(c=>c.Text)));
            var created=await WorkerArchiveSession.RequestAsync<BrowserListing>(Path.Combine(AppContext.BaseDirectory,"GARbro.Worker.dll"),new("resource-list",null,Location:new(archive)),new WorkerLimits(),null,default);
            string[] expected=selectedOnly?["one.txt","two.txt"]:["leave.txt","one.txt","two.txt"];
            Assert.Equal(expected,created.Entries.Select(e=>e.Name).OrderBy(n=>n).ToArray());
        }
        finally {window.Close();Directory.Delete(root,true);}
    }
    [AvaloniaFact]
    public async Task SearchAndSelectGameSchemeReloadsTheCurrentArchive()
    {
        string root=Directory.CreateTempSubdirectory("garbro-scheme-picker-").FullName;
        var store=new SettingsStore(Path.Combine(root,"settings.json"));store.Save(new AppSettings{Language="en-US"});
        var window=new MainWindow(store);window.Show();var text=new DesktopText("en-US");
        try
        {
            string path=Path.Combine(root,"sample.xp3");
            File.Copy(Path.Combine(AppContext.BaseDirectory,"Fixtures","standard.xp3"),path);
            await window.LoadArchiveAsync(path);
            var previous=window.CurrentLocation;
            var advancedButton=window.GetVisualDescendants().OfType<Button>().Single(c=>c.Name=="AdvancedOptions");
            var flyout=Assert.IsType<Flyout>(advancedButton.Flyout);
            flyout.ShowAt(advancedButton);
            await Dispatcher.UIThread.InvokeAsync(()=>{},DispatcherPriority.Background);
            var opener=Assert.IsAssignableFrom<Control>(flyout.Content).GetLogicalDescendants().OfType<Button>().Single(c=>c.Name=="Scheme");
            Assert.Contains(text["Automatic"],opener.Content?.ToString());
            opener.Command.Execute(null);
            for(int i=0;i<200 && !window.DesktopHost.OwnedWindows.Any();i++)await Task.Delay(25,TestContext.Current.CancellationToken);
            var dialog=Assert.Single(window.DesktopHost.OwnedWindows);
            const string title="Fate/hollow ataraxia";
            dialog.GetVisualDescendants().OfType<TextBox>().Single(c=>c.Name=="GameSchemeSearch").Text="hollow ataraxia";
            await Dispatcher.UIThread.InvokeAsync(()=>{},DispatcherPriority.Background);
            var list=dialog.GetVisualDescendants().OfType<ListBox>().Single(c=>c.Name=="GameSchemeList");
            Assert.DoesNotContain(list.Items.OfType<UiChoice>(),c=>c.Value=="");
            list.SelectedItem=list.Items.OfType<UiChoice>().Single(c=>c.Value==title);
            dialog.GetVisualDescendants().OfType<Button>().Single(c=>c.Content as string==text["Confirm"]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            for(int i=0;i<200 && ReferenceEquals(previous,window.CurrentLocation);i++)await Task.Delay(25,TestContext.Current.CancellationToken);
            Assert.NotSame(previous,window.CurrentLocation);
            Assert.Equal(path,window.CurrentLocation.RootPath);
            Assert.Contains(title,opener.Content?.ToString());
            await VisibleFiles(window,3);
        }
        finally {window.Close();Directory.Delete(root,true);}
    }
    [AvaloniaFact]
    public async Task ArchiveMenusShareTheToolbarCommandsAndRecursionCannotWidenTheSelection()
    {
        string root=Path.Combine(Path.GetTempPath(),"garbro-extract-ui-"+Guid.NewGuid());Directory.CreateDirectory(root);
        var window=new MainWindow();window.Show();
        try
        {
            foreach(string name in new[]{"first.xfl","second.xfl","leave.xfl"})File.Copy(Path.Combine(AppContext.BaseDirectory,"Fixtures","standard.xfl"),Path.Combine(root,name));
            await window.LoadArchiveAsync(root);
            var files=await VisibleFiles(window,3);
            foreach(var item in files.Items.OfType<BrowserEntry>().Where(e=>e.Name!="leave.xfl"))files.SelectedItems.Add(item);
            var buttons=window.GetVisualDescendants().OfType<Button>().ToArray();
            var process=buttons.Single(c=>c.Name=="MenuProcess").ContextMenu;
            Assert.Equal(4,process.Items.Count);Assert.DoesNotContain("Recursive",ShortcutCatalog.Defaults.Keys);
            foreach(string command in new[]{"ExtractSelected","ExtractAll","PackSelected","PackAll"})
            {
                var button=buttons.Single(c=>c.Name==command);
                foreach(var menu in new[]{process,files.ContextMenu})
                {
                    var item=menu.Items.OfType<MenuItem>().Single(c=>c.Command==button.Command);
                    Assert.Same(((PathIcon)button.Content).Data,((PathIcon)item.Icon).Data);
                }
            }
            if(Environment.GetEnvironmentVariable("GARBRO_PACKING_SCREENSHOTS") is { Length: > 0 } snapshots)
            {
                Directory.CreateDirectory(snapshots);
                double width=window.Width,minWidth=window.MinWidth;
                window.MinWidth=360;
                foreach(int size in new[]{1180,400})
                {
                    window.Width=size;
                    await Dispatcher.UIThread.InvokeAsync(()=>{},DispatcherPriority.Background);
                    using var frame=window.DesktopHost.CaptureRenderedFrame();
                    frame.Save(Path.Combine(snapshots,$"archive-toolbar-{size}.png"),new PngBitmapEncoderOptions());
                    foreach (var button in buttons.Where(b => b.Name is "ExtractSelected" or "ExtractAll" or "PackSelected" or "PackAll"))
                    {
                        var position = button.TranslatePoint(new Point(), window.DesktopHost).Value;
                        Assert.InRange(position.X + button.Bounds.Width, 0, window.DesktopHost.ClientSize.Width);
                    }
                }
                window.Width=width;
                window.MinWidth=minWidth;
            }
            var extract=buttons.Single(c=>c.Name=="ExtractSelected");
            extract.Command.Execute(null);
            var dialog=await WaitForOperationDialog(window);
            Assert.Equal(root,Dialogs.PathValue(dialog.GetVisualDescendants().OfType<TextBox>().Single(c=>c.Name=="OutputDirectoryPath")));
            var images = dialog.GetVisualDescendants().OfType<ComboBox>().Single(c => c.Name == "ImageOutputFormat");
            Assert.Contains(images.Items.OfType<UiChoice>(), c => c.Label == "WCG");
            Assert.DoesNotContain(images.Items.OfType<UiChoice>(), c => c.Label == "TLG");
            dialog.Close();await Dispatcher.UIThread.InvokeAsync(()=>{},DispatcherPriority.Background);
            await window.ExtractToAsync(Path.Combine(root,"out"),true,new(Recursive:true,DiscardChildArchives:true));
            Assert.True(File.Exists(Path.Combine(root,"out","first.xfl.unpacked","hello.txt")));
            Assert.True(File.Exists(Path.Combine(root,"out","second.xfl.unpacked","hello.txt")));
            Assert.False(Directory.Exists(Path.Combine(root,"out","leave.xfl.unpacked")));
        }
        finally {window.Close();Directory.Delete(root,true);}
    }
    [AvaloniaFact]
    public async Task ChangingSelectionWhileTheDialogIsOpenDoesNotChangeTheCapturedInput()
    {
        string root=Path.Combine(Path.GetTempPath(),"garbro-extraction-snapshot-"+Guid.NewGuid()),input=Path.Combine(root,"input"),output=Path.Combine(root,"out");Directory.CreateDirectory(input);
        var store=new SettingsStore(Path.Combine(root,"settings.json"));store.Save(new AppSettings {Language="en-US",OutputDirectory=output});var window=new MainWindow(store);window.Show();
        try
        {
            foreach(string name in new[]{"first.xfl","second.xfl","leave.xfl"})File.Copy(Path.Combine(AppContext.BaseDirectory,"Fixtures","standard.xfl"),Path.Combine(input,name));
            await window.LoadArchiveAsync(input);var files=await VisibleFiles(window,3);
            foreach(var item in files.Items.OfType<BrowserEntry>().Where(e=>e.Name is "first.xfl" or "second.xfl"))files.SelectedItems.Add(item);
            window.GetVisualDescendants().OfType<Button>().Single(c=>c.Name=="ExtractSelected").Command.Execute(null);
            var host=await WaitForOperationDialog(window);var controls=host.GetVisualDescendants().ToArray();
            controls.OfType<CheckBox>().Single(c=>c.Name=="RecursiveExtraction").IsChecked=true;
            controls.OfType<CheckBox>().Single(c=>c.Name=="DiscardChildArchives").IsChecked=true;
            files.SelectedItems.Clear();
            controls.OfType<Button>().Single(c=>c.Content as string=="Start").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var extractAll=window.GetVisualDescendants().OfType<Button>().Single(c=>c.Name=="ExtractAll");
            for(int i=0;i<100;i++)
            {
                if(File.Exists(Path.Combine(output,"second.xfl.unpacked","hello.txt")) && extractAll.Command.CanExecute(null))break;
                await Task.Delay(100);
            }
            Assert.True(File.Exists(Path.Combine(output,"first.xfl.unpacked","hello.txt")));Assert.True(File.Exists(Path.Combine(output,"second.xfl.unpacked","hello.txt")));
            Assert.False(Directory.Exists(Path.Combine(output,"leave.xfl.unpacked")));
        }
        finally {window.Close();Directory.Delete(root,true);}
    }
    [AvaloniaFact]
    public async Task ExtractionDialogKeepsItsScopeAndExposesIndependentOutputFormats()
    {
        var owner=new AppWindow();owner.Show();var text=new DesktopText("en-US");
        try
        {
            var result=Dialogs.Extraction(owner,text,Path.GetTempPath(),true,2);
            var host=Assert.Single(owner.DesktopHost.OwnedWindows);var controls=host.GetVisualDescendants().ToArray();
            var recurse=controls.OfType<CheckBox>().Single(c=>c.Name=="RecursiveExtraction");Assert.False(recurse.IsChecked);
            var discard=controls.OfType<CheckBox>().Single(c=>c.Name=="DiscardChildArchives");Assert.False(discard.IsEnabled);
            recurse.IsChecked=true;Assert.True(discard.IsEnabled);discard.IsChecked=true;
            var scripts=controls.OfType<ComboBox>().Single(c=>c.Name=="ScriptOutputFormat");
            Assert.Equal("",Assert.IsType<UiChoice>(scripts.SelectedItem).Value);
            scripts.SelectedItem=scripts.Items.OfType<UiChoice>().Single(c=>c.Value=="EXPORT");
            var discardMedia=controls.OfType<CheckBox>().Single(c=>c.Name=="DiscardOriginalMedia");Assert.True(discardMedia.IsEnabled);discardMedia.IsChecked=true;
            var audio=controls.OfType<ComboBox>().Single(c=>c.Name=="AudioOutputFormat");audio.SelectedItem=audio.Items.OfType<UiChoice>().Single(c=>c.Value=="OPUS");
            var image=controls.OfType<ComboBox>().Single(c=>c.Name=="ImageOutputFormat");image.SelectedItem=image.Items.OfType<UiChoice>().Single(c=>c.Value=="WEBP");
            var video=controls.OfType<ComboBox>().Single(c=>c.Name=="VideoOutputFormat");video.SelectedItem=video.Items.OfType<UiChoice>().Single(c=>c.Value=="MP4");
            Assert.Contains(controls.OfType<TextBlock>(),c=>c.Text==text.Format("ExtractionSelectionScope",2));
            controls.OfType<Button>().Single(c=>c.Content as string==text["Start"]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var choice=await result;Assert.True(choice.Options.Recursive);Assert.True(choice.Options.DiscardChildArchives);Assert.Equal("WEBP",choice.Options.ImageFormat);Assert.Equal("OPUS",choice.Options.AudioFormat);Assert.Equal("MP4",choice.Options.VideoFormat);Assert.True(choice.Options.DiscardOriginalMedia);
            Assert.True(choice.Options.ConvertScripts);Assert.Null(choice.Options.ScriptFormat);
        }
        finally {owner.Close();}
    }
    [AvaloniaFact]
    public async Task BatchConversionAcceptsScriptsWithOtherFormatsDisabled()
    {
        var owner = new AppWindow();
        owner.Show();
        var text = new DesktopText("en-US");
        try
        {
            var result = Dialogs.Conversion(owner, text, new[] {
                new ResourceFormatInfo("PNG", "PNG", "image", "PNG", new[] { "png" }, true, null, null)
            }, Path.GetTempPath(), 1, offerScripts: true);
            var dialog = Assert.Single(owner.DesktopHost.OwnedWindows);
            var controls = dialog.GetVisualDescendants().ToArray();
            Assert.Equal("EXPORT",Assert.IsType<UiChoice>(controls.OfType<ComboBox>().Single(c=>c.Name=="ScriptOutputFormat").SelectedItem).Value);
            foreach (var selector in controls.OfType<ComboBox>().Where(c =>
                c.Name is "ImageOutputFormat" or "AudioOutputFormat" or "VideoOutputFormat"))
                selector.SelectedIndex = 0;
            var scripts=controls.OfType<ComboBox>().Single(c=>c.Name=="ScriptOutputFormat");
            var panel=controls.OfType<MediaConversionPanel>().Single();
            scripts.SelectedIndex=0;Assert.False(panel.ConvertScripts);Assert.Null(panel.ScriptFormat);Assert.False(panel.HasConversion);
            scripts.SelectedIndex=1;Assert.True(panel.ConvertScripts);Assert.Null(panel.ScriptFormat);
            controls.OfType<Button>().Single(c => c.Content as string == text["Start"])
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var choice = await result;
            Assert.True(choice.ConvertScripts);
            Assert.Null(choice.FormatId);
        }
        finally { owner.Close(); }
    }

    [AvaloniaFact]
    public async Task BatchConversionReportsSkippedTypesAndWritesTheSelectedWebp()
    {
        string root=Path.Combine(Path.GetTempPath(),"garbro-batch-ui-"+Guid.NewGuid()),input=Path.Combine(root,"input"),output=Path.Combine(root,"out");Directory.CreateDirectory(input);
        var store=new SettingsStore(Path.Combine(root,"settings.json"));store.Save(new AppSettings {Language="en-US",OutputDirectory=output});
        var window=new MainWindow(store);window.Show();var text=new DesktopText("en-US");
        try
        {
            File.Copy(Path.Combine(AppContext.BaseDirectory,"Fixtures","colors-rgba.png"),Path.Combine(input,"image.png"));File.WriteAllText(Path.Combine(input,"note.txt"),"keep this source");
            await window.LoadArchiveAsync(input);var files=await VisibleFiles(window,2);
            SelectionCommand(window).Execute(null);Assert.Equal(2,files.SelectedItems.Count);
            var menu=window.GetVisualDescendants().OfType<Button>().Single(c=>c.Name=="MenuFile").ContextMenu;
            menu.Items.OfType<MenuItem>().Single(c=>c.Header as string==text["Convert"]).Command.Execute(null);
            for(int i=0;i<100 && !window.DesktopHost.OwnedWindows.Any();i++)await Task.Delay(100);
            var dialog=Assert.Single(window.DesktopHost.OwnedWindows);var controls=dialog.GetVisualDescendants().ToArray();
            var image=controls.OfType<ComboBox>().Single(c=>c.Name=="ImageOutputFormat");image.SelectedItem=image.Items.OfType<UiChoice>().Single(c=>c.Label==text["WebpLossless"]);
            foreach(var name in new[]{"AudioOutputFormat","VideoOutputFormat"})
            {var selector=controls.OfType<ComboBox>().Single(c=>c.Name==name);selector.SelectedItem=selector.Items.OfType<UiChoice>().Single(c=>c.Value=="");}
            Assert.Contains(controls.OfType<TextBlock>(),c=>c.Text==text.Format("ConversionSelectionScope",2));
            controls.OfType<Button>().Single(c=>c.Content as string==text["Start"]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            for(int i=0;i<150;i++)
            {
                if(window.GetVisualDescendants().OfType<TextBlock>().Any(c=>c.Text==text.Format("ConversionCompleted",1,1,0)))break;
                await Task.Delay(100);
            }
            Assert.True(File.Exists(Path.Combine(output,"image.webp")));Assert.False(File.Exists(Path.Combine(output,"note.txt")));
            Assert.True(File.Exists(Path.Combine(input,"image.png")));Assert.Equal("keep this source",File.ReadAllText(Path.Combine(input,"note.txt")));
            Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(),c=>c.Text==text.Format("ConversionCompleted",1,1,0));
        }
        finally {window.Close();Directory.Delete(root,true);}
    }
    static System.Windows.Input.ICommand SelectionCommand(MainWindow window) =>
        window.GetVisualDescendants().OfType<Button>().Single(c=>c.Name=="MenuSelection").ContextMenu.Items.OfType<MenuItem>()
            .Single(c=>c.Header as string==UiPlatform.CurrentText["SelectAll"]).Command;

    static async Task<ListBox> VisibleFiles(MainWindow window,int count)
    {
        var files=window.GetVisualDescendants().OfType<ListBox>().Single(c=>c.Name=="Files");
        for(int i=0;i<200 && files.ItemCount!=count;i++)await Task.Delay(25,TestContext.Current.CancellationToken);
        await Dispatcher.UIThread.InvokeAsync(()=>window.UpdateLayout(),DispatcherPriority.Background);
        Assert.Equal(count,files.ItemCount);Assert.Equal(count>0,files.IsEnabled);
        return files;
    }
    static async Task<Window> WaitForOperationDialog(MainWindow window)
    {
        for (int i = 0; i < 400 && !window.DesktopHost.OwnedWindows.Any(); i++)
            await Task.Delay(25, TestContext.Current.CancellationToken);
        return Assert.Single(window.DesktopHost.OwnedWindows);
    }

    [AvaloniaFact]
    public async Task TrashUsesTheFilesThatWereSelectedBeforeConfirmation()
    {
        string root = Directory.CreateTempSubdirectory("garbro-trash-selection-").FullName;
        string input = Path.Combine(root, "input");
        Directory.CreateDirectory(Path.Combine(input, "folder"));
        foreach (string name in new[] { "one.txt", "two.txt" }) File.WriteAllText(Path.Combine(input, name), name);
        var store = new SettingsStore(Path.Combine(root, "settings.json"));
        store.Save(new AppSettings { Language = "en-US" });
        var window = new MainWindow(store);
        var previousTrash = UiPlatform.Trash;
        var previousCanTrash = UiPlatform.CanTrash;
        UiPlatform.CanTrash = () => true;
        UiPlatform.Trash = name => { File.Move(name, Path.Combine(root, Path.GetFileName(name))); return Task.CompletedTask; };
        window.Show();
        try
        {
            await window.LoadArchiveAsync(input);
            var files = await VisibleFiles(window, 3);
            var text = new DesktopText("en-US");
            var trash = files.ContextMenu.Items.OfType<MenuItem>().Single(i => i.Header as string == text["Trash"]);
            Assert.False(trash.Command.CanExecute(null));
            files.SelectedItem = files.Items.OfType<BrowserEntry>().Single(e => e.IsDirectory);
            Assert.False(trash.Command.CanExecute(null));
            files.SelectedItems.Add(files.Items.OfType<BrowserEntry>().Single(e => e.Name == "one.txt"));
            Assert.True(trash.Command.CanExecute(null));
            trash.Command.Execute(null);
            var dialog = await WaitForOperationDialog(window);
            Assert.Contains(dialog.GetVisualDescendants().OfType<TextBlock>(), c => c.Text == text.Format("TrashConfirm", 1));
            files.SelectedItem = files.Items.OfType<BrowserEntry>().Single(e => e.Name == "two.txt");
            dialog.GetVisualDescendants().OfType<Button>().Single(b => b.Content as string == text["Confirm"])
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await VisibleFiles(window, 2);
            Assert.True(File.Exists(Path.Combine(root, "one.txt")));
            Assert.True(File.Exists(Path.Combine(input, "two.txt")));
            Assert.True(Directory.Exists(Path.Combine(input, "folder")));
        }
        finally
        {
            window.Close();
            UiPlatform.Trash = previousTrash;
            UiPlatform.CanTrash = previousCanTrash;
            Directory.Delete(root, true);
        }
    }

    [AvaloniaFact]
    public async Task SelectAllIsBoundedAndUnavailableForEmptyOrFilteredLists()
    {
        string root=Path.Combine(Path.GetTempPath(),"garbro-select-all-"+Guid.NewGuid());Directory.CreateDirectory(root);
        var window=new MainWindow(new SettingsStore(Path.Combine(root,"settings.json")));window.Show();
        try
        {
            var files=await VisibleFiles(window,0);Assert.False(SelectionCommand(window).CanExecute(null));
            SelectionCommand(window).Execute(null);Assert.Empty(files.SelectedItems);
            string input=Path.Combine(root,"input");Directory.CreateDirectory(input);
            await window.LoadArchiveAsync(input);await VisibleFiles(window,0);
            Assert.False(SelectionCommand(window).CanExecute(null));
            Assert.False(window.GetVisualDescendants().OfType<Button>().Single(c => c.Name == "ExtractAll").Command.CanExecute(null));
            foreach(string name in new[]{"one.txt","two.txt"})File.WriteAllText(Path.Combine(input,name),name);
            var view=window.GetVisualDescendants().OfType<Button>().Single(c=>c.Name=="MenuView").ContextMenu;
            view.Items.OfType<MenuItem>().Single(c=>c.Header as string==UiPlatform.CurrentText["Refresh"]).Command.Execute(null);
            await VisibleFiles(window,2);
            Assert.True(SelectionCommand(window).CanExecute(null));SelectionCommand(window).Execute(null);Assert.Equal(2,files.SelectedItems.Count);
            var search=window.GetVisualDescendants().OfType<TextBox>().Single(c=>c.Name=="Search");search.Text="no matching file";
            await VisibleFiles(window,0);Assert.False(SelectionCommand(window).CanExecute(null));
            window.RaiseEvent(new KeyEventArgs {RoutedEvent=InputElement.KeyDownEvent,Key=Key.A,KeyModifiers=KeyModifiers.Control});
            Assert.Empty(files.SelectedItems);Assert.True(search.IsEnabled);
            search.Text="";await VisibleFiles(window,2);SelectionCommand(window).Execute(null);Assert.Equal(2,files.SelectedItems.Count);
        }
        finally {window.Close();Directory.Delete(root,true);}
    }

}
