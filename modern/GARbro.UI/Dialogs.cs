using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using GARbro.Application;
using GARbro.Domain;

namespace GARbro.Desktop;

public sealed record ExtractionChoice(string Output, ResourceExtractionOptions Options, OverwritePolicy Overwrite);
public sealed record CreationChoice(string Output, string FormatId, string OptionsJson, OverwritePolicy Overwrite, ArchivePackingOptions PackingOptions = null);
public sealed record ConversionChoice(string Output, string FormatId, OverwritePolicy Overwrite, bool DiscardOriginalMedia, string AudioFormat = null, string VideoFormat = null, bool ConvertScripts = false, string ScriptFormat = null, bool AdjustImageOffset = false);

public static class Dialogs
{
    public static Control ResponsivePages(TabControl tabs)
    {
        if (!UiPlatform.IsMobile) return tabs;
        var pages = tabs.Items.OfType<TabItem>().Select((tab, index) => (Id: index.ToString(), Label: tab.Header?.ToString() ?? "", Page: tab.Content as Control, Selected: ReferenceEquals(tab, tabs.SelectedItem))).ToArray();
        foreach (var tab in tabs.Items.OfType<TabItem>()) tab.Content = null;
        var selector = new ComboBox { ItemsSource = pages.Select(p => new UiChoice(p.Id, p.Label)).ToArray(), HorizontalAlignment = HorizontalAlignment.Stretch };
        var content = new ContentControl(); var root = new Grid { RowDefinitions = new("Auto,*"), RowSpacing = 12 };
        root.Children.Add(selector); Grid.SetRow(content, 1); root.Children.Add(content);
        selector.SelectionChanged += (_, _) => content.Content = pages.First(p => p.Id == ((UiChoice)selector.SelectedItem).Value).Page;
        selector.SelectedItem = selector.Items.OfType<UiChoice>().First(c => c.Value == (pages.FirstOrDefault(p => p.Selected).Id ?? pages[0].Id));
        return root;
    }
    public static AppWindow Window(DesktopText text, string title, double width = 620, double height = 500)
    {
        var window = new AppWindow { Title = text[title], Width = width, Height = height, WindowStartupLocation = WindowStartupLocation.CenterOwner, MinWidth = 400, MinHeight = 220 };
        WaylandTextInput.Attach(window); return window;
    }
    public static TextBlock Label(DesktopText text, string key) => new() { Text = text[key], TextWrapping = Avalonia.Media.TextWrapping.Wrap };
    public static Button Button(DesktopText text, string key, Action clicked)
    {
        var b = new Button { Content = text[key] };
        if (key is "Save" or "Start" or "Create" or "Confirm") b.Classes.Add("primary");
        if (key is "Cancel" or "Close") b.IsCancel = true;
        if (key == "Confirm") b.IsDefault = true;
        b.Click += (_, _) => clicked();
        return b;
    }
    public static StackPanel Panel() => new() { Margin = new Avalonia.Thickness(18), Spacing = 10 };
    public static Control Frame(AppWindow window, StackPanel body, params Button[] buttons)
    {
        var root = new DockPanel(); var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Avalonia.Thickness(18) };
        foreach (var button in buttons) bar.Children.Add(button); DockPanel.SetDock(bar, Dock.Bottom); root.Children.Add(bar);
        root.Children.Add(new ScrollViewer { Content = body, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled }); return root;
    }
    public static async Task<string> Input(AppWindow owner, DesktopText text, string title, string initial)
    {
        var window = Window(text, title, 520, 240); var body = Panel(); var input = new TextBox { Text = initial }; body.Children.Add(input);
        input.KeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; window.Close(input.Text); } };
        window.Opened += (_, _) => { input.Focus(); input.SelectAll(); };
        window.Content = Frame(window, body, Button(text, "Save", () => window.Close(input.Text)), Button(text, "Cancel", () => window.Close()));
        return await window.ShowDialog<string>(owner);
    }
    public static async Task<bool> Confirm(AppWindow owner, DesktopText text, string question)
    {
        var window = Window(text, "Confirm", 520, 240); var body = Panel(); body.Children.Add(new TextBlock { Text = question, TextWrapping = Avalonia.Media.TextWrapping.Wrap });
        window.Content = Frame(window, body, Button(text, "Confirm", () => window.Close(true)), Button(text, "Cancel", () => window.Close(false)));
        return await window.ShowDialog<bool>(owner);
    }
    public static async Task<string> Parameters(AppWindow owner, DesktopText text, string json, string notice, string[] schemes = null)
    {
        var window = Window(text, "MissingOptions"); var body = Panel(); body.Children.Add(new TextBlock { Text = text.ErrorMessage(notice), TextWrapping = Avalonia.Media.TextWrapping.Wrap });
        var form = new ParameterForm(text, json, schemes); body.Children.Add(form); var error = new TextBlock { TextWrapping = Avalonia.Media.TextWrapping.Wrap, Classes = { "error" } }; body.Children.Add(error);
        window.Content = Frame(window, body, Button(text, "Save", () => { try { window.Close(form.Value()); } catch (Exception e) { error.Text = text["Error"] + ": " + text.ErrorMessage(e.Message); } }), Button(text, "Cancel", () => window.Close()));
        return await window.ShowDialog<string>(owner);
    }
    internal static Task<UiChoice> SelectScheme(AppWindow owner, DesktopText text, string[] schemes, string selected)
    {
        var window = Window(text, "Scheme", 570, 420);
        var body = Panel();
        var picker = new SchemePicker(text, schemes, selected);
        body.Children.Add(picker);
        var apply = Button(text, "Confirm", () => window.Close(picker.Choice));
        apply.IsEnabled = picker.Choice != null;
        picker.List.SelectionChanged += (_, _) => apply.IsEnabled = picker.Choice != null;
        picker.List.DoubleTapped += (_, _) => { if (picker.Choice != null) window.Close(picker.Choice); };
        window.Opened += (_, _) => picker.Search.Focus();
        window.Content = Frame(window, body, apply, Button(text, "Cancel", () => window.Close()));
        return window.ShowDialog<UiChoice>(owner);
    }
    internal static Task<ResourceFormatInfo> InputFormat(AppWindow owner, DesktopText text, ResourceFormatInfo[] catalog, string filename)
    {
        var window = Window(text, "OpenWithFormat", 650, 515);
        var body = Panel();
        body.Children.Add(new TextBlock { Text = filename, TextWrapping = Avalonia.Media.TextWrapping.Wrap });
        var groups = new[] { new UiChoice("archive", text["Archives"]), new UiChoice("image", text["Images"]) };
        var category = new ComboBox { Name = "InputFormatKind", ItemsSource = groups, DisplayMemberBinding = new Binding(nameof(UiChoice.Label)), SelectedIndex = 0 };
        var search = new TextBox { Name = "InputFormatSearch", PlaceholderText = text["Search"] };
        var list = new ListBox { Name = "InputFormatList", Height = 240 };
        void Accept() { if (list.SelectedItem is UiChoice selected) window.Close(catalog.First(f => f.Id == selected.Value)); }
        var apply = Button(text, "Confirm", Accept);
        void Refresh()
        {
            string type = ((UiChoice)category.SelectedItem).Value;
            var matches = catalog.Where(f => f.Type == type)
                .Select(f => new UiChoice(f.Id, f.Tag + " · " + f.Description + " · " + string.Join(", ", f.Extensions)))
                .Where(f => f.Label.Contains(search.Text ?? "", StringComparison.OrdinalIgnoreCase)).ToArray();
            list.ItemsSource = matches;
            if (matches.Length == 1) list.SelectedItem = matches[0];
            apply.IsEnabled = list.SelectedItem != null;
        }
        list.DisplayMemberBinding = new Binding(nameof(UiChoice.Label));
        list.SelectionChanged += (_, _) => apply.IsEnabled = list.SelectedItem != null;
        list.DoubleTapped += (_, _) => Accept();
        category.SelectionChanged += (_, _) => Refresh();
        search.TextChanged += (_, _) => Refresh();
        window.Opened += (_, _) => search.Focus();
        body.Children.Add(category); body.Children.Add(search); body.Children.Add(list);
        Refresh();
        window.Content = Frame(window, body, apply, Button(text, "Cancel", () => window.Close()));
        return window.ShowDialog<ResourceFormatInfo>(owner);
    }

    internal static Task<long?> JumpToOffset(AppWindow owner, DesktopText text, long current)
    {
        var window = Window(text, "JumpToOffset", 440, 245);
        var body = Panel();
        var input = new TextBox { Name = "HexOffset", Text = current.ToString("X", CultureInfo.InvariantCulture) };
        var error = new TextBlock { TextWrapping = Avalonia.Media.TextWrapping.Wrap, Classes = { "error" } };
        void Jump()
        {
            if (PreviewOffset.ParseHex(input.Text) is long offset) window.Close(offset);
            else error.Text = text["InvalidHexOffset"];
        }
        input.KeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; Jump(); } };
        window.Opened += (_, _) => { input.Focus(); input.SelectAll(); };
        body.Children.Add(Label(text, "HexOffsetHint")); body.Children.Add(input); body.Children.Add(error);
        window.Content = Frame(window, body, Button(text, "Confirm", Jump), Button(text, "Cancel", () => window.Close()));
        return window.ShowDialog<long?>(owner);
    }
    static StackPanel Output(AppWindow owner, DesktopText text, string initial, out TextBox path)
    {
        var row = new StackPanel { Spacing = 6 }; row.Children.Add(Label(text, "Output"));
        var input = PathBox(initial); input.Name = "OutputDirectoryPath"; path = input;
        var browse = new Button { Content = text["Browse"] }; browse.Click += async (_, _) =>
        { var selected = await UiPlatform.Storage.PickOutputAsync(true); if (selected != null) SetPath(input, selected.LocalPath); };
        row.Children.Add(PathRow(input,browse));return row;
    }
    internal static Control PathRow(TextBox input,Button browse)
    {
        var row=new Grid {ColumnDefinitions=new("*,Auto"),ColumnSpacing=10};
        input.HorizontalAlignment=HorizontalAlignment.Stretch;browse.VerticalAlignment=VerticalAlignment.Center;
        row.Children.Add(input);Grid.SetColumn(browse,1);row.Children.Add(browse);return row;
    }
    public static TextBox PathBox(string path)
    {
        var box = new TextBox { IsReadOnly = UiPlatform.IsMobile }; SetPath(box, path); return box;
    }
    public static void SetPath(TextBox box, string path)
    {
        box.Tag = UiPlatform.IsMobile ? path : null;
        box.Text = UiPlatform.IsMobile && !string.IsNullOrEmpty(path) ? UiPlatform.Storage.DisplayPath(path) : path;
    }
    public static string PathValue(TextBox box) => box.Tag as string ?? box.Text;
    static ComboBox Overwrite(DesktopText text, int initial = 0) => new() { ItemsSource = new[] { text["Fail"], text["Skip"], text["Replace"] }, SelectedIndex = Math.Clamp(initial, 0, 2) };
    public static async Task<ExtractionChoice> Extraction(AppWindow owner,DesktopText text,string initial,bool selectedOnly,int selectedCount,ResourceFormatInfo[] images=null,AppSettings preferences=null)
    {
        var window=Window(text,selectedOnly?"ExtractSelected":"ExtractAll",880,680);var body=Panel();
        body.Children.Add(new TextBlock {Text=selectedOnly?text.Format("ExtractionSelectionScope",selectedCount):text["ExtractionAllScope"],TextWrapping=Avalonia.Media.TextWrapping.Wrap,Classes={"muted"}});
        body.Children.Add(Output(owner,text,initial,out var path));
        var policy=new Grid {ColumnDefinitions=new("Auto,*"),ColumnSpacing=12};var policyLabel=Label(text,"Overwrite");policyLabel.VerticalAlignment=VerticalAlignment.Center;policy.Children.Add(policyLabel);
        var overwrite=Overwrite(text, preferences?.LastOverwritePolicy ?? 0);Grid.SetColumn(overwrite,1);policy.Children.Add(overwrite);body.Children.Add(policy);
        var recursion=new Grid {ColumnDefinitions=new("*,Auto,130"),ColumnSpacing=10};body.Children.Add(recursion);
        bool initRecursive = preferences?.LastRecursiveExtraction == true;
        var recurse=new CheckBox {Name="RecursiveExtraction",Content=new TextBlock {Text=text["Recursive"],TextWrapping=Avalonia.Media.TextWrapping.Wrap},IsChecked=initRecursive};recursion.Children.Add(recurse);
        var depthLabel=Label(text,"MaxDepth");depthLabel.VerticalAlignment=VerticalAlignment.Center;Grid.SetColumn(depthLabel,1);recursion.Children.Add(depthLabel);
        var depth=new NumericUpDown {Name="ExtractionDepth",Minimum=0,Maximum=64,Value=8,IsEnabled=initRecursive};Grid.SetColumn(depth,2);recursion.Children.Add(depth);
        var discardArchives=new CheckBox {Name="DiscardChildArchives",Content=new TextBlock {Text=text["DiscardChildArchives"],TextWrapping=Avalonia.Media.TextWrapping.Wrap},IsChecked=false,IsEnabled=initRecursive,IsVisible=initRecursive};body.Children.Add(discardArchives);
        recurse.IsCheckedChanged+=(_,_)=>{discardArchives.IsVisible=depth.IsEnabled=discardArchives.IsEnabled=recurse.IsChecked==true;};
        var advanced=Panel();advanced.Margin=new Avalonia.Thickness(0,8,0,0);
        var types=new[]{("Images","image"),("Audio","audio"),("Video","video"),("Scripts","script"),("Archives","archive"),("Other","")};
        var checks=new List<CheckBox>();var row=new WrapPanel();
        foreach(var type in types){var check=new CheckBox {Content=text[type.Item1],IsChecked=true,Margin=new Avalonia.Thickness(0,0,14,0)};checks.Add(check);row.Children.Add(check);}advanced.Children.Add(row);
        body.Children.Add(Label(text,"MediaConversion"));
        var conversion=new MediaConversionPanel(text,images,offerScripts:true,offerImageOffset:true,
            initialImage:preferences?.LastImageOutputFormat,initialAudio:preferences?.LastAudioOutputFormat,initialVideo:preferences?.LastVideoOutputFormat);
        body.Children.Add(conversion);
        var discardMedia=new CheckBox {Name="DiscardOriginalMedia",Content=Label(text,"DiscardConvertedOriginals"),IsChecked=false,IsEnabled=conversion.HasConversion};
        conversion.Changed+=()=>discardMedia.IsEnabled=conversion.HasConversion;body.Children.Add(discardMedia);
        body.Children.Add(new TextBlock {Text=text["SourceMediaPreserved"],TextWrapping=Avalonia.Media.TextWrapping.Wrap,Classes={"muted"}});
        body.Children.Add(new Expander {Header=text["ResourceTypes"],Content=advanced,HorizontalAlignment=HorizontalAlignment.Stretch});var error=new TextBlock {TextWrapping=Avalonia.Media.TextWrapping.Wrap,Classes={"error"}};body.Children.Add(error);
        window.Content=Frame(window,body,Button(text,"Start",()=>
        {
            try
            {
                if(string.IsNullOrWhiteSpace(PathValue(path)) || !Path.IsPathFullyQualified(PathValue(path)))throw new ArgumentException(text["SelectOutput"]);
                string[] selected=types.Where((type,i)=>checks[i].IsChecked==true).Select(type=>type.Item2).ToArray();
                if(selected.Length==0)throw new ArgumentException(text["SelectResourceTypes"]);
                window.Close(new ExtractionChoice(Path.GetFullPath(PathValue(path)),new(Recursive:recurse.IsChecked==true,MaxDepth:(int)(depth.Value??8),Types:selected,
                    ImageFormat:conversion.ImageFormat,AdjustImageOffset:conversion.AdjustImageOffset,AudioFormat:conversion.AudioFormat,VideoFormat:conversion.VideoFormat,
                    DiscardChildArchives:recurse.IsChecked==true && discardArchives.IsChecked==true,DiscardOriginalMedia:conversion.HasConversion && discardMedia.IsChecked==true,
                    ConvertScripts:conversion.ConvertScripts,ScriptFormat:conversion.ScriptFormat),(OverwritePolicy)overwrite.SelectedIndex));
            }
            catch(Exception e){error.Text=text["Error"]+": "+text.ErrorMessage(e.Message);}
        }),Button(text,"Cancel",()=>window.Close()));
        return await window.ShowDialog<ExtractionChoice>(owner);
    }
    public static Task ExtractionErrors(AppWindow owner,DesktopText text,string[] failures)
    {
        var window=Window(text,"TaskErrors",700,480);var body=Panel();body.Children.Add(Label(text,"TaskErrorsHint"));
        string Detail(string value){string translated=text.ErrorMessage(value);if(translated!=value)return translated;int separator=value.IndexOf(": ",StringComparison.Ordinal);return separator<0?translated:value[..(separator+2)]+text.ErrorMessage(value[(separator+2)..]);}
        body.Children.Add(new TextBox {Text=string.Join(Environment.NewLine+Environment.NewLine,failures.Select(Detail)),IsReadOnly=true,AcceptsReturn=true,TextWrapping=Avalonia.Media.TextWrapping.Wrap,MinHeight=220});
        window.Content=Frame(window,body,Button(text,"Close",()=>window.Close()));return window.ShowDialog(owner);
    }
    static ComboBox FormatPicker(ResourceFormatInfo[] formats) => new()
    {
        ItemsSource = formats,
        SelectedIndex = 0,
        HorizontalAlignment = HorizontalAlignment.Stretch,
        ItemTemplate = new Avalonia.Controls.Templates.FuncDataTemplate<ResourceFormatInfo>((f, _) =>
        {
            if (f == null) return new TextBlock();
            string ext = f.Extensions is { Length: > 0 } ? " (" + string.Join(", ", f.Extensions.Select(e => "." + e)) + ")" : "";
            string desc = string.IsNullOrWhiteSpace(f.Description) ? "" : " · " + f.Description;
            return new TextBlock { Text = f.Tag + desc + ext, TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis };
        })
    };
    public static async Task<CreationChoice> Creation(AppWindow owner, DesktopText text, ResourceFormatInfo[] catalog, string source = null, int inputCount = 0, bool selectedOnly = false, string outputDirectory = null)
    {
        var window = Window(text, selectedOnly ? "PackSelected" : "PackAll", 940, 760); var body = Panel();
        var archives = catalog.Where(f => f.Type == "archive" && f.CanWrite).ToArray();
        var images = catalog.Where(f => f.Type == "image" && f.CanWrite).ToArray();
        if (source != null)
            body.Children.Add(new TextBlock { Text = text.Format(selectedOnly ? "PackingSelectedScope" : "PackingAllScope", inputCount) + "\n" + source, TextWrapping = Avalonia.Media.TextWrapping.Wrap, Classes = { "muted" } });
        body.Children.Add(Label(text, "Format")); var format = FormatPicker(archives);format.Name="ArchiveOutputFormat";body.Children.Add(format);
        string SuggestedName() => "archive." + (((ResourceFormatInfo)format.SelectedItem)?.Extensions.FirstOrDefault() ?? "bin");
        string suggestedPath = null;
        body.Children.Add(Label(text, "Filename")); var output = PathBox("");output.Name="ArchiveOutputPath";
        var browse = new Button { Content = text["Browse"] }; browse.Click += async (_, _) =>
        { var selected = await UiPlatform.Storage.PickOutputAsync(false, SuggestedName()); if (selected != null) SetPath(output, selected.LocalPath); }; body.Children.Add(PathRow(output,browse));
        var host = new ContentControl(); body.Children.Add(new Border { CornerRadius = new(12), ClipToBounds = true,
            Child = new Expander { Header = text["PackingParameters"], Content = host, HorizontalAlignment = HorizontalAlignment.Stretch, Classes = { "packingParameters" } } }); ParameterForm form = null;
        void Change()
        {
            var selected=format.SelectedItem as ResourceFormatInfo;
            bool hasOptions=!string.IsNullOrWhiteSpace(selected?.OptionsJson) && selected.OptionsJson.Trim()!="null";
            form=hasOptions?new(text,selected.OptionsJson,selected.Schemes):null;
            host.Content=form is null?Label(text,"NoCreationOptions"):form;
            if (!UiPlatform.IsMobile && !string.IsNullOrEmpty(outputDirectory) && (string.IsNullOrEmpty(PathValue(output)) || PathValue(output) == suggestedPath))
            {
                suggestedPath = Path.Combine(outputDirectory, SuggestedName());
                SetPath(output, suggestedPath);
            }
        }
        format.SelectionChanged += (_, _) => Change(); Change();
        var media = new MediaConversionPanel(text, images, offerScripts: true); body.Children.Add(media);
        var discard = new CheckBox { Name = "PackingDiscardOriginalMedia", IsEnabled = false, Content = Label(text, "PackingDiscardOriginalMedia") };
        media.Changed += () => { discard.IsEnabled = media.HasConversion; if (!discard.IsEnabled) discard.IsChecked = false; };
        body.Children.Add(discard); body.Children.Add(new TextBlock { Text = text["PackingConversionHint"], TextWrapping = Avalonia.Media.TextWrapping.Wrap, Classes = { "muted" } });
        body.Children.Add(Label(text, "Overwrite")); var overwrite = Overwrite(text); body.Children.Add(overwrite); var error = new TextBlock { TextWrapping = Avalonia.Media.TextWrapping.Wrap, Classes = { "error" } }; body.Children.Add(error);
        window.Content = Frame(window, body, Button(text, "Create", () =>
        {
            try
            {
                if (!Path.IsPathFullyQualified(PathValue(output) ?? "")) throw new ArgumentException(text["Filename"]);
                var packing = new ArchivePackingOptions(media.ImageFormat, media.AudioFormat, media.VideoFormat,
                    discard.IsChecked == true, media.ConvertScripts, media.ScriptFormat);
                window.Close(new CreationChoice(PathValue(output), ((ResourceFormatInfo)format.SelectedItem).Id, form?.Value(), (OverwritePolicy)overwrite.SelectedIndex, packing));
            }
            catch (Exception e) { error.Text = text["Error"] + ": " + text.ErrorMessage(e.Message); }
        }), Button(text, "Cancel", () => window.Close()));
        return await window.ShowDialog<CreationChoice>(owner);
    }
    public static async Task<ConversionChoice> Conversion(AppWindow owner,DesktopText text,ResourceFormatInfo[] formats,string initial,int selectedCount=0,bool offerScripts=false,AppSettings preferences=null)
    {
        var window=Window(text,"Convert",offerScripts?900:760,offerScripts?600:560);var body=Panel();
        if(selectedCount>0)body.Children.Add(new TextBlock {Text=text.Format("ConversionSelectionScope",selectedCount),TextWrapping=Avalonia.Media.TextWrapping.Wrap,Classes={"muted"}});
        body.Children.Add(Output(owner,text,initial,out var path));
        var conversion=new MediaConversionPanel(text,formats,true,offerScripts,offerImageOffset:true,
            initialImage:preferences?.LastImageOutputFormat,initialAudio:preferences?.LastAudioOutputFormat,initialVideo:preferences?.LastVideoOutputFormat);
        body.Children.Add(conversion);
        var discard=new CheckBox {Content=new TextBlock {Text=text[offerScripts?"DiscardOriginalCopies":"DiscardOriginalMedia"],TextWrapping=Avalonia.Media.TextWrapping.Wrap},IsChecked=true};body.Children.Add(discard);
        conversion.Changed+=()=>discard.IsEnabled=conversion.HasConversion;
        body.Children.Add(new TextBlock {Text=text["SourceMediaPreserved"],TextWrapping=Avalonia.Media.TextWrapping.Wrap,Classes={"muted"}});
        body.Children.Add(Label(text,"Overwrite"));var overwrite=Overwrite(text, preferences?.LastOverwritePolicy ?? 0);body.Children.Add(overwrite);var error=new TextBlock {TextWrapping=Avalonia.Media.TextWrapping.Wrap,Classes={"error"}};body.Children.Add(error);
        window.Content=Frame(window,body,Button(text,"Start",()=>
        {
            if(!Path.IsPathFullyQualified(PathValue(path)??"")){error.Text=text["SelectOutput"];return;}
            if(!conversion.HasConversion){error.Text=text["SelectConversionFormat"];return;}
            window.Close(new ConversionChoice(PathValue(path),conversion.ImageFormat,(OverwritePolicy)overwrite.SelectedIndex,discard.IsChecked==true,
                conversion.AudioFormat,conversion.VideoFormat,conversion.ConvertScripts,conversion.ScriptFormat,conversion.AdjustImageOffset));
        }),Button(text,"Cancel",()=>window.Close()));
        return await window.ShowDialog<ConversionChoice>(owner);
    }
}

