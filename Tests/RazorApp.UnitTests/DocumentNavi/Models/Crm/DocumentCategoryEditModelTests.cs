using System.ComponentModel.DataAnnotations;
using DocumentNavi.Models.Crm;

namespace RazorApp.UnitTests.DocumentNavi.Models.Crm;

/// <summary>Tests editable document category fields and their validation boundaries.</summary>
public sealed class DocumentCategoryEditModelTests
{
    /// <summary>Verifies key and name are mandatory, including whitespace-only values.</summary>
    [Theory]
    [InlineData(nameof(DocumentCategoryEditModel.Key), null)]
    [InlineData(nameof(DocumentCategoryEditModel.Key), "")]
    [InlineData(nameof(DocumentCategoryEditModel.Name), null)]
    [InlineData(nameof(DocumentCategoryEditModel.Name), "  ")]
    public void Validation_MissingRequiredField_IsInvalid(string propertyName, string? value)
    {
        var model = CreateValidModel();
        typeof(DocumentCategoryEditModel).GetProperty(propertyName)!.SetValue(model, value);

        Assert.Contains(Validate(model), error => error.MemberNames.Contains(propertyName));
    }

    /// <summary>Verifies the auto-approve threshold is restricted to the 0 to 1 range.</summary>
    [Theory]
    [InlineData(0.0, true)]
    [InlineData(1.0, true)]
    [InlineData(-0.01, false)]
    [InlineData(1.01, false)]
    public void Validation_AutoApproveConfidence_EnforcesRange(double value, bool isValid)
    {
        var model = CreateValidModel();
        model.AutoApproveConfidence = (decimal)value;

        var errors = Validate(model);

        Assert.Equal(isValid, errors.All(error => !error.MemberNames.Contains(nameof(DocumentCategoryEditModel.AutoApproveConfidence))));
    }

    /// <summary>Verifies a model with all required fields is valid.</summary>
    [Fact]
    public void Validation_RequiredFieldsOnly_IsValid()
    {
        Assert.Empty(Validate(CreateValidModel()));
    }

    private static DocumentCategoryEditModel CreateValidModel() => new()
    {
        Key = "INVOICE_INCOMING",
        Name = "Incoming invoice"
    };

    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }
}
