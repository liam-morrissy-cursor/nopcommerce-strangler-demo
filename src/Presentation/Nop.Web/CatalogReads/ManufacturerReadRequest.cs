namespace Nop.Web.CatalogReads;

/// <summary>
/// Represents the request scope the catalog reads service filters manufacturers by
/// </summary>
/// <param name="StoreId">Store identifier; 0 means no store restriction</param>
/// <param name="RoleIds">Customer role identifiers for ACL</param>
/// <param name="IgnoreAcl">A value indicating whether to skip the ACL filter</param>
/// <param name="LanguageId">Working language identifier</param>
public partial record ManufacturerReadRequest(int StoreId, IList<int> RoleIds, bool IgnoreAcl, int LanguageId);
