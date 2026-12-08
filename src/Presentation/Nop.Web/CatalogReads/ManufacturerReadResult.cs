namespace Nop.Web.CatalogReads;

/// <summary>
/// Represents the result of a manufacturer read
/// </summary>
/// <param name="Items">Manufacturers in their final order</param>
/// <param name="Backend">Reader that answered</param>
public partial record ManufacturerReadResult(IList<ManufacturerReadItem> Items, ManufacturerReadBackend Backend);
