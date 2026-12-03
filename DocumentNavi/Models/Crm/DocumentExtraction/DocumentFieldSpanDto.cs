namespace DocumentNavi.Models.Crm;

/// <summary>UTF-16 span offset and length within extraction AnalysisContent.</summary>
public sealed class DocumentFieldSpanDto
{
    /// <summary>Zero-based UTF-16 offset.</summary>
    public int Offset { get; set; }

    /// <summary>UTF-16 span length.</summary>
    public int Length { get; set; }
}
