namespace DocumentNavi.Models.Crm;

/// <summary>Flat alternating X/Y polygon coordinates in the matching page's unit.</summary>
public sealed class DocumentFieldRegion
{
    /// <summary>One-based page number.</summary>
    public int PageNumber { get; set; }
    /// <summary>Alternating X and Y coordinates.</summary>
    public List<double> Polygon { get; set; } = [];
}
