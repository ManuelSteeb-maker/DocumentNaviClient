using Razor.Components.Common;
using Razor.Components.GenericGrid;

namespace DocumentNavi.Models.Crm.Contact;

/// <summary>
/// Represents a data transfer object (DTO) for reading contact address information.
/// </summary>
/// <param name="Id">The unique identifier of the contact address.</param>
/// <param name="ContactId">The unique identifier of the contact.</param>
/// <param name="AddressTypeId">The unique identifier of the address type.</param>
/// <param name="AddressTypeKey">The key of the address type.</param>
/// <param name="AddressTypeDescription">The description of the address type.</param>
/// <param name="Street">The street of the contact address.</param>
/// <param name="HouseNumber">The house number of the contact address.</param>
/// <param name="AddressLine2">The second line of the contact address, if any.</param>
/// <param name="PostalCode">The postal code of the contact address.</param>
/// <param name="City">The city of the contact address.</param>
/// <param name="Region">The region or state of the contact address.</param>
/// <param name="Country">The country of the contact address.</param>
/// <param name="IsDeleted">Indicates whether the contact address has been soft-deleted.</param>
/// <param name="Comment">An optional comment about the contact address.</param>
public sealed record ReadContactAddressDto(
    [GridColumn(Visible = false)]
    Guid Id,
    [GridColumn(Visible = false)]
    Guid ContactId,
    [GridColumn(Visible = false)]
    Guid AddressTypeId,
    [GridColumn(DisplayName = "Crm.ReadContactAddressDto.AddressTypeKey", Width = 450)]
    string AddressTypeKey,
    [GridColumn(DisplayName = "Crm.ReadContactAddressDto.AddressTypeDescription", Width = 150)]
    string AddressTypeDescription,
    [GridColumn(DisplayName = "Crm.ReadContactAddressDto.Street", Width = 150)]
    string Street,
    [GridColumn(DisplayName = "Crm.ReadContactAddressDto.HouseNumber", Width = 150)]
    string HouseNumber,
    [GridColumn(DisplayName = "Crm.ReadContactAddressDto.AddressLine2", Width = 150)]
    string? AddressLine2,
    [GridColumn(DisplayName = "Crm.ReadContactAddressDto.PostalCode", Width = 150)]
    string PostalCode,
    [GridColumn(DisplayName = "Crm.ReadContactAddressDto.City", Width = 150)]
    string City,
    [GridColumn(DisplayName = "Crm.ReadContactAddressDto.Region", Width = 150)]
    string Region,
    [GridColumn(DisplayName = "Crm.ReadContactAddressDto.Country", Width = 150)]
    string Country,
    [GridColumn(Visible = false)]
    bool IsDeleted,
    [GridColumn(DisplayName = "Crm.ReadContactAddressDto.Comment", Width = 250)]
    string Comment
) : IHasId<Guid>;
