namespace Nop.Web.CatalogReads;

/// <summary>
/// Represents the manufacturer read contract
/// </summary>
public partial interface IManufacturerReadContract
{
    /// <summary>
    /// Get published manufacturers visible in the current request context
    /// </summary>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the manufacturers and the reader that answered
    /// </returns>
    Task<ManufacturerReadResult> GetManufacturersAsync();
}
