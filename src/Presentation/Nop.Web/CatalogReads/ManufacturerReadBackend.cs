namespace Nop.Web.CatalogReads;

/// <summary>
/// Represents the reader that answered a manufacturer read
/// </summary>
public enum ManufacturerReadBackend
{
    /// <summary>
    /// The .NET reference implementation
    /// </summary>
    DotNet,

    /// <summary>
    /// The catalog reads service
    /// </summary>
    Rust
}
