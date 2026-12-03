namespace DocumentNavi.Models.Crm;

/// <summary>Automation mode of a document category.</summary>
public enum DocumentCategoryAutomationMode
{
    /// <summary>Automation is disabled for this category.</summary>
    Off = 0,

    /// <summary>Automation signals are collected but no automatic decisions are executed.</summary>
    Learning = 1,

    /// <summary>Automation is active and can make automatic decisions.</summary>
    On = 2
}
