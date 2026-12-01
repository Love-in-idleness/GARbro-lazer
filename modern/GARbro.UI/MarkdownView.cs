using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

namespace GARbro.Desktop;

/// Lightweight zero-dependency Markdown renderer for offline help and troubleshooting documents.
internal static class MarkdownView
{
    public static ScrollViewer Create(string markdown)
    {
        var body = new StackPanel { Spacing = 8, Margin = new Thickness(16, 12, 16, 16) };
        string[] lines = (markdown ?? "").Replace("\r\n", "\n").Split('\n');
        int i = 0;
        while (i < lines.Length)
        {
            string line = lines[i];
            string trimmed = line.Trim();
            if (trimmed.Length == 0) { i++; continue; }

            if (trimmed.StartsWith("```", StringComparison.Ordinal))
            {
                var code = new List<string>();
                i++;
                while (i < lines.Length && !lines[i].Trim().StartsWith("```", StringComparison.Ordinal))
                    code.Add(lines[i++]);
                if (i < lines.Length) i++;
                var block = new Border
                {
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(12, 8),
                    Child = new SelectableTextBlock
                    {
                        Text = string.Join("\n", code),
                        FontFamily = FontFamily.Parse("monospace"),
                        FontSize = 12.5,
                        TextWrapping = TextWrapping.NoWrap
                    }
                };
                block.Bind(Border.BackgroundProperty, block.GetResourceObservable("M3SurfaceContainerHigh"));
                var scroller = new ScrollViewer
                {
                    Content = block,
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Disabled
                };
                body.Children.Add(scroller);
                continue;
            }

            if (trimmed.StartsWith('#'))
            {
                int level = 0;
                while (level < trimmed.Length && level < 4 && trimmed[level] == '#') level++;
                string heading = trimmed[level..].Trim();
                var text = new SelectableTextBlock
                {
                    Text = heading,
                    FontSize = level switch { 1 => 20, 2 => 16, _ => 14 },
                    FontWeight = level == 1 ? FontWeight.Bold : FontWeight.SemiBold,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, body.Children.Count == 0 ? 0 : level == 2 ? 10 : 6, 0, 2)
                };
                body.Children.Add(text);
                i++;
                continue;
            }

            if (trimmed.StartsWith('|') && i + 1 < lines.Length && lines[i + 1].Trim().StartsWith('|') && lines[i + 1].Contains("---"))
            {
                var rows = new List<string[]>();
                while (i < lines.Length && lines[i].Trim().StartsWith('|'))
                {
                    string raw = lines[i].Trim().Trim('|');
                    if (!raw.Replace("-", "").Replace("|", "").Replace(":", "").Trim().Length.Equals(0))
                        rows.Add(raw.Split('|').Select(c => c.Trim()).ToArray());
                    i++;
                }
                if (rows.Count > 0) body.Children.Add(BuildTable(rows));
                continue;
            }

            if (trimmed.StartsWith("- ", StringComparison.Ordinal) || trimmed.StartsWith("* ", StringComparison.Ordinal))
            {
                int indent = Math.Min(3, (line.Length - line.TrimStart().Length) / 2);
                var row = new Grid { ColumnDefinitions = new("Auto,*"), ColumnSpacing = 8, Margin = new Thickness(indent * 16 + 4, 0, 0, 0) };
                row.Children.Add(new TextBlock { Text = "•", FontWeight = FontWeight.Bold, Opacity = 0.7 });
                var item = CreateInlineText(trimmed[2..]);
                Grid.SetColumn(item, 1);
                row.Children.Add(item);
                body.Children.Add(row);
                i++;
                continue;
            }

            int dot = trimmed.IndexOf(". ", StringComparison.Ordinal);
            if (dot > 0 && dot <= 3 && trimmed[..dot].All(char.IsDigit))
            {
                var row = new Grid { ColumnDefinitions = new("Auto,*"), ColumnSpacing = 8, Margin = new Thickness(4, 0, 0, 0) };
                row.Children.Add(new TextBlock { Text = trimmed[..(dot + 1)], FontWeight = FontWeight.SemiBold, Opacity = 0.75 });
                var item = CreateInlineText(trimmed[(dot + 2)..]);
                Grid.SetColumn(item, 1);
                row.Children.Add(item);
                body.Children.Add(row);
                i++;
                continue;
            }

            var para = new List<string> { trimmed };
            i++;
            while (i < lines.Length)
            {
                string next = lines[i].Trim();
                if (next.Length == 0 || next.StartsWith('#') || next.StartsWith("```", StringComparison.Ordinal)
                    || next.StartsWith("- ", StringComparison.Ordinal) || next.StartsWith("* ", StringComparison.Ordinal)
                    || next.StartsWith('|'))
                    break;
                para.Add(next);
                i++;
            }
            body.Children.Add(CreateInlineText(string.Join(" ", para)));
        }
        return new ScrollViewer { Content = body, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
    }

    static Control BuildTable(List<string[]> rows)
    {
        int cols = rows.Max(r => r.Length);
        var grid = new Grid { ColumnSpacing = 12, RowSpacing = 6 };
        for (int c = 0; c < cols; c++) grid.ColumnDefinitions.Add(new ColumnDefinition(c == 0 ? GridLength.Auto : GridLength.Star));
        for (int r = 0; r < rows.Count; r++)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            for (int c = 0; c < rows[r].Length; c++)
            {
                var cell = CreateInlineText(rows[r][c]);
                if (r == 0) cell.FontWeight = FontWeight.SemiBold;
                Grid.SetRow(cell, r); Grid.SetColumn(cell, c);
                grid.Children.Add(cell);
            }
        }
        var card = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(12, 8), Child = grid };
        card.Bind(Border.BackgroundProperty, card.GetResourceObservable("M3SurfaceContainerLow"));
        return card;
    }

    static SelectableTextBlock CreateInlineText(string source)
    {
        var block = new SelectableTextBlock { TextWrapping = TextWrapping.Wrap, LineHeight = 22 };
        var inlines = block.Inlines!;
        int pos = 0;
        while (pos < source.Length)
        {
            int nextBold = source.IndexOf("**", pos, StringComparison.Ordinal);
            int nextCode = source.IndexOf('`', pos);
            int next = nextBold < 0 ? nextCode : nextCode < 0 ? nextBold : Math.Min(nextBold, nextCode);
            if (next < 0)
            {
                inlines.Add(new Run(source[pos..]));
                break;
            }
            if (next > pos) inlines.Add(new Run(source[pos..next]));
            if (next == nextBold)
            {
                int end = source.IndexOf("**", next + 2, StringComparison.Ordinal);
                if (end < 0) { inlines.Add(new Run(source[next..])); break; }
                inlines.Add(new Run(source[(next + 2)..end]) { FontWeight = FontWeight.SemiBold });
                pos = end + 2;
            }
            else
            {
                int end = source.IndexOf('`', next + 1);
                if (end < 0) { inlines.Add(new Run(source[next..])); break; }
                inlines.Add(new Run(source[(next + 1)..end]) { FontFamily = FontFamily.Parse("monospace"), FontSize = 12.5 });
                pos = end + 1;
            }
        }
        return block;
    }
}
