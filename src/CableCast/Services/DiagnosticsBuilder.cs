using System.Text;
using CableCast.Models;

namespace CableCast.Services;

/// <summary>Testo da incollare quando si chiede aiuto: versioni, sistema, stato del telefono, impostazioni, log recente.</summary>
public static class DiagnosticsBuilder
{
    public static string Build(DeviceStatus status, MirrorSettings s, string activeProfile, string logText, int maxLogLines = 100,
        AdbDeviceInfo? deviceInfo = null, MirrorState mirrorState = MirrorState.Stopped, bool? controllerDetected = null)
    {
        var sb = new StringBuilder();
        sb.AppendLine(Loc.Format("Diag_AppVersion", AppInfo.Name, AppInfo.Version));
        sb.AppendLine(Loc.Format("Diag_ScrcpyVersion", AppInfo.ScrcpyVersion));
        sb.AppendLine(Loc.Format("Diag_OS", System.Runtime.InteropServices.RuntimeInformation.OSDescription));
        sb.AppendLine(Loc.Format("Diag_DotNet", Environment.Version));
        sb.AppendLine(Loc.Format("Diag_Date", DateTime.Now));
        sb.AppendLine();
        sb.AppendLine(Loc.Format("Diag_Adb", Loc.Get(status.State == DeviceState.AdbUnavailable
            ? "Diag_NotAvailable" : "Diag_Available")));
        sb.AppendLine(Loc.Format("Diag_Device", Loc.Get(status.State switch
        {
            DeviceState.Ready => "Diag_Connected",
            DeviceState.Unauthorized => "Diag_Unauthorized",
            DeviceState.Offline => "Diag_Offline",
            DeviceState.UsbDebuggingOff or DeviceState.NoDevice => "Diag_NotConnected",
            _ => "Diag_Unknown",
        })));
        sb.AppendLine(Loc.Format("Diag_UsbAuthorization", Loc.Get(status.State switch
        {
            DeviceState.Ready => "Diag_Authorized",
            DeviceState.Unauthorized => "Diag_Pending",
            DeviceState.UsbDebuggingOff => "Diag_DebuggingOff",
            DeviceState.NoDevice or DeviceState.Offline => "Diag_NotApplicable",
            _ => "Diag_Unknown",
        })));
        sb.AppendLine(Loc.Format("Diag_Scrcpy", Loc.Get(mirrorState == MirrorState.Running
            ? "Diag_Running" : mirrorState == MirrorState.Starting
                ? "Diag_Starting" : mirrorState == MirrorState.Stopping
                    ? "Diag_Stopping" : "Diag_Stopped")));
        sb.AppendLine(Loc.Format("Diag_Controller", Loc.Get(controllerDetected switch
        {
            true => "Diag_Detected",
            false => "Diag_NotDetected",
            _ => s.Gamepad == GamepadMode.Disabled ? "Diag_Disabled" : "Diag_Configured",
        })));
        sb.AppendLine(Loc.Format("Diag_ControllerMode", Loc.Get(s.Gamepad switch
        {
            GamepadMode.Uhid => "Gamepad_Uhid",
            GamepadMode.Aoa => "Gamepad_Aoa",
            _ => "Gamepad_Disabled",
        })));
        sb.AppendLine(Loc.Format("Diag_PhoneState", status.State));
        if (status.Device is { } d)
        {
            sb.AppendLine(Loc.Format("Diag_DeviceDetails", d.Model ?? deviceInfo?.Model ?? "?",
                Loc.Get(d.IsUsb ? "Diag_Yes" : "Diag_No")));
            sb.AppendLine(Loc.Format("Diag_Manufacturer", deviceInfo?.Manufacturer ?? d.Manufacturer ?? "?"));
            sb.AppendLine(Loc.Format("Diag_Android", deviceInfo?.AndroidVersion ?? d.AndroidVersion ?? "?"));
            sb.AppendLine(Loc.Format("Diag_Miui", deviceInfo?.MiuiVersion ?? d.MiuiVersion ?? Loc.Get("Diag_NotAvailable")));
            sb.AppendLine(Loc.Format("Diag_HyperOs", deviceInfo?.HyperOsVersion ?? d.HyperOsVersion ?? Loc.Get("Diag_NotAvailable")));
        }
        var diagnosticDevice = status.Device is { } currentDevice
            ? currentDevice with
            {
                Manufacturer = deviceInfo?.Manufacturer ?? currentDevice.Manufacturer,
                Model = currentDevice.Model ?? deviceInfo?.Model
            }
            : null;
        var isXiaomi = XiaomiCompatibility.IsXiaomiFamily(
            diagnosticDevice?.Manufacturer, diagnosticDevice?.Model)
            || XiaomiCompatibility.IsXiaomiFamily(null, diagnosticDevice?.Product)
            || XiaomiCompatibility.IsXiaomiFamily(null, status.Detail);
        var compat = XiaomiCompatibility.Diagnostic(diagnosticDevice, status, status.Detail);
        if (!string.IsNullOrEmpty(compat)) sb.AppendLine(Loc.Format("Diag_Compatibility", compat));
        if (isXiaomi && logText.Contains("INJECT_EVENTS", StringComparison.OrdinalIgnoreCase))
            sb.AppendLine(Loc.Get("Xiaomi_InjectEvents"));
        if (isXiaomi && logText.Contains("UHID", StringComparison.OrdinalIgnoreCase)
            && (logText.Contains("fail", StringComparison.OrdinalIgnoreCase)
                || logText.Contains("error", StringComparison.OrdinalIgnoreCase)))
            sb.AppendLine(Loc.Get("Xiaomi_Uhid"));
        if (isXiaomi && !string.IsNullOrWhiteSpace(deviceInfo?.HyperOsVersion))
            sb.AppendLine(Loc.Format("Xiaomi_HyperOs", deviceInfo.HyperOsVersion));
        if (!string.IsNullOrWhiteSpace(status.Detail)) sb.AppendLine(Loc.Format("Diag_Detail", status.Detail));
        sb.AppendLine();
        sb.AppendLine(Loc.Format("Diag_Profile", activeProfile));
        sb.AppendLine(Loc.Format("Diag_Resolution", s.MaxSize == 0 ? Loc.Get("Diag_Original") : s.MaxSize.ToString()));
        sb.AppendLine(Loc.Format("Diag_Performance", s.MaxFps, s.VideoBitRateMbit));
        sb.AppendLine(Loc.Format("Diag_Audio", YesNo(s.AudioEnabled), YesNo(s.TurnScreenOff), YesNo(s.StayAwake)));
        sb.AppendLine(Loc.Format("Diag_Window", YesNo(s.AlwaysOnTop), YesNo(s.Fullscreen)));
        sb.AppendLine(Loc.Format("Diag_Gamepad", Loc.Get(s.Gamepad switch
        {
            GamepadMode.Uhid => "Gamepad_Uhid",
            GamepadMode.Aoa => "Gamepad_Aoa",
            _ => "Gamepad_Disabled",
        })));
        sb.AppendLine();
        sb.AppendLine(Loc.Get("Diag_RecentLog"));
        var lines = logText.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
        foreach (var l in lines.Skip(Math.Max(0, lines.Length - maxLogLines)))
        {
            var safe = l;
            if (status.Device?.Serial is { Length: > 0 } serial)
                safe = safe.Replace(serial, "[serial nascosto]", StringComparison.Ordinal);
            sb.AppendLine(safe);
        }
        return sb.ToString();
    }

    private static string YesNo(bool value) => Loc.Get(value ? "Diag_Yes" : "Diag_No");
}
