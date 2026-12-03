using Razor.Components.Common;
using Razor.Components.GenericEdit;

namespace DocumentNavi.Models.Crm.Customer;

/// <summary>
/// Data transfer object used to update a customer address.
/// </summary>
public sealed class EditCustomerAddressModel : EditModelBase, IHasId<Guid>
{
    /// <summary>
    /// Gets or sets the address identifier.
    /// </summary>
    [GridEdit(Visible = false)]
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the Customers Id
    /// </summary>
    [GridEdit(Visible = false)]
    public Guid CustomerId { get; set; }
    /// <summary>
    /// Gets or sets the address type identifier.
    /// </summary>
    [GridEdit(
        DisplayName = "Address Type",
        Size = EditFieldSize.Small,
        ReferenceDataEndpoint = "/api/AddressTypes",
        ReferenceDataDisplayProperty = "key",
        ReferenceDataValueProperty = "id")]
    public Guid AddressTypeId { get; set; }

    /// <summary>
    /// Gets or sets the street.
    /// </summary>
    public string Street { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the house number.
    /// </summary>
    public string HouseNumber { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the optional address line 2.
    /// </summary>
    public string? AddressLine2 { get; set; }

    /// <summary>
    /// Gets or sets the postal code.
    /// </summary>
    public string PostalCode { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the city.
    /// </summary>
    public string City { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the region or state.
    /// </summary>
    public string Region { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the country.
    /// </summary>
    public string Country { get; set; } = string.Empty;

    /// <summary>
    /// Initializes a new instance of the <see cref="EditCustomerAddressModel"/> class with default values.
    /// </summary>
    public EditCustomerAddressModel()
    {
    }
}
