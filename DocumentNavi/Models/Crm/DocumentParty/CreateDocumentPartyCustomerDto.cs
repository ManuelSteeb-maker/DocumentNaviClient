namespace DocumentNavi.Models.Crm;

/// <summary>Request payload used to create a new customer from a party proposal.</summary>
public sealed class CreateDocumentPartyCustomerDto
{
    /// <summary>Candidate identity from the proposal to accept.</summary>
    public Guid CandidateId { get; set; }

    /// <summary>Extraction row version from the latest party match payload.</summary>
    public string RowVersion { get; set; } = string.Empty;

    /// <summary>Optional customer number assigned by reviewer.</summary>
    public int? CustomerNumber { get; set; }

    /// <summary>Customer title.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Customer family name.</summary>
    public string FamilyName { get; set; } = string.Empty;

    /// <summary>Customer given name.</summary>
    public string GivenName { get; set; } = string.Empty;

    /// <summary>Optional company name.</summary>
    public string? CompanyName { get; set; }

    /// <summary>Reviewer-provided customer description.</summary>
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
