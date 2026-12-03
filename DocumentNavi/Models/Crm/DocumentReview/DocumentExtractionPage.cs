namespace DocumentNavi.Models.Crm;

/// <summary>Dimensions of an unrotated extraction page in the backend's arbitrary unit.</summary>
public sealed class DocumentExtractionPage
{
    /// <summary>One-based page number.</summary>
    public int PageNumber { get; set; }
    /// <summary>Page width in Unit.</summary>
    public double Width { get; set; }
    /// <summary>Page height in Unit.</summary>
    public double Height { get; set; }
    /// <summary>Backend measurement unit; normalization does not depend on its name.</summary>
    public string Unit { get; set; } = "";
}
