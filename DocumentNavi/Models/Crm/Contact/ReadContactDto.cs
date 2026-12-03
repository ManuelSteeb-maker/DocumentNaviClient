using Razor.Components.Common;
using Razor.Components.GenericGrid;

namespace DocumentNavi.Models.Crm.Contact;

/// <summary>
/// Data transfer object representing an extended contact for read operations, including additional properties such as LimitValue and Key.
/// </summary>
/// <param name="Id"></param>
/// <param name="ContactNumber">The contact's number.</param>
/// <param name="Title"></param>
/// <param name="Description"></param>
/// <param name="FamilyName"></param>
/// <param name="GivenName"></param>
/// <param name="CompanyName"></param>
/// <param name="IsActive"></param>
public sealed record ReadContactDto(
    [GridColumn(Visible = false)]
    Guid? Id,
    [GridColumn(Width = 120, DisplayName = "Crm.ReadContactDto.ContactNumber")]
    int ContactNumber,
    [GridColumn(Width = 120, DisplayName = "Crm.ReadContactDto.Title")]
    string Title,
    [GridColumn(Width = 200, DisplayName = "Crm.ReadContactDto.FamilyName")]
    string? FamilyName,
    [GridColumn(Width = 200, DisplayName = "Crm.ReadContactDto.GivenName")]
    string GivenName,
    [GridColumn(Width = 200, DisplayName = "Crm.ReadContactDto.CompanyName")]
    string CompanyName,
    [GridColumn(Width = 0, DisplayName = "Crm.ReadContactDto.Description")]
    string? Description,
    [GridColumn(Width = 140, DisplayName = "Crm.ReadContactDto.IsActive")]
    bool IsActive
) : IHasId<Guid?>;
