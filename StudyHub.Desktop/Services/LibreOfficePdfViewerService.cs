using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace StudyHub.Services;

public class LibreOfficePdfViewerService
{
    public bool IsLibreOfficeAvailable() => !string.IsNullOrWhiteSpace(FindLibreOfficeExecutable());

    public string? FindLibreOfficeExecutable()
    {
        string[] candidates =
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "LibreOffice", "program", "soffice.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "LibreOffice", "program", "soffice.exe"),
            @"C:\Program Files\LibreOffice\program\soffice.exe",
            @"C:\Program Files (x86)\LibreOffice\program\soffice.exe"
        };

        foreach (string path in candidates)
        {
            if (File.Exists(path))
                return path;
        }

        string? pathEnv = Environment.GetEnvironmentVariable("PATH");
        if (!string.IsNullOrWhiteSpace(pathEnv))
        {
            foreach (string dir in pathEnv.Split(Path.PathSeparator))
            {
                try
                {
                    string candidate = Path.Combine(dir.Trim(), "soffice.exe");
                    if (File.Exists(candidate))
                        return candidate;
                }
                catch { /* ignore invalid PATH entries */ }
            }
        }

        return null;
    }

    public async Task<(List<string> ImagePaths, string TempDir)> RenderPdfToImagesAsync(string pdfPath)
    {
        if (!File.Exists(pdfPath))
            throw new FileNotFoundException("The PDF file could not be found on disk.", pdfPath);

        string? soffice = FindLibreOfficeExecutable();
        if (string.IsNullOrWhiteSpace(soffice))
            throw new InvalidOperationException("LibreOffice is not installed on this computer.");

        string sessionDir = Path.Combine(Path.GetTempPath(), "StudyHubPdfPreview", Guid.NewGuid().ToString("N"));
        string userProfileDir = Path.Combine(sessionDir, "lo_profile");
        Directory.CreateDirectory(sessionDir);
        Directory.CreateDirectory(userProfileDir);

        string profileUri = new Uri(userProfileDir).AbsoluteUri;
        string args = $"-env:UserInstallation={profileUri} --headless --norestore --convert-to png --outdir \"{sessionDir}\" \"{pdfPath}\"";

        var psi = new ProcessStartInfo
        {
            FileName = soffice,
            Arguments = args,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        using var proc = Process.Start(psi)
            ?? throw new InvalidOperationException("Failed to start LibreOffice headless renderer.");

        await proc.WaitForExitAsync();

        var images = Directory.GetFiles(sessionDir, "*.png")
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (images.Count == 0)
        {
            string err = await proc.StandardError.ReadToEndAsync();
            throw new InvalidOperationException($"LibreOffice could not render this PDF document.\n{err}");
        }

        return (images, sessionDir);
    }

    public void OpenInLibreOfficeOrDefault(string pdfPath)
    {
        if (!File.Exists(pdfPath))
            throw new FileNotFoundException("The PDF file could not be found.", pdfPath);

        string? soffice = FindLibreOfficeExecutable();
        if (!string.IsNullOrWhiteSpace(soffice))
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = soffice,
                Arguments = $"--view \"{pdfPath}\"",
                UseShellExecute = false
            });
            return;
        }

        OpenWithDefaultViewer(pdfPath);
    }

    public void OpenWithDefaultViewer(string pdfPath)
    {
        if (!File.Exists(pdfPath))
            throw new FileNotFoundException("The PDF file could not be found.", pdfPath);

        Process.Start(new ProcessStartInfo
        {
            FileName = pdfPath,
            UseShellExecute = true
        });
    }
}