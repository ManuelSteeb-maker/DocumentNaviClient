namespace DocumentNavi.Models.Crm;

/// <summary>Request payload used to create a new contact from a party proposal.</summary>
public sealed class CreateDocumentPartyContactDto
{
    /// <summary>Candidate identity from the proposal to accept.</summary>
    public Guid CandidateId { get; set; }

    /// <summary>Extraction row version from the latest party match payload.</summary>
    public string RowVersion { get; set; } = string.Empty;

    /// <summary>Optional contact number assigned by reviewer.</summary>
    public int? ContactNumber { get; set; }

    /// <summary>Contact title.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Contact family name.</summary>
    public string FamilyName { get; set; } = string.Empty;

    /// <summary>Contact given name.</summary>
    public string GivenName { get; set; } = string.Empty;

    /// <summary>Optional company name.</summary>
    public string? CompanyName { get; set; }

    /// <summary>Reviewer-provided contact description.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Optional paymode identity.</summary>
    public string? PaymodeId { get; set; }

    /// <summary>Optional limit identity.</summary>
    public string? LimitId { get; set; }

    /// <summary>Optional IBAN.</summary>
    public string? Iban { get; set; }

    /// <summary>Optional VAT identifier.</summary>
    public string? VatId { get; set; }
}
