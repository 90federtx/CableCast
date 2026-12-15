using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using Microsoft.Win32;
using CableCast.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CableCast.ViewModels;

public partial class LogViewModel : ObservableObject
{
    private readonly LogService _log;

    public ObservableCollection<LogEntry> Entries { get; } = new();

    private readonly Func<string> _diagnostics;
    private readonly Func<Task<bool>>? _restartAdb;

    public LogViewModel(LogService log, Func<string>? diagnostics = null, Func<Task<bool>>? restartAdb = null)
    {
        _log = log;
        _diagnostics = diagnostics ?? log.AsText;
        _restartAdb = restartAdb;
        foreach (var e in log.Snapshot()) Entries.Add(e);
        log.Added += e => RunOnUi(() =>
        {
            Entries.Add(e);
            while (Entries.Count > 1000) Entries.RemoveAt(0);
        });
        log.Cleared += () => RunOnUi(Entries.Clear);
    }

    private static void RunOnUi(Action a) => Application.Current?.Dispatcher.BeginInvoke(a);

    [RelayCommand]
    private void Clear() => _log.Clear();

    [RelayCommand]
    private void Copy()
    {
        try { Clipboard.SetText(_log.AsText()); } catch { /* clipboard occupata */ }
    }

    [RelayCommand]
    private void CopyDiagnostics()
    {
        try
        {
            Clipboard.SetText(_diagnostics());
            _log.Info(Loc.Get("Log_DiagnosticsCopied"));
        }
        catch { /* clipboard occupata */ }
    }

    [RelayCommand]
    private async Task RestartAdbAsync()
    {
        if (_restartAdb is null) return;
        try
        {
            if (!await _restartAdb())
                MessageBox.Show(Loc.Get("Log_AdbRestartFailed"), AppInfo.Name,
                    MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            _log.Error(Loc.Format("Log_AdbRestartError", ex.Message));
            MessageBox.Show(Loc.Format("Log_AdbRestartError", ex.Message), AppInfo.Name,
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void OpenLogFolder()
    {
        try
        {
            Directory.CreateDirectory(AppInfo.LogsDir);
            Process.Start(new ProcessStartInfo(AppInfo.LogsDir) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            _log.Error(Loc.Format("Log_OpenFolderFailed", ex.Message));
            MessageBox.Show(Loc.Format("Log_OpenFolderFailed", ex.Message), AppInfo.Name,
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void ExportDiagnostics()
    {
        var dialog = new SaveFileDialog
        {
            FileName = $"CableCast-diagnostica-{DateTime.Now:yyyyMMdd-HHmmss}.txt",
            Filter = Loc.Get("Log_ReportFilter"),
            AddExtension = true,
            DefaultExt = ".txt",
        };
        if (dialog.ShowDialog() != true) return;

        try
        {
            DiagnosticsExporter.Export(dialog.FileName, _diagnostics());
            _log.Info(Loc.Get("Log_ReportExported"));
        }
        catch (Exception ex)
        {
            _log.Error(Loc.Format("Log_ReportExportFailed", ex.Message));
            MessageBox.Show(Loc.Format("Log_ReportExportFailed", ex.Message), AppInfo.Name,
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
