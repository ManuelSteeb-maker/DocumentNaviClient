using DocumentNavi.Models.Crm;

namespace RazorApp.Components.Tests.DocumentNavi.Models.Crm;

/// <summary>Verifies the document payload contract: OCR text and review state live on the extraction only.</summary>
public sealed class DocumentContractTests
{
    /// <summary>Verifies the document metadata no longer exposes OCR text or review status.</summary>
    [Theory]
    [InlineData("ExtractedText")]
    [InlineData("ReviewStatus")]
    public void DocumentMetadata_DoesNotExpose_ExtractionFields(string propertyName)
    {
        Assert.Null(typeof(DocumentMetadata).GetProperty(propertyName));
        Assert.Null(typeof(DocumentEditModel).GetProperty(propertyName));
    }

    /// <summary>Verifies the document metadata exposes the processing status used to gate approval and show failures.</summary>
    [Fact]
    public void DocumentMetadata_Exposes_ProcessingStatus()
    {
        Assert.Equal(typeof(DocumentProcessingStatus), typeof(DocumentMetadata).GetProperty(nameof(DocumentMetadata.ProcessingStatus))!.PropertyType);
        Assert.Equal(typeof(DocumentProcessingStatus), typeof(DocumentEditModel).GetProperty(nameof(DocumentEditModel.ProcessingStatus))!.PropertyType);
    }

    /// <summary>Verifies the processing status enum matches the backend values.</summary>
    [Fact]
    public void DocumentProcessingStatus_MatchesBackendValues()
    {
        Assert.Equal(
            new[] { "Pending", "Processing", "Completed", "Failed" },
            Enum.GetNames<DocumentProcessingStatus>());
    }

    /// <summary>Verifies the extraction DTO carries nullable OCR text.</summary>
    [Fact]
    public void ReadDocumentExtractionDto_Exposes_NullableExtractedText()
    {
        var property = typeof(ReadDocumentExtractionDto).GetProperty(nameof(ReadDocumentExtractionDto.ExtractedText));

        Assert.NotNull(property);
        Assert.Equal(typeof(string), property!.PropertyType);
        Assert.Null(new ReadDocumentExtractionDto().ExtractedText);
    }
}
