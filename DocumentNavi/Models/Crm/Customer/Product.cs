using Razor.Components.Common;
using Razor.Components.GenericCarousel;

namespace DocumentNavi.Models.Crm.Customer;

/// <summary>
/// Represents a product in the CRM system.
/// </summary>
public class Product : IHasId<Guid>
{
    /// <summary>
    ///  Gets or sets the unique identifier for the product.
    /// </summary>
    public Guid Id { get; set; }
    /// <summary>
    /// Gets or sets the name of the product.
    /// </summary>
    [CarouselDescription(DisplayName = "Product.Name", Format = "{0:C}")]
    public string Name { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets the value of the product.
    /// </summary>
    [CarouselDescription(DisplayName = "Product.Price", Format = "{0:B}")]
    public int Value { get; set; }
    /// <summary>
    /// Gets or sets the description of the product.
    /// </summary>
    [CarouselDescription(DisplayName = "Product.Price", Format = "{0:B}")]
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// The image of the product
    /// </summary>
    [CarouselImage(AltText = "Fehlt", DisplayName = "Product.Image", MimeType = "png", Order = 1)]
    public string ImagePath { get; set; } = string.Empty;
    /// <summary>
    /// The image of the product
    /// </summary>
    [CarouselImage(AltText = "Fehlt", DisplayName = "Product.Image", MimeType = "png", Order = 1)]
    public string ImagePath2 { get; set; } = string.Empty;
    /// <summary>
    /// The image of the product
    /// </summary>
    [CarouselImage(AltText = "Fehlt", DisplayName = "Product.Image", MimeType = "png", Order = 1)]
    public string ImagePath3 { get; set; } = string.Empty;
    /// <summary>
    /// The image of the product
    /// </summary>
    [CarouselImage(AltText = "Fehlt", DisplayName = "Product.Image", MimeType = "png", Order = 1)]
    public string ImagePath4 { get; set; } = string.Empty;
}
