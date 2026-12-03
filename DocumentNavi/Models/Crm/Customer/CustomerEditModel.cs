using Razor.Components.Common;
using Razor.Components.GenericEdit;
using System.ComponentModel.DataAnnotations;

namespace DocumentNavi.Models.Crm.Customer;

/// <summary>
/// Edit model for customer form. Used by GenericEdit for creating and updating customers.
/// Unlike ExtendedCustomerDto, this is a mutable class suitable for form binding.
/// </summary>
public class CustomerEditModel : EditModelBase, IHasId<Guid>
{
    /// <summary>
    /// The unique identifier of the customer.
    /// </summary>
    [GridEdit(Visible = false)]
    public Guid Id { get; init; }

    /// <summary>
    /// The customer's name (required).
    /// </summary>
    [Required]
    [GridEdit(DisplayName = "Crm.CustomerEditModel.CustomerNumber", Required = true, Size = EditFieldSize.Small)]
    public int? CustomerNumber { get; set; }

    /// <summary>
    /// The city where the customer is located.
    /// </summary>
    [GridEdit(DisplayName = "Crm.CustomerEditModel.Title", Size = EditFieldSize.Small)]
    public string? Title { get; set; }

    /// <summary>
    /// The region or state where the customer is located.
    /// </summary>
    [GridEdit(DisplayName = "Crm.CustomerEditModel.FamilyName", Size = EditFieldSize.Small)]
    public string? FamilyName { get; set; }

    /// <summary>
    /// The postal code of the customer's location.
    /// </summary>
    [GridEdit(DisplayName = "Crm.CustomerEditModel.GivenName", Size = EditFieldSize.Small)]
    public string? GivenName { get; set; }

    /// <summary>
    /// The country where the customer is located.
    /// </summary>
    [GridEdit(DisplayName = "Crm.CustomerEditModel.CompanyName", Size = EditFieldSize.Small)]
    public string? CompanyName { get; set; }

    /// <summary>
    /// The customer's street address.
    /// </summary>
    [GridEdit(DisplayName = "Crm.CustomerEditModel.Description", Size = EditFieldSize.Medium)]
    public string? Description { get; set; }

    /// <summary>
    /// A description of the customer.
    /// </summary>
    [GridEdit(DisplayName = "Crm.CustomerEditModel.Comment", Size = EditFieldSize.Large)]
    public string? Comment { get; set; }

    /// <summary>
    /// The credit limit value for the customer.
    /// </summary>
    [GridEdit(DisplayName = "Crm.CustomerEditModel.LimitValue", Size = EditFieldSize.Small)]
    public decimal? LimitValue { get; set; }

    /// <summary>
    /// Indicates whether the customer is active.
    /// </summary>
    [GridEdit(DisplayName = "Crm.CustomerEditModel.Active", Size = EditFieldSize.Small)]
    public bool IsActive { get; set; }

    /// <summary>
    /// The date and time when the customer was created.
    /// </summary>
    [GridEdit(DisplayName = "Crm.CustomerEditModel.CreateAt", Size = EditFieldSize.Small)]
    public DateTime CreatedAt { get; set; }
    /// <summary>
    /// The payment mode ID for this customer.
    /// Maps to PayMode reference data via the API endpoint.
    /// </summary>
    [GridEdit(
         DisplayName = "Payment Mode",
         Size = EditFieldSize.Small,
         ReferenceDataEndpoint = "api/Paymode",
         ReferenceDataDisplayProperty = "key",
         ReferenceDataValueProperty = "id",
         TranslateDisplay = true)]
    public Guid? PaymodeId { get; set; }

    /// <summary>
    /// Returns a string representation of the customer, combining the customer number, family name, given name, and title.
    /// </summary>
    /// <returns></returns>
    public override string ToString()
    {
        return CustomerNumber + $"{FamilyName + " " + GivenName}" + " (" + Title + ")";
    }

}
