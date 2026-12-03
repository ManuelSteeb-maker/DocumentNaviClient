using Razor.Components.Common;
using Razor.Components.GenericGrid;

namespace DocumentNavi.Models.Crm.Customer;

/// <summary>
/// Data transfer object representing an extended customer for read operations, including additional properties such as LimitValue and Key.
/// </summary>
/// <param name="Id"></param>
/// <param name="CustomerNumber">The customer's number.</param>
/// <param name="Title"></param>
/// <param name="Description"></param>
/// <param name="FamilyName"></param>
/// <param name="GivenName"></param>
/// <param name="CompanyName"></param>
/// <param name="LimitValue"></param>
/// <param name="Key"></param>
/// <param name="IsActive"></param>
public sealed record ExtendedCustomerDto(
    [GridColumn(Visible = false)]
    Guid? Id,
    [GridColumn(Width = 120, DisplayName = "Crm.ExtendedCustomerDto.CustomerNumber")]
    int CustomerNumber,
    [GridColumn(Width = 120, DisplayName = "Crm.ExtendedCustomerDto.Title")]
    string Title,
    [GridColumn(Width = 200, DisplayName = "Crm.ExtendedCustomerDto.FamilyName")]
    string? FamilyName,
    [GridColumn(Width = 200, DisplayName = "Crm.ExtendedCustomerDto.GivenName")]
    string GivenName,
    [GridColumn(Width = 200, DisplayName = "Crm.ExtendedCustomerDto.CompanyName")]
    string CompanyName,
    [GridColumn(Width = 0, DisplayName = "Crm.ExtendedCustomerDto.Description")]
    string? Description,
    [GridColumn(Width = 200, DisplayName = "Crm.ExtendedCustomerDto.PaymodeKey")]
    string? Key,
    [GridColumn(Width = 180, DisplayName = "Crm.ExtendedCustomerDto.LimitValue")]
    decimal? LimitValue,
    [GridColumn(Width = 140, DisplayName = "Crm.ExtendedCustomerDto.IsActive")]
    bool IsActive
) : IHasId<Guid?>;
