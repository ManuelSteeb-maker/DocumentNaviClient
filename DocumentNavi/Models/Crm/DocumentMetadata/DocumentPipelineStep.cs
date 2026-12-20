namespace DocumentNavi.Models.Crm;

/// <summary>
/// Specifies the stages in a document processing pipeline.
/// </summary>
public enum DocumentPipelineStep
{
    /// <summary>Recognizes document text.</summary>
    Ocr,
    /// <summary>Determines the document category.</summary>
    Classification,
    /// <summary>Extracts structured document fields.</summary>
    Analysis
}
