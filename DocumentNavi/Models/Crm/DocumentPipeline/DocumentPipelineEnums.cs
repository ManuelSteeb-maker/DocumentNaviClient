namespace DocumentNavi.Models.Crm;

/// <summary>Backend processing stages, serialized as an integer.</summary>
public enum DocumentProcessingStep
{
    /// <summary>Text recognition.</summary>
    Ocr,
    /// <summary>Category classification.</summary>
    Classification,
    /// <summary>Field analysis.</summary>
    Analysis
}

/// <summary>Backend stage execution state, serialized as an integer.</summary>
public enum DocumentProcessingStepState
{
    /// <summary>Execution is active.</summary>
    Running,
    /// <summary>Execution succeeded.</summary>
    Succeeded,
    /// <summary>Execution completed with warnings.</summary>
    Warning,
    /// <summary>Execution failed.</summary>
    Failed,
    /// <summary>Execution was skipped.</summary>
    Skipped
}

/// <summary>Backend aggregate pipeline state, serialized as an integer.</summary>
public enum DocumentPipelineState
{
    /// <summary>The pipeline has not started.</summary>
    Pending,
    /// <summary>The pipeline is running.</summary>
    Running,
    /// <summary>The pipeline completed successfully.</summary>
    Succeeded,
    /// <summary>The pipeline completed with a warning.</summary>
    Warning,
    /// <summary>The pipeline failed.</summary>
    Failed
}

/// <summary>Backend field group, serialized as an integer.</summary>
public enum DocumentFieldGroup
{
    /// <summary>Parties involved in the document.</summary>
    Parties,
    /// <summary>Document-level metadata.</summary>
    Document,
    /// <summary>Monetary amounts.</summary>
    Amounts,
    /// <summary>Payment details.</summary>
    Payment,
    /// <summary>Line items.</summary>
    Items,
    /// <summary>Fields without a configured group.</summary>
    Other
}

/// <summary>Backend field value kind, serialized as an integer.</summary>
public enum DocumentFieldValueKind
{
    /// <summary>Free text.</summary>
    Text,
    /// <summary>Date value.</summary>
    Date,
    /// <summary>Currency value.</summary>
    Currency,
    /// <summary>Numeric value.</summary>
    Number,
    /// <summary>International bank account number.</summary>
    Iban,
    /// <summary>Postal address.</summary>
    Address
}
