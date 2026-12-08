using Newtonsoft.Json;

namespace Nop.Web.CatalogReads;

/// <summary>
/// Represents a published manufacturer with its localized fields, slug, and picture identifier
/// </summary>
/// <param name="Id">Manufacturer identifier</param>
/// <param name="Name">Localized manufacturer name</param>
/// <param name="Description">Localized manufacturer description</param>
/// <param name="MetaKeywords">Localized meta keywords</param>
/// <param name="MetaDescription">Localized meta description</param>
/// <param name="MetaTitle">Localized meta title</param>
/// <param name="SeName">Search engine friendly name (slug)</param>
/// <param name="PictureId">Picture identifier</param>
public partial record ManufacturerReadItem(
    [property: JsonProperty("id", Required = Required.Always)] int Id,
    [property: JsonProperty("name", Required = Required.Always)] string Name,
    [property: JsonProperty("description", Required = Required.AllowNull)] string Description,
    [property: JsonProperty("metaKeywords", Required = Required.AllowNull)] string MetaKeywords,
    [property: JsonProperty("metaDescription", Required = Required.AllowNull)] string MetaDescription,
    [property: JsonProperty("metaTitle", Required = Required.AllowNull)] string MetaTitle,
    [property: JsonProperty("seName", Required = Required.Always)] string SeName,
    [property: JsonProperty("pictureId", Required = Required.Always)] int PictureId);
