using Razor.Components.Common;
using Razor.Components.GenericEdit;
using System.ComponentModel.DataAnnotations;

namespace DocumentNavi.Models.Crm.Contact;

/// <summary>
/// Edit model for contact form. Used by GenericEdit for creating and updating contacts.
/// Unlike ReadContactDto, this is a mutable class suitable for form binding.
/// </summary>
public class ContactEditModel : EditModelBase, IHasId<Guid>
{
    /// <summary>
    /// The unique identifier of the contact.
    /// </summary>
    [GridEdit(Visible = false)]
    public Guid Id { get; init; }

    /// <summary>
    /// The contact's number (required).
    /// </summary>
    [Required]
    [GridEdit(DisplayName = "Crm.ContactEditModel.ContactNumber", Required = true, Size = EditFieldSize.Small)]
    public int? ContactNumber { get; set; }

    /// <summary>
    /// The title of the contact.
    /// </summary>
    [GridEdit(DisplayName = "Crm.ContactEditModel.Title", Size = EditFieldSize.Small)]
    public string? Title { get; set; }

    /// <summary>
    /// The family name of the contact.
    /// </summary>
    [GridEdit(DisplayName = "Crm.ContactEditModel.FamilyName", Size = EditFieldSize.Small)]
    public string? FamilyName { get; set; }

    /// <summary>
    /// The given name of the contact.
    /// </summary>
    [GridEdit(DisplayName = "Crm.ContactEditModel.GivenName", Size = EditFieldSize.Small)]
    public string? GivenName { get; set; }

    /// <summary>
    /// The company name of the contact.
    /// </summary>
    [GridEdit(DisplayName = "Crm.ContactEditModel.CompanyName", Size = EditFieldSize.Small)]
    public string? CompanyName { get; set; }

    /// <summary>
    /// The contact's street address.
    /// </summary>
    [GridEdit(DisplayName = "Crm.ContactEditModel.Description", Size = EditFieldSize.Medium)]
    public string? Description { get; set; }

    /// <summary>
    /// A description of the contact.
    /// </summary>
    [GridEdit(DisplayName = "Crm.ContactEditModel.Comment", Size = EditFieldSize.Large)]
    public string? Comment { get; set; }

    /// <summary>
    /// Indicates whether the contact is active.
    /// </summary>
    [GridEdit(DisplayName = "Crm.ContactEditModel.Active", Size = EditFieldSize.Small)]
    public bool IsActive { get; set; }

    /// <summary>
    /// The date and time when the contact was created.
    /// </summary>
    [GridEdit(DisplayName = "Crm.ContactEditModel.CreateAt", Size = EditFieldSize.Small)]
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Returns a string representation of the contact, combining the contact number, family name, given name, and title.
    /// </summary>
    /// <returns></returns>
    public override string ToString()
    {
        return ContactNumber + $"{FamilyName + " " + GivenName}" + " (" + Title + ")";
    }

}
