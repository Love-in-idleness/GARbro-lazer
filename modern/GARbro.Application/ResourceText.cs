using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using GARbro.Domain;

namespace GARbro.Application;

/// Shared application-owned strings. Protocol identifiers and decoder details stay intact.
public sealed class ResourceText
{
    static readonly IReadOnlyDictionary<string, Dictionary<string, string>> catalogs =
        LanguageCatalog.Codes.ToDictionary(code => code, code =>
        {
            using var stream = typeof(ResourceText).Assembly.GetManifestResourceStream("GARbro.Locales." + code + ".json")
                ?? throw new InvalidDataException("Missing language resource: " + code);
            return JsonSerializer.Deserialize<Dictionary<string, string>>(stream);
        }, StringComparer.Ordinal);
    static readonly string[] errorKeys = catalogs["en-US"].Keys.Where(k => k.StartsWith("Error.", StringComparison.Ordinal))
        .OrderByDescending(k => k.Length).ToArray();
    public string Language { get; }
    public ResourceText(string language = "auto") => Language = LanguageCatalog.Resolve(language, CultureInfo.CurrentUICulture.Name);
    public IEnumerable<string> Keys => catalogs["en-US"].Keys;
    public bool Contains(string key) => catalogs["en-US"].ContainsKey(key);
    public string this[string key] => catalogs[Language].GetValueOrDefault(key) ?? catalogs["en-US"].GetValueOrDefault(key) ?? key;
    public string Format(string key, params object[] args) => string.Format(CultureInfo.GetCultureInfo(Language), this[key], args);
    public string ErrorMessage(string message)
    {
        if (string.IsNullOrEmpty(message)) return message;
        if (message.StartsWith("Script line ", StringComparison.Ordinal))
        {
            int colon = message.IndexOf(": ", StringComparison.Ordinal);
            if (colon > 12 && int.TryParse(message.AsSpan(12, colon - 12), out int line))
                return Format("ScriptLineError", line, ErrorMessage(message[(colon + 2)..]));
        }
        const string memoryPrefix = "Operation exceeded the ", memorySuffix = " MiB memory limit.";
        if (message.StartsWith(memoryPrefix, StringComparison.Ordinal) && message.EndsWith(memorySuffix, StringComparison.Ordinal))
            return Format("ErrorFormat.OperationMemoryLimit", message[memoryPrefix.Length..^memorySuffix.Length]);
        const string timeoutPrefix = "Operation exceeded ", timeoutSuffix = " seconds.";
        if (message.StartsWith(timeoutPrefix, StringComparison.Ordinal) && message.EndsWith(timeoutSuffix, StringComparison.Ordinal))
            return Format("ErrorFormat.OperationTimeout", message[timeoutPrefix.Length..^timeoutSuffix.Length]);
        string suffix = "";
        const string didYouMean = " Did you mean '";
        int hint = message.LastIndexOf(didYouMean, StringComparison.Ordinal);
        if (hint >= 0 && message.EndsWith("'?", StringComparison.Ordinal))
        {
            suffix = Format("Cli.DidYouMean", message[(hint + didYouMean.Length)..^2]);
            message = message[..hint];
        }
        else
        {
            const string supplyOptionsOrScheme = " Supply --options or --scheme.";
            const string supplyOptions = " Supply --options.";
            if (message.EndsWith(supplyOptionsOrScheme, StringComparison.Ordinal))
            {
                suffix = this["ErrorFormat.SupplyOptionsOrScheme"];
                message = message[..^supplyOptionsOrScheme.Length];
            }
            else if (message.EndsWith(supplyOptions, StringComparison.Ordinal))
            {
                suffix = this["ErrorFormat.SupplyOptions"];
                message = message[..^supplyOptions.Length];
            }
        }
        foreach (string key in errorKeys)
            if (message.StartsWith(key[6..], StringComparison.Ordinal)) return this[key] + message[(key.Length - 6)..] + suffix;
        int separator = message.IndexOf(": ", StringComparison.Ordinal);
        if (separator >= 0)
        {
            string detail = message[(separator + 2)..];
            foreach (string key in errorKeys)
                if (detail.StartsWith(key[6..], StringComparison.Ordinal)) return message[..(separator + 2)] + this[key] + detail[(key.Length - 6)..] + suffix;
        }
        return message + suffix;
    }
}
