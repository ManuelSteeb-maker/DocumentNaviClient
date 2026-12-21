namespace DocumentNavi.Models.Crm;

/// <summary>
/// Specifies the outcome of a document classification operation.
/// </summary>
/// <remarks>The outcome identifies whether a supported category was selected, no category could be selected,
/// evidence was ambiguous, or the document contained multiple document families.</remarks>
public enum DocumentClassificationOutcome
{
    /// <summary>
    /// A supported and sufficiently evidenced approved category is selected.
    /// </summary>
    Known = 0,

    /// <summary>
    /// No supported category can be selected and classification abstains.
    /// </summary>
    Unknown = 1,

    /// <summary>
    /// Multiple competing categories or insufficient evidence prevent a decisive selection.
    /// </summary>
    Ambiguous = 2,

    /// <summary>
    /// The document appears to contain multiple families and must be reviewed.
    /// </summary>
    Mixed = 3
}
