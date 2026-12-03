using Microsoft.Extensions.Configuration;
using DocumentNavi.Services.Documents;

namespace RazorApp.UnitTests.DocumentNavi.Services.Documents;

/// <summary>Tests the client feedback limits without opening browser streams.</summary>
public sealed class DocumentUploadOptionsTests
{
    private static readonly string[] expected = [".pdf", ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".tif", ".tiff", ".doc", ".docx"];
    private static readonly string[] expectedArray = [".pdf"];
    private static readonly string[] expectedArray0 = [".pdf"];

    /// <summary>Verifies the default size, batch limit, and supported formats.</summary>
    [Fact]
    public void Defaults_AllowOnlySupportedDocumentFormats()
    {
        var options = new DocumentUploadOptions();

        Assert.Equal(25 * 1024 * 1024, options.MaxFileSizeBytes);
        Assert.Equal(10, options.MaxFileCount);
        Assert.Null(options.AllowedExtensions);
        Assert.Equal(
            expected,
            options.EffectiveExtensions);
    }

    /// <summary>Verifies zero and negative lengths are rejected as empty files.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ValidateFile_EmptyLength_ReturnsEmpty(long size)
    {
        Assert.Equal("Documents.Error.Empty", new DocumentUploadOptions().ValidateFile("file.pdf", size));
    }

    /// <summary>Verifies the configured byte limit is inclusive.</summary>
    [Theory]
    [InlineData(1, null)]
    [InlineData(10, null)]
    [InlineData(11, "Documents.Error.TooLarge")]
    public void ValidateFile_SizeBoundary_UsesConfiguredLimit(long size, string? expected)
    {
        var options = new DocumentUploadOptions { MaxFileSizeBytes = 10 };

        Assert.Equal(expected, options.ValidateFile("file.pdf", size));
    }

    /// <summary>Verifies case-insensitive extension validation, not MIME or filename substring matching.</summary>
    [Theory]
    [InlineData("scan.PDF", null)]
    [InlineData("scan.JpEg", null)]
    [InlineData("letter.docx", null)]
    [InlineData("scan.pdf.exe", "Documents.Error.Unsupported")]
    [InlineData("scan", "Documents.Error.Unsupported")]
    [InlineData("", "Documents.Error.Unsupported")]
    [InlineData("archive.zip", "Documents.Error.Unsupported")]
    public void ValidateFile_Extension_UsesFinalSupportedSuffix(string name, string? expected)
    {
        Assert.Equal(expected, new DocumentUploadOptions().ValidateFile(name, 1));
    }

    /// <summary>Verifies configuration can narrow but cannot expand implementation-supported formats.</summary>
    [Fact]
    public void Configuration_NarrowsFormatsAndBindsLimits()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["DocumentUpload:MaxFileSizeBytes"] = "123",
            ["DocumentUpload:MaxFileCount"] = "2",
            ["DocumentUpload:AllowedExtensions:0"] = ".pdf"
        }).Build();
        var options = new DocumentUploadOptions();
        configuration.GetSection("DocumentUpload").Bind(options);

        Assert.Equal(123, options.MaxFileSizeBytes);
        Assert.Equal(2, options.MaxFileCount);
        Assert.Equal(expectedArray, options.AllowedExtensions);
        Assert.Equal(expectedArray0, options.EffectiveExtensions);
        Assert.Null(options.ValidateFile("scan.pdf", 123));
        Assert.Equal("Documents.Error.Unsupported", options.ValidateFile("scan.png", 1));
        Assert.Equal("Documents.Error.Unsupported", options.ValidateFile("program.exe", 1));
        Assert.Equal("Documents.Error.TooLarge", options.ValidateFile("scan.pdf", 124));
    }

    /// <summary>Verifies explicit configuration cannot add formats or duplicate case-insensitive suffixes.</summary>
    [Fact]
    public void EffectiveExtensions_IntersectsAndDeduplicatesConfiguredFormats()
    {
        var options = new DocumentUploadOptions { AllowedExtensions = [".PDF", ".pdf", ".exe"] };

        Assert.Single(options.EffectiveExtensions);
        Assert.Null(options.ValidateFile("scan.pdf", 1));
        Assert.Equal("Documents.Error.Unsupported", options.ValidateFile("program.exe", 1));
    }

    /// <summary>Verifies empty or unsupported explicit allowlists reject all formats.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EffectiveExtensions_EmptyOrUnsupported_RejectsAllFormats(bool unsupported)
    {
        var options = new DocumentUploadOptions { AllowedExtensions = unsupported ? [".exe"] : [] };

        Assert.Empty(options.EffectiveExtensions);
        Assert.Equal("Documents.Error.Unsupported", options.ValidateFile("scan.pdf", 1));
    }
}
