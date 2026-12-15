using System.IO;
using System.Text;

namespace CableCast.Services;

public static class DiagnosticsExporter
{
    public static void Export(string path, string report)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(report);

        var fullPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath);
        if (string.IsNullOrEmpty(directory))
            throw new ArgumentException("Il percorso del report deve includere una cartella.", nameof(path));

        Directory.CreateDirectory(directory);
        File.WriteAllText(fullPath, report, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }
}
