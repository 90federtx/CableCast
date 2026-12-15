using System.IO;
using CableCast.Models;
using CableCast.Services;
using Xunit;

namespace CableCast.Tests;

[CollectionDefinition("Localization diagnostics", DisableParallelization = true)]
public sealed class LocalizationDiagnosticsCollection { }

[Collection("Localization diagnostics")]
public sealed class LocalizationDiagnosticsTests : IDisposable
{
    private readonly string _originalLanguage = Loc.Language;
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "cablecast-localization-" + Guid.NewGuid().ToString("N"));

    public LocalizationDiagnosticsTests()
    {
        Loc.SetLanguage("it");
    }

    [Fact]
    public void LanguageResources_AreAvailableInItalianEnglishAndSpanish()
    {
        Loc.SetLanguage("it");
        Assert.Equal("Il tuo telefono", Loc.Get("Home_Title"));

        Loc.SetLanguage("en");
        Assert.Equal("Your phone", Loc.Get("Home_Title"));

        Loc.SetLanguage("es");
        Assert.Equal("Tu teléfono", Loc.Get("Home_Title"));
    }

    [Theory]
    [InlineData("en-US", "en")]
    [InlineData("es_MX", "es")]
    [InlineData("it-IT", "it")]
    [InlineData("fr-FR", "it")]
    [InlineData(null, "it")]
    public void NormalizeLanguage_UsesSupportedLanguageOrItalianFallback(string? language, string expected)
        => Assert.Equal(expected, Loc.NormalizeLanguage(language));

    [Fact]
    public void MissingTranslation_FallsBackToItalian()
    {
        Loc.SetLanguage("en");
        Assert.Equal("Controller come PS5 attivo ({0} controller).", Loc.Get("Log_ControllerPs5"));
    }

    [Fact]
    public void InitializeFromSettings_LoadsPersistedLanguage()
    {
        Directory.CreateDirectory(_directory);
        var path = Path.Combine(_directory, "settings.json");
        File.WriteAllText(path, """{"Language":"es-MX"}""");

        Loc.InitializeFromSettings(path);

        Assert.Equal("es", Loc.Language);
        Assert.Equal("Tu teléfono", Loc.Get("Home_Title"));
    }

    [Fact]
    public void InitializeFromSettings_UnsupportedLanguageFallsBackToItalian()
    {
        Directory.CreateDirectory(_directory);
        var path = Path.Combine(_directory, "settings.json");
        File.WriteAllText(path, """{"Language":"fr"}""");

        Loc.InitializeFromSettings(path);

        Assert.Equal("it", Loc.Language);
        Assert.Equal("Il tuo telefono", Loc.Get("Home_Title"));
    }

    [Fact]
    public void ProfileStore_PersistsSelectedLanguageAcrossLoads()
    {
        Directory.CreateDirectory(_directory);
        var path = Path.Combine(_directory, "settings.json");
        using (var first = new ProfileStore(path, new MirrorSettings()))
        {
            first.Load();
            first.SetLanguage("es");
        }

        using var second = new ProfileStore(path, new MirrorSettings());
        second.Load();

        Assert.Equal("es", second.Language);
        Assert.Equal("es", Loc.Language);
    }

    [Fact]
    public void Diagnostics_ReportShowsServiceStatesAndActiveProfile()
    {
        var phone = new AdbDevice("SERIAL-PRIVATE", "device", "Redmi Note", "redmi", null, "Xiaomi");
        var status = new DeviceStatus(DeviceState.Ready, phone);
        var settings = new MirrorSettings { Gamepad = GamepadMode.Uhid };

        var report = DiagnosticsBuilder.Build(status, settings, "Low latency", "UHID failed INJECT_EVENTS",
            mirrorState: MirrorState.Running);

        Assert.Contains("ADB: disponibile", report);
        Assert.Contains("Dispositivo: connesso", report);
        Assert.Contains("Autorizzazione USB: autorizzato", report);
        Assert.Contains("scrcpy: in esecuzione", report);
        Assert.Contains("Controller: attivo (hardware non verificato)", report);
        Assert.Contains("Modalità UHID/AOA: UHID (consigliato)", report);
        Assert.Contains("Profilo attivo: Low latency", report);
        Assert.Contains("INJECT_EVENTS", report);
        Assert.Contains("UHID", report);
        Assert.DoesNotContain("SERIAL-PRIVATE", report);
    }

    [Fact]
    public void Diagnostics_UnauthorizedDeviceClearlyReportsPendingUsbPermission()
    {
        var phone = new AdbDevice("serial", "unauthorized", "POCO", null, null, "Xiaomi");
        var status = new DeviceStatus(DeviceState.Unauthorized, phone);

        var report = DiagnosticsBuilder.Build(status, new MirrorSettings(), "Default", "");

        Assert.Contains("Autorizzazione USB: in attesa di autorizzazione sul telefono", report);
        Assert.Contains("non autorizzato", report);
    }

    [Fact]
    public void Diagnostics_ReportsControllerDetectionSeparatelyFromConfiguredMode()
    {
        var report = DiagnosticsBuilder.Build(new DeviceStatus(DeviceState.NoDevice),
            new MirrorSettings { Gamepad = GamepadMode.Disabled }, "Default", "",
            controllerDetected: true);

        Assert.Contains("Controller: rilevato", report);
        Assert.Contains("Modalità UHID/AOA: Disattivato", report);
    }

    [Fact]
    public void XiaomiCompatibility_ProvidesFamilySpecificAuthorizationHelp()
    {
        var phone = new AdbDevice("serial", "unauthorized", "Redmi", null, null, "Xiaomi");
        var help = XiaomiCompatibility.Diagnostic(phone, new DeviceStatus(DeviceState.Unauthorized, phone));

        Assert.Contains("Debug USB (Impostazioni sicurezza)", help);
        Assert.Contains("revoca le autorizzazioni", help);
    }

    [Fact]
    public void XiaomiCompatibility_DoesNotMisclassifyOtherManufacturers()
    {
        var phone = new AdbDevice("serial", "device", "Galaxy", null, null, "Samsung");

        Assert.Equal("", XiaomiCompatibility.Diagnostic(phone, new DeviceStatus(DeviceState.Ready, phone)));
    }

    [Fact]
    public void DiagnosticsExporter_WritesUtf8ReportToNewDirectory()
    {
        var path = Path.Combine(_directory, "reports", "diagnostics.txt");
        const string report = "CableCast – Diagnostica: dispositivo pronto";

        DiagnosticsExporter.Export(path, report);

        Assert.Equal(report, File.ReadAllText(path));
        Assert.False(File.ReadAllBytes(path).Take(3).SequenceEqual(new byte[] { 0xEF, 0xBB, 0xBF }));
    }

    [Fact]
    public void DiagnosticsExporter_RejectsEmptyPath()
    {
        Assert.Throws<ArgumentException>(() => DiagnosticsExporter.Export(" ", "report"));
    }

    [Fact]
    public void Installer_OffersWindowsLanguageSelectionAndAvoidsKillingUnrelatedAdb()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "installer", "CableCast.iss")))
            directory = directory.Parent;

        Assert.NotNull(directory);
        var script = File.ReadAllText(Path.Combine(directory!.FullName, "installer", "CableCast.iss"));

        Assert.Contains("ShowLanguageDialog=yes", script);
        Assert.Contains("Name: \"italian\"", script);
        Assert.Contains("Name: \"english\"", script);
        Assert.Contains("Name: \"spanish\"", script);
        Assert.DoesNotContain("/F /IM adb.exe", script);
    }

    public void Dispose()
    {
        Loc.SetLanguage(_originalLanguage);
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }
}
