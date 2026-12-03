namespace DocumentNavi.Services.Documents;

/// <summary>Client feedback limits; the backend must independently validate every upload.</summary>
public sealed class DocumentUploadOptions
{
    private static readonly string[] SupportedExtensions =
        [".pdf", ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".tif", ".tiff", ".doc", ".docx"];

    /// <summary>Maximum bytes streamed for one file. Defaults to 25 MiB.</summary>
    public long MaxFileSizeBytes { get; set; } = 25 * 1024 * 1024;

    /// <summary>Maximum number of files selected in one batch.</summary>
    public int MaxFileCount { get; set; } = 10;

    /// <summary>Allowed subset of formats supported by the service.</summary>
    public string[]? AllowedExtensions { get; set; }

    /// <summary>Extensions supported by both the configuration and implementation.</summary>
    public string[] EffectiveExtensions => (AllowedExtensions ?? SupportedExtensions)
        .Intersect(SupportedExtensions, StringComparer.OrdinalIgnoreCase).ToArray();

    /// <summary>Returns a localized error key when client validation fails.</summary>
    public string? ValidateFile(string fileName, long size)
    {
        if (size <= 0)
            return "Documents.Error.Empty";
        if (size > MaxFileSizeBytes)
            return "Documents.Error.TooLarge";
        return EffectiveExtensions.Contains(Path.GetExtension(fileName), StringComparer.OrdinalIgnoreCase)
            ? null : "Documents.Error.Unsupported";
    }
}
