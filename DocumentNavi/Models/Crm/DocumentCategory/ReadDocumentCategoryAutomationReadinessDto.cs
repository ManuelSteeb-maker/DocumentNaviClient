namespace DocumentNavi.Models.Crm;

/// <summary>Automation readiness metrics for a document category cohort.</summary>
public sealed class ReadDocumentCategoryAutomationReadinessDto
{
    /// <summary>Cohort identifier used for readiness aggregation.</summary>
    public string CohortKey { get; set; } = string.Empty;

    /// <summary>Number of distinct human-reviewed documents in the cohort.</summary>
    public int DistinctHumanReviewedDocuments { get; set; }

    /// <summary>Number of documents approved without any changes.</summary>
    public int ApprovedUnchangedDocuments { get; set; }

    /// <summary>Number of documents approved after field corrections.</summary>
    public int ApprovedWithFieldCorrections { get; set; }

    /// <summary>Number of documents approved after category corrections.</summary>
    public int ApprovedWithCategoryCorrections { get; set; }

    /// <summary>Number of rejected documents counted as relevant for readiness.</summary>
    public int RelevantRejectedDocuments { get; set; }

    /// <summary>Number of duplicate rejections excluded from readiness.</summary>
    public int ExcludedDuplicateRejections { get; set; }

    /// <summary>Observed acceptance rate in the cohort.</summary>
    public decimal AcceptanceRate { get; set; }

    /// <summary>Required sample size to become ready.</summary>
    public int RequiredSampleSize { get; set; }

    /// <summary>Required acceptance rate to become ready.</summary>
    public decimal RequiredAcceptanceRate { get; set; }

    /// <summary>Whether the category is ready for automation enablement.</summary>
    public bool IsReady { get; set; }
}
