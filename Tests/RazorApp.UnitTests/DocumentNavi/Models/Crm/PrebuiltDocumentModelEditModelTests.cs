using System.ComponentModel.DataAnnotations;
using DocumentNavi.Models.Crm;

namespace RazorApp.UnitTests.DocumentNavi.Models.Crm;

/// <summary>Tests editable prebuilt document model fields and their validation boundaries.</summary>
public sealed class PrebuiltDocumentModelEditModelTests
{
    /// <summary>Verifies the model identifier is mandatory, including whitespace-only values.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validation_MissingModelId_IsInvalid(string? modelId)
    {
        var model = CreateValidModel();
        model.ModelId = modelId!;

        Assert.Contains(Validate(model), error => error.MemberNames.Contains(nameof(PrebuiltDocumentModelEditModel.ModelId)));
    }

    /// <summary>Verifies a model with only the required identifier is valid.</summary>
    [Fact]
    public void Validation_RequiredFieldsOnly_IsValid()
    {
        Assert.Empty(Validate(CreateValidModel()));
    }

    private static PrebuiltDocumentModelEditModel CreateValidModel() => new()
    {
        ModelId = "prebuilt-invoice"
    };

    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }
}
