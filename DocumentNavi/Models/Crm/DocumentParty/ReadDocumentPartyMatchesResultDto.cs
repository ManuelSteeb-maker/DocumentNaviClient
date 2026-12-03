namespace DocumentNavi.Models.Crm;

/// <summary>Party-match candidate result for one document extraction run.</summary>
public sealed class ReadDocumentPartyMatchesResultDto
{
    /// <summary>Document identity.</summary>
    public Guid DocumentId { get; set; }

    /// <summary>Extraction identity.</summary>
    public Guid ExtractionId { get; set; }

    /// <summary>Extraction run number.</summary>
    public int RunNumber { get; set; }

    /// <summary>Source content version used for matching.</summary>
    public string SourceContentVersion { get; set; } = string.Empty;

    /// <summary>Extraction row version required for decision submission.</summary>
    public string RowVersion { get; set; } = string.Empty;

    /// <summary>Party match candidates.</summary>
    public List<ReadDocumentPartyMatchDto> Matches { get; set; } = [];

    /// <summary>Unmatched party proposals that can be accepted as new customers.</summary>
    public List<ReadDocumentPartyNewCustomerProposalDto> NewCustomerProposals { get; set; } = [];
}
