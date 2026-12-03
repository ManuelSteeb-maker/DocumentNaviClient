using Razor.Components.Common;

namespace DocumentNavi.Models.Masterdata.Localization;

/// <summary>
/// Represents the state of an entity in the system, indicating whether it is new, modified, deleted, archived, pending, or active.
/// </summary>
[Flags]
public enum EntityState
{
    /// <summary>The entity has been newly created and not yet persisted.</summary>
    [EnumTranslationKey("Crm.ReadMissingTranslation.EntityState.New")]
    New = 1,
    /// <summary>The entity has been modified since it was last persisted.</summary>
    [EnumTranslationKey("Crm.ReadMissingTranslation.EntityState.Modified")]
    Modified = 2,
    /// <summary>The entity has been soft-deleted.</summary>
    [EnumTranslationKey("Crm.ReadMissingTranslation.EntityState.Deleted")]
    Deleted = 4,
    /// <summary>The entity has been archived and is no longer active.</summary>
    [EnumTranslationKey("Crm.ReadMissingTranslation.EntityState.Archived")]
    Archived = 8,
    /// <summary>The entity is pending processing or approval.</summary>
    [EnumTranslationKey("Crm.ReadMissingTranslation.EntityState.Pending")]
    Pending = 16,
    /// <summary>The entity is active and in use.</summary>
    [EnumTranslationKey("Crm.ReadMissingTranslation.EntityState.Active")]
    Active = 32,
}
