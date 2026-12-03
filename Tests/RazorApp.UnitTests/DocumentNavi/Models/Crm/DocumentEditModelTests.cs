using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using DocumentNavi.Models.Crm;

namespace RazorApp.UnitTests.DocumentNavi.Models.Crm;

/// <summary>Tests editable document metadata and its validation boundary.</summary>
public sealed class DocumentEditModelTests
{
    /// <summary>Verifies a title is mandatory, including whitespace-only titles.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Validation_MissingTitle_IsInvalid(string? title)
    {
        var errors = Validate(new DocumentEditModel { Title = title! });

        Assert.Contains(errors, error => error.MemberNames.Contains(nameof(DocumentEditModel.Title)));
    }

    /// <summary>Verifies every field accepts its documented maximum and rejects an extra character.</summary>
    [Theory]
    [InlineData(nameof(DocumentEditModel.Title), 200)]
    [InlineData(nameof(DocumentEditModel.Description), 2000)]
    public void Validation_FieldLength_EnforcesBoundary(string propertyName, int maximum)
    {
        var model = new DocumentEditModel { Title = "Original document" };
        var property = typeof(DocumentEditModel).GetProperty(propertyName)!;
        property.SetValue(model, new string('x', maximum));
        Assert.Empty(Validate(model));

        property.SetValue(model, new string('x', maximum + 1));
        Assert.Contains(Validate(model), error => error.MemberNames.Contains(propertyName));
    }

    /// <summary>Verifies optional metadata may be omitted.</summary>
    [Fact]
    public void Validation_TitleOnly_IsValid()
    {
        Assert.Empty(Validate(new DocumentEditModel { Title = "Receipt" }));
    }

    /// <summary>Verifies outgoing JSON excludes server-owned file metadata.</summary>
    [Fact]
    public void Serialization_ServerOwnedFileMetadataIsNotSerialized()
    {
        var id = Guid.NewGuid();
        var model = JsonSerializer.Deserialize<DocumentEditModel>(
            $$"""{"Id":"{{id}}","Title":"Receipt","Description":"Visit","CategoryId":"{{Guid.NewGuid()}}","OriginalFileName":"injected.exe","ContentType":"text/plain","SizeBytes":999,"OcrStatus":"Pending","StoragePath":"/private"}""");

        using var json = JsonDocument.Parse(JsonSerializer.Serialize(model));
        Assert.Equal(id, json.RootElement.GetProperty("Id").GetGuid());
        Assert.Equal("Receipt", json.RootElement.GetProperty("Title").GetString());
        Assert.Equal("Visit", json.RootElement.GetProperty("Description").GetString());
        Assert.False(json.RootElement.TryGetProperty("CategoryId", out _));
        foreach (var serverField in new[] { "OriginalFileName", "SizeBytes", "OcrStatus", "StoragePath", "CategoryId" })
            Assert.False(json.RootElement.TryGetProperty(serverField, out _));
    }

    private static List<ValidationResult> Validate(DocumentEditModel model)
    {
        var errors = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), errors, validateAllProperties: true);
        return errors;
    }
}
