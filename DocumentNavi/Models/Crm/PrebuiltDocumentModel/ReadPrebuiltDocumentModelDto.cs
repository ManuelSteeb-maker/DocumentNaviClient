using Razor.Components.Common;
using Razor.Components.GenericGrid;
using DocumentNavi.Models.Masterdata.Localization;

namespace DocumentNavi.Models.Crm;

/// <summary>Read model of a prebuilt Document Intelligence model, mirrors the backend ReadPrebuiltDocumentModelDto.</summary>
public sealed class ReadPrebuiltDocumentModelDto : IHasId<Guid>
{
    /// <summary>Stable model entry identifier.</summary>
    [GridColumn(Visible = false)]
    public Guid Id { get; set; }

    /// <summary>Document Intelligence model identifier, for example prebuilt-invoice.</summary>
    [GridColumn(DisplayName = "PrebuiltDocumentModel.ModelId")]
    public string ModelId { get; set; } = string.Empty;

    /// <summary>Description of the document types this model is built for.</summary>
    [GridColumn(DisplayName = "PrebuiltDocumentModel.Description")]
    public string Description { get; set; } = string.Empty;

    /// <summary>Whether the model can be selected for classification and analysis.</summary>
    [GridColumn(DisplayName = "PrebuiltDocumentModel.IsActive")]
    public bool IsActive { get; set; }

    /// <summary>Whether the model is deleted.</summary>
    [GridColumn(DisplayName = "PrebuiltDocumentModel.IsDeleted")]
    public bool IsDeleted { get; set; }

    /// <summary>Comment for the model </summary>
    [GridColumn(DisplayName = "PrebuiltDocumentModel.Comment")]
    public string Comment { get; set; } = string.Empty;

    /// <summary> Gets or sets the current state of the entity. </summary>
    [GridColumn(DisplayName = "PrebuiltDocumentModel.State")]
    public EntityState State { get; set; }
}
