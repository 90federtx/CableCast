using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Resources;
using System.Windows.Markup;

namespace CableCast.Services;

/// <summary>Accesso alle stringhe localizzate (Resources\Strings.resx).</summary>
internal static class Loc
{
    private static readonly ResourceManager Manager =
        new("CableCast.Resources.Strings", typeof(Loc).Assembly);
    private static CultureInfo _culture = CultureInfo.GetCultureInfo("it");

    public static string Language => _culture.Name;

    public static void InitializeFromSettings(string settingsPath)
    {
        var language = CultureInfo.CurrentUICulture.Name.Split('-')[0];
        if (language is not ("it" or "en" or "es")) language = "it";

        try
        {
            if (File.Exists(settingsPath))
            {
                using var document = JsonDocument.Parse(File.ReadAllText(settingsPath));
                if (document.RootElement.ValueKind == JsonValueKind.Object
                    && document.RootElement.TryGetProperty("Language", out var value)
                    && value.ValueKind == JsonValueKind.String)
                    language = NormalizeLanguage(value.GetString());
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            System.Diagnostics.Trace.TraceWarning($"Impossibile leggere la lingua salvata: {ex.Message}");
        }

        SetLanguage(language);
    }

    public static string NormalizeLanguage(string? language)
    {
        var code = language?.Trim().Split('-', '_')[0].ToLowerInvariant();
        return code is "en" or "es" or "it" ? code : "it";
    }

    public static void SetLanguage(string? language)
    {
        _culture = CultureInfo.GetCultureInfo(NormalizeLanguage(language));
        CultureInfo.DefaultThreadCurrentCulture = _culture;
        CultureInfo.DefaultThreadCurrentUICulture = _culture;
        CultureInfo.CurrentCulture = _culture;
        CultureInfo.CurrentUICulture = _culture;
    }

    public static string Get(string key) =>
        Manager.GetString(key, _culture) ?? $"[{key}]";

    public static string Format(string key, params object[] args) =>
        string.Format(_culture, Get(key), args);
}

/// <summary>Uso in XAML: Text="{loc:L Nav_Home}".</summary>
[MarkupExtensionReturnType(typeof(string))]
public sealed class LExtension : MarkupExtension
{
    public LExtension() { }
    public LExtension(string key) => Key = key;
    public string Key { get; set; } = "";
    public override object ProvideValue(IServiceProvider serviceProvider) => Loc.Get(Key);
}
