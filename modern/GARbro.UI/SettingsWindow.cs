using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Platform.Storage;
using GARbro.Application;
using GARbro.Domain;

namespace GARbro.Desktop;

public sealed class SettingsWindow : AppWindow
{
    public SettingsWindow(AppSettings settings, DesktopText text, ResourceFormatInfo[] formats, string section = "General")
    {
        Title = text["Settings"]; Width = 820; Height = 720; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        WaylandTextInput.Attach(this);
        var working = JsonSerializer.Deserialize<AppSettings>(JsonSerializer.Serialize(settings));
        working.SessionFormatSettings = new(settings.SessionFormatSettings);
        var invalidFields = new Dictionary<string, string>();
        bool saved = false;
        var tabs = new TabControl();
        var general = new StackPanel { Spacing = 10, Margin = new Avalonia.Thickness(10) };
        var appearance = new StackPanel { Spacing = 10, Margin = new Avalonia.Thickness(10) };
        ComboBox Choice(string key, string[] values, string selected)
        {
            var panel = key == "Theme" ? appearance : general;
            panel.Children.Add(Dialogs.Label(text, key));
            var choices = values.Select(value => new UiChoice(value, value switch { "auto" => text["Auto"], "system" => text["System"], "light" => text["Light"], "dark" => text["Dark"], "en-US" => text["English"], "zh-CN" => text["Chinese"], "ru-RU" => text["Russian"], "ja-JP" => text["Japanese"], _ => value })).ToArray();
            var combo = new ComboBox { Name = key, ItemsSource = choices, SelectedItem = choices.FirstOrDefault(c => c.Value == selected) };
            panel.Children.Add(combo); return combo;
        }
        var language = Choice("Language", new[] { "auto", "en-US", "zh-CN", "ru-RU", "ja-JP" }, working.Language);
        var theme = Choice("Theme", new[] { "system", "light", "dark" }, working.Theme);
        appearance.Children.Add(Dialogs.Label(text, "Color")); var color = new TextBox { Text = working.SeedColor, Name = "SeedColor" }; appearance.Children.Add(color);
        var dynamic = new CheckBox { Content = text["DynamicColors"], IsChecked = working.DynamicColors, IsEnabled = UiPlatform.DynamicColor != null };
        void PreviewAppearance()
        {
            string seed = color.Text?.Trim() ?? "";
            if (!System.Text.RegularExpressions.Regex.IsMatch(seed, "^#[0-9a-fA-F]{6}$")) return;
            MaterialTheme.Apply(new AppSettings
            {
                Theme = (theme.SelectedItem as UiChoice)?.Value ?? working.Theme,
                SeedColor = seed,
                DynamicColors = dynamic.IsChecked == true
            });
        }
        theme.SelectionChanged += (_, _) => PreviewAppearance();
        color.TextChanged += (_, _) => PreviewAppearance();
        dynamic.IsCheckedChanged += (_, _) => PreviewAppearance();
        Closed += (_, _) => { if (!saved) MaterialTheme.Apply(settings); };
        var swatches = new WrapPanel { Margin = new Avalonia.Thickness(0, 4) };
        foreach (var swatch in new[] { ("Purple", "#6750A4"), ("Blue", "#3561A8"), ("Green", "#006C4C"), ("Rose", "#984061"), ("Amber", "#855400") })
        {
            var button = new Button { Width = 40, Height = 40, Margin = new Avalonia.Thickness(0, 0, 8, 0), Background = Avalonia.Media.Brush.Parse(swatch.Item2), CornerRadius = new Avalonia.CornerRadius(20) };
            ToolTip.SetTip(button, text[swatch.Item1]); Avalonia.Automation.AutomationProperties.SetName(button, text[swatch.Item1]);
            button.Click += (_, _) => { color.Text = swatch.Item2; dynamic.IsChecked = false; PreviewAppearance(); }; swatches.Children.Add(button);
        }
        appearance.Children.Add(swatches); appearance.Children.Add(dynamic);
        if (UiPlatform.IsMobile)
        {
            var access = new Button { Content = text["AllFilesAccess"] }; access.Click += (_, _) => UiPlatform.RequestAllFilesAccess?.Invoke(); general.Children.Add(access);
            var notification = new Button { Content = text["Notifications"] }; notification.Click += (_, _) => UiPlatform.RequestNotificationPermission?.Invoke(); general.Children.Add(notification);
            var cache = new Button { Content = text["ClearCache"] };
            cache.Click += async (_, _) =>
            {
                cache.IsEnabled = false;
                try { if (UiPlatform.ClearStorageCache != null) await UiPlatform.ClearStorageCache(); cache.Content = text["CacheCleared"]; }
                catch (Exception e) { cache.Content = text.ErrorMessage(e.Message); }
                finally { cache.IsEnabled = true; }
            };
            general.Children.Add(cache); general.Children.Add(new TextBlock { Text = text["CacheHint"], Classes = { "muted" }, TextWrapping = Avalonia.Media.TextWrapping.Wrap });
        }
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        general.Children.Add(Dialogs.Label(text, "DefaultOutput")); var output = Dialogs.PathBox(working.OutputDirectory);
        var browse = new Button { Content = text["Browse"] }; browse.Click += async (_, _) =>
        { var folder = await UiPlatform.Storage.PickOutputAsync(true); if (folder != null) Dialogs.SetPath(output, folder.LocalPath); };
        general.Children.Add(Dialogs.PathRow(output, browse));
        var limitsHeader = new TextBlock { Text = text["ResourceLimits"], Classes = { "sectionTitle" }, Margin = new Avalonia.Thickness(0, 8, 0, 0) };
        general.Children.Add(limitsHeader);
        var limitsGrid = new Grid { ColumnDefinitions = new("*,*"), ColumnSpacing = 12 };
        var timeBox = new StackPanel { Spacing = 6 }; timeBox.Children.Add(Dialogs.Label(text, "Time"));
        var time = new NumericUpDown { Minimum = 1, Maximum = 86400, Value = (decimal)working.TimeoutSeconds }; timeBox.Children.Add(time);
        var memoryBox = new StackPanel { Spacing = 6 }; memoryBox.Children.Add(Dialogs.Label(text, "Memory"));
        var memory = new NumericUpDown { Minimum = 64, Maximum = 1048576, Value = working.MemoryMiB }; memoryBox.Children.Add(memory);
        limitsGrid.Children.Add(timeBox); Grid.SetColumn(memoryBox, 1); limitsGrid.Children.Add(memoryBox);
        general.Children.Add(limitsGrid);
        var fit = new CheckBox { Content = text["FitImage"], IsChecked = working.FitImage }; var wrap = new CheckBox { Content = text["Wrap"], IsChecked = working.WrapText };
        appearance.Children.Add(fit); appearance.Children.Add(wrap);
        ScrollViewer Scroll(Control c) => new() { Content = c, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
        tabs.Items.Add(new TabItem { Name = "General", Header = text["General"], Content = Scroll(general) });
        tabs.Items.Add(new TabItem { Name = "Appearance", Header = text["Appearance"], Content = Scroll(appearance) });
        var configurableFormats = formats.Where(f => f.Settings.Length > 0).ToArray();
        var formatPanel = new Grid { ColumnDefinitions = new("210,*"), RowDefinitions = new("Auto,*"), ColumnSpacing = 14, RowSpacing = 8, Margin = new Avalonia.Thickness(10) };
        var formatSearch = new TextBox { Name = "FormatSearch", PlaceholderText = text["Search"] };
        var list = new ListBox { Name = "FormatList", ItemsSource = configurableFormats, DisplayMemberBinding = new Binding("Tag") };
        formatSearch.TextChanged += (_, _) =>
        {
            string query = formatSearch.Text?.Trim() ?? "";
            list.ItemsSource = string.IsNullOrEmpty(query)
                ? configurableFormats
                : configurableFormats.Where(f => (f.Tag + " " + f.Description + " " + string.Join(" ", f.Extensions)).Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();
        };
        Grid.SetRow(list, 1);
        var fields = new StackPanel { Spacing = 8 };
        fields.Children.Add(new TextBlock { Text = text["SelectFormatHint"], Classes = { "muted" }, TextWrapping = Avalonia.Media.TextWrapping.Wrap, Margin = new Avalonia.Thickness(0, 6, 0, 0) });
        var fieldsScroll = new ScrollViewer { Content = fields, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
        Grid.SetColumn(fieldsScroll, 1); Grid.SetRowSpan(fieldsScroll, 2);
        formatPanel.Children.Add(formatSearch); formatPanel.Children.Add(list); formatPanel.Children.Add(fieldsScroll);
        list.SelectionChanged += (_, _) =>
        {
            fields.Children.Clear();
            if (list.SelectedItem is not ResourceFormatInfo format)
            {
                fields.Children.Add(new TextBlock { Text = text["SelectFormatHint"], Classes = { "muted" }, TextWrapping = Avalonia.Media.TextWrapping.Wrap, Margin = new Avalonia.Thickness(0, 6, 0, 0) });
                return;
            }
            fields.Children.Add(new TextBlock { Text = format.Tag + (string.IsNullOrWhiteSpace(format.Description) ? "" : " · " + format.Description), FontWeight = Avalonia.Media.FontWeight.SemiBold, TextWrapping = Avalonia.Media.TextWrapping.Wrap, Margin = new Avalonia.Thickness(0, 0, 0, 4) });
            foreach (var setting in format.Settings)
            {
                string key = format.Id + "/" + setting.Name;
                bool secret = setting.Name.Contains("Password", StringComparison.OrdinalIgnoreCase) || setting.Name.Contains("Key", StringComparison.OrdinalIgnoreCase) || setting.Name.Contains("Secret", StringComparison.OrdinalIgnoreCase);
                var destination = secret ? working.SessionFormatSettings : working.FormatSettings;
                JsonElement value = destination.GetValueOrDefault(key, setting.Value);
                fields.Children.Add(new TextBlock { Text = text.ParameterName(setting.Name, setting.Label), TextWrapping = Avalonia.Media.TextWrapping.Wrap });
                if (setting.Kind == "bool")
                {
                    var check = new CheckBox { IsChecked = value.ValueKind == JsonValueKind.True }; fields.Children.Add(check);
                    check.IsCheckedChanged += (_, _) => destination[key] = JsonSerializer.SerializeToElement(check.IsChecked == true);
                }
                else if (setting.Kind == "encoding")
                {
                    var combo = new ComboBox { Name = "Setting" + setting.Name, ItemsSource = new[] { text["Defaults"], "932", "936", "65001", "54936", "950", "1200", "1201" },
                        SelectedItem = destination.ContainsKey(key) ? value.ToString() : text["Defaults"], IsEditable = true };
                    if (destination.ContainsKey(key) && combo.SelectedItem == null) combo.Text = value.ToString();
                    fields.Children.Add(combo);
                    void ApplyEncoding(string raw)
                    {
                        string trimmed = raw?.Trim() ?? "";
                        if (trimmed.Length == 0 || trimmed == text["Defaults"])
                        {
                            destination.Remove(key);
                            invalidFields.Remove(key);
                        }
                        else if (int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out int cp) && cp > 0)
                        {
                            try
                            {
                                _ = Encoding.GetEncoding(cp);
                                destination[key] = JsonSerializer.SerializeToElement(cp);
                                invalidFields.Remove(key);
                            }
                            catch (Exception e) when (e is ArgumentException or NotSupportedException)
                            { invalidFields[key] = text.ParameterName(setting.Name, setting.Label); }
                        }
                        else invalidFields[key] = text.ParameterName(setting.Name, setting.Label);
                    }
                    combo.SelectionChanged += (_, _) => { if (combo.SelectedItem != null) ApplyEncoding(combo.SelectedItem.ToString()); };
                    combo.PropertyChanged += (_, e) => { if (e.Property == ComboBox.TextProperty) ApplyEncoding(combo.Text); };
                }
                else
                {
                    var box = new TextBox { Name = "Setting" + setting.Name, Text = value.ValueKind == JsonValueKind.String ? value.GetString() : value.ToString() }; fields.Children.Add(box);
                    if (secret) box.PasswordChar = '●';
                    void UpdateValue()
                    {
                        try
                        {
                            destination[key] = FormatSettingValues.Parse(setting.Kind, box.Text);
                            invalidFields.Remove(key);
                        }
                        catch (Exception e) when (e is FormatException or OverflowException or ArgumentException)
                        { invalidFields[key] = text.ParameterName(setting.Name, setting.Label); }
                    }
                    box.TextChanged += (_, _) => UpdateValue();
                    // Validate existing values as well as edits. Visiting a format
                    // must never turn its integer default into a JSON string.
                    UpdateValue();
                }
            }
        };
        tabs.Items.Add(new TabItem { Name = "Formats", Header = text["Formats"], Content = formatPanel });
        var shortcuts = new ShortcutSettingsPanel(working, text);
        tabs.Items.Add(new TabItem { Name = "Shortcuts", Header = text["Shortcuts"], Content = shortcuts });
        foreach (var tab in tabs.Items.OfType<TabItem>()) { tab.FontSize = 14; tab.Padding = new Avalonia.Thickness(12, 8); }
        string targetSection = section == "Decoding" ? "General" : section;
        tabs.SelectedItem = tabs.Items.OfType<TabItem>().FirstOrDefault(t => t.Name == targetSection) ?? tabs.Items[0];
        var error = new TextBlock { Name = "SettingsError", Classes = { "error" }, TextWrapping = Avalonia.Media.TextWrapping.Wrap };
        var footer = new StackPanel { Spacing = 8, Margin = new Avalonia.Thickness(10, 8, 10, 4) };
        footer.Children.Add(error);
        var actions = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = 10, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right };
        actions.Children.Add(Dialogs.Button(text, "Save", () =>
        {
            try
            {
                if (invalidFields.Count > 0) { error.Text = text.Format("InvalidFormatValue", invalidFields.Values.First()); return; }
                if (shortcuts.ValidationError is string conflict) { error.Text = conflict; return; }
                working.SeedColor = color.Text; working.DynamicColors = dynamic.IsChecked == true;
                working.Language = (language.SelectedItem as UiChoice)?.Value ?? "auto"; working.Theme = (theme.SelectedItem as UiChoice)?.Value ?? "system";
                working.TimeoutSeconds = (double)(time.Value ?? 300); working.MemoryMiB = (long)(memory.Value ?? 1024);
                working.OutputDirectory = Dialogs.PathValue(output)?.Trim() ?? ""; working.FitImage = fit.IsChecked == true; working.WrapText = wrap.IsChecked == true; working.Validate();
                foreach (var property in typeof(AppSettings).GetProperties().Where(p => p.CanWrite)) property.SetValue(settings, property.GetValue(working));
                saved = true;
                Close(true);
            }
            catch (Exception e) { error.Text = text.ErrorMessage(e.Message); }
        }));
        actions.Children.Add(Dialogs.Button(text, "Cancel", () => Close(false)));
        footer.Children.Add(actions);
        var root = new DockPanel { Margin = new Avalonia.Thickness(12) };
        DockPanel.SetDock(footer, Dock.Bottom);
        root.Children.Add(footer);
        root.Children.Add(UiPlatform.IsMobile ? Dialogs.ResponsivePages(tabs) : tabs);
        Content = root;
    }
}