/// <summary>Typed primitive options with a JSON editor for nested cipher/scheme objects.</summary>
public sealed class ParameterForm : StackPanel
{
    readonly JsonObject data;
    readonly List<Action> apply = new();
    public ParameterForm(DesktopText text, string json, string[] schemes = null)
    {
        Spacing = 8;
        data = JsonNode.Parse(string.IsNullOrWhiteSpace(json) || json == "null" ? "{}" : json) as JsonObject ?? new();
        if (schemes is { Length: > 0 })
        {
            string initial = (data["$scheme"] ?? data["Scheme"]) is JsonValue value && value.TryGetValue<string>(out var found) ? found : null;
            data.Remove("$scheme"); data.Remove("Scheme");
            Children.Add(Dialogs.Label(text, "Scheme"));
            var picker = new SchemePicker(text, schemes, initial);
            Children.Add(picker);
            apply.Add(() =>
            {
                if (picker.Choice == null) throw new ArgumentException(text["SelectGameScheme"]);
                if (picker.Choice.Value.Length == 0) data.Remove("$scheme");
                else data["$scheme"] = picker.Choice.Value;
            });
        }
        if (data.Count > 0 || schemes is not { Length: > 0 }) Children.Add(Dialogs.Label(text, "Options"));
        foreach (var property in data.ToArray())
        {
            string name = property.Key; var value = property.Value;
            if (value is JsonValue scalar && scalar.TryGetValue<bool>(out var boolean))
            {
                var check = new CheckBox { Content = text.ParameterName(name), IsChecked = boolean }; Children.Add(check); apply.Add(() => data[name] = check.IsChecked == true);
            }
            else
            {
                Children.Add(new TextBlock { Text = text.ParameterName(name) });
                bool complex = value is JsonObject or JsonArray;
                bool password = name.Contains("Password", StringComparison.OrdinalIgnoreCase) || name.Contains("PassPhrase", StringComparison.OrdinalIgnoreCase) || name.Contains("Secret", StringComparison.OrdinalIgnoreCase);
                bool isString = value is JsonValue primitive && primitive.TryGetValue<string>(out _) || value == null && password;
                var box = new TextBox { Text = value == null ? isString ? "" : "null" : isString ? value.GetValue<string>() : value.ToJsonString(), AcceptsReturn = complex, MinHeight = complex ? 70 : 0 };
                if (name.Contains("Password", StringComparison.OrdinalIgnoreCase) || name.Contains("Secret", StringComparison.OrdinalIgnoreCase)) box.PasswordChar = '●';
                Children.Add(box);
                apply.Add(() => data[name] = isString ? JsonValue.Create(box.Text ?? "") : JsonNode.Parse(box.Text ?? "null"));
            }
        }
        if (data.Count == 0 && schemes is not { Length: > 0 })
        {
            var box = new TextBox { Text = "{}", AcceptsReturn = true, MinHeight = 100 }; Children.Add(box);
            apply.Add(() => { var parsed = JsonNode.Parse(box.Text) as JsonObject ?? throw new ArgumentException("Expected a JSON object."); data.Clear(); foreach (var p in parsed) data[p.Key] = p.Value?.DeepClone(); });
        }
    }
    public string Value()
    {
        foreach (var action in apply) action();
        string json = data.ToJsonString();
        using var document = JsonDocument.Parse(json);
        if (json.Contains("\"$type\"", StringComparison.Ordinal) || json.Contains("\"$ref\"", StringComparison.Ordinal)) throw new ArgumentException("Type metadata is not allowed.");
        return json;
    }
}
