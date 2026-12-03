using Razor.Components.Common;
using Razor.Components.GenericGrid;

namespace DocumentNavi.Models.Crm.Customer;

/// <summary>
/// Represents a data transfer object (DTO) for reading customer address information.
/// </summary>
/// <param name="Id">The unique identifier of the customer address.</param>
/// <param name="CustomerId">The unique identifier of the customer.</param>
/// <param name="AddressTypeId">The unique identifier of the address type.</param>
/// <param name="AddressTypeKey">The key of the address type.</param>
/// <param name="AddressTypeDescription">The description of the address type.</param>
/// <param name="Street">The street of the customer address.</param>
/// <param name="HouseNumber">The house number of the customer address.</param>
/// <param name="AddressLine2">The second line of the customer address, if any.</param>
/// <param name="PostalCode">The postal code of the customer address.</param>
/// <param name="City">The city of the customer address.</param>
/// <param name="Region">The region or state of the customer address.</param>
/// <param name="Country">The country of the customer address.</param>
/// <param name="IsDeleted">Indicates whether the customer address has been soft-deleted.</param>
/// <param name="Comment">An optional comment about the customer address.</param>
public sealed record ReadCustomerAddressDto(
    [GridColumn(Visible = false)]
    Guid Id,
    [GridColumn(Visible = false)]
    Guid CustomerId,
    [GridColumn(Visible = false)]
    Guid AddressTypeId,
    [GridColumn(DisplayName = "Crm.ReadCustomerAddressDto.AddressTypeKey", Width = 450)]
    string AddressTypeKey,
    [GridColumn(DisplayName = "Crm.ReadCustomerAddressDto.AddressTypeDescription", Width = 150)]
    string AddressTypeDescription,
    [GridColumn(DisplayName = "Crm.ReadCustomerAddressDto.Street", Width = 150)]
    string Street,
    [GridColumn(DisplayName = "Crm.ReadCustomerAddressDto.HouseNumber", Width = 150)]
    string HouseNumber,
    [GridColumn(DisplayName = "Crm.ReadCustomerAddressDto.AddressLine2", Width = 150)]
    string? AddressLine2,
    [GridColumn(DisplayName = "Crm.ReadCustomerAddressDto.PostalCode", Width = 150)]
    string PostalCode,
    [GridColumn(DisplayName = "Crm.ReadCustomerAddressDto.City", Width = 150)]
    string City,
    [GridColumn(DisplayName = "Crm.ReadCustomerAddressDto.Region", Width = 150)]
    string Region,
    [GridColumn(DisplayName = "Crm.ReadCustomerAddressDto.Country", Width = 150)]
    string Country,
    [GridColumn(Visible = false)]
    bool IsDeleted,
    [GridColumn(DisplayName = "Crm.ReadCustomerAddressDto.Comment", Width = 250)]
    string Comment
) : IHasId<Guid>;
