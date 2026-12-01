using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace StudyHub.Services;

public static class SecurityHelper
{
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const int Iterations = 100_000;
    private const string HashPrefix = "PBKDF2$";

    public static string HashPassword(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password),
            salt,
            Iterations,
            HashAlgorithmName.SHA256,
            KeySize);

        return $"{HashPrefix}{Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public static bool VerifyPassword(string inputPassword, string storedPassword, out bool needsRehash)
    {
        needsRehash = false;
        if (string.IsNullOrEmpty(storedPassword))
            return false;

        // Legacy plaintext fallback (migrates automatically upon successful login)
        if (!storedPassword.StartsWith(HashPrefix, StringComparison.Ordinal))
        {
            bool match = CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(inputPassword),
                Encoding.UTF8.GetBytes(storedPassword));
            needsRehash = match;
            return match;
        }

        string[] parts = storedPassword.Split('$');
        if (parts.Length != 4 || !int.TryParse(parts[1], out int iter))
            return false;

        byte[] salt = Convert.FromBase64String(parts[2]);
        byte[] expectedHash = Convert.FromBase64String(parts[3]);
        byte[] actualHash = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(inputPassword),
            salt,
            iter,
            HashAlgorithmName.SHA256,
            expectedHash.Length);

        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }

    public static string GetManagedStorageDirectory()
    {
        string dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "StudyHub",
            "PdfStorage");
        Directory.CreateDirectory(dir);
        return dir;
    }

    public static bool IsValidPdfFile(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            return false;

        if (!Path.GetExtension(filePath).Equals(".pdf", StringComparison.OrdinalIgnoreCase))
            return false;

        var info = new FileInfo(filePath);
        if (info.Length < 5 || info.Length > 50 * 1024 * 1024) // 50 MB max
            return false;

        using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        Span<byte> header = stackalloc byte[5];
        if (fs.Read(header) < 5)
            return false;

        // Verify "%PDF-" magic bytes
        return header[0] == 0x25 && header[1] == 0x50 && header[2] == 0x44 && header[3] == 0x46 && header[4] == 0x2D;
    }

    public static string StorePdfSafely(string sourceFilePath)
    {
        if (!IsValidPdfFile(sourceFilePath))
            throw new InvalidOperationException("Selected file is not a valid PDF document (or exceeds 50 MB).");

        string safeBaseName = Path.GetFileNameWithoutExtension(sourceFilePath);
        foreach (char c in Path.GetInvalidFileNameChars())
            safeBaseName = safeBaseName.Replace(c, '_');

        if (safeBaseName.Length > 60)
            safeBaseName = safeBaseName[..60];

        string uniqueName = $"{safeBaseName}_{Guid.NewGuid():N}.pdf";
        string destPath = Path.Combine(GetManagedStorageDirectory(), uniqueName);
        File.Copy(sourceFilePath, destPath, overwrite: false);
        return destPath;
    }

    public static bool IsSafeHttpUrl(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
               (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }
}