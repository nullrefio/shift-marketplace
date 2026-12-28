namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialDocument.Utilities;

/// <summary>What an uploaded credential file may be: a PDF, a PNG or a JPEG, up to 5 MB, judged by its first bytes, not its name.</summary>
public static class DocumentFiles
{
    public const int MaxBytes = 5 * 1024 * 1024;

    /// <summary>The longest base64 text a 5 MB file can be.</summary>
    public const int MaxBase64Length = (MaxBytes + 2) / 3 * 4;

    /// <summary>The content type the bytes say they are, or null when they are none of the accepted kinds.</summary>
    public static string? Detect(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length >= 5 && bytes[0] == 0x25 && bytes[1] == 0x50 && bytes[2] == 0x44 && bytes[3] == 0x46 && bytes[4] == 0x2D)
            return "application/pdf";
        if (bytes.Length >= 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47 && bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A)
            return "image/png";
        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
            return "image/jpeg";
        return null;
    }

    /// <summary>A file name with no folders or odd characters, so it is safe to show and to send back as a download name.</summary>
    public static string SafeName(string name)
    {
        var last = name.Replace('\\', '/').Split('/').Last();
        var clean = new string(last.Where(c => !char.IsControl(c) && c is not ('"' or '<' or '>' or ':' or '|' or '?' or '*')).ToArray()).Trim();
        return clean.Length == 0 ? "document" : clean;
    }
}
