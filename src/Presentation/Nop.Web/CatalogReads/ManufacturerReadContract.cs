using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Services.Catalog;
using Nop.Services.Customers;
using Nop.Services.Localization;
using Nop.Services.Seo;
using ILogger = Nop.Services.Logging.ILogger;

namespace Nop.Web.CatalogReads;

/// <summary>
/// Represents the manufacturer read contract that routes reads to the catalog reads service when enabled
/// </summary>
public partial class ManufacturerReadContract : IManufacturerReadContract
{
    #region Fields

    protected readonly CatalogReadsHttpClient _catalogReadsHttpClient;
    protected readonly CatalogSettings _catalogSettings;
    protected readonly ICustomerService _customerService;
    protected readonly ILocalizationService _localizationService;
    protected readonly ILogger _logger;
    protected readonly IManufacturerService _manufacturerService;
    protected readonly IStoreContext _storeContext;
    protected readonly IUrlRecordService _urlRecordService;
    protected readonly IWorkContext _workContext;

    #endregion

    #region Ctor

    public ManufacturerReadContract(CatalogReadsHttpClient catalogReadsHttpClient,
        CatalogSettings catalogSettings,
        ICustomerService customerService,
        ILocalizationService localizationService,
        ILogger logger,
        IManufacturerService manufacturerService,
        IStoreContext storeContext,
        IUrlRecordService urlRecordService,
        IWorkContext workContext)
    {
        _catalogReadsHttpClient = catalogReadsHttpClient;
        _catalogSettings = catalogSettings;
        _customerService = customerService;
        _localizationService = localizationService;
        _logger = logger;
        _manufacturerService = manufacturerService;
        _storeContext = storeContext;
        _urlRecordService = urlRecordService;
        _workContext = workContext;
    }

    #endregion

    #region Utilities

    /// <summary>
    /// Resolve the request scope from the current request context and settings
    /// </summary>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the request scope
    /// </returns>
    protected virtual async Task<ManufacturerReadRequest> PrepareRequestAsync()
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        var customer = await _workContext.GetCurrentCustomerAsync();
        var roleIds = await _customerService.GetCustomerRoleIdsAsync(customer);
        var language = await _workContext.GetWorkingLanguageAsync();

        return new ManufacturerReadRequest(
            StoreId: _catalogSettings.IgnoreStoreLimitations ? 0 : store.Id,
            RoleIds: roleIds,
            IgnoreAcl: _catalogSettings.IgnoreAcl || roleIds.Length == 0,
            LanguageId: language.Id);
    }

    /// <summary>
    /// Read manufacturers with the .NET reference implementation
    /// </summary>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the manufacturers
    /// </returns>
    protected virtual async Task<ManufacturerReadResult> ReadWithDotNetAsync()
    {
        var currentStore = await _storeContext.GetCurrentStoreAsync();
        var manufacturers = await _manufacturerService.GetAllManufacturersAsync(storeId: currentStore.Id);
        var items = new List<ManufacturerReadItem>(manufacturers.Count);

        foreach (var manufacturer in manufacturers)
        {
            items.Add(new ManufacturerReadItem(
                Id: manufacturer.Id,
                Name: await _localizationService.GetLocalizedAsync(manufacturer, x => x.Name),
                Description: await _localizationService.GetLocalizedAsync(manufacturer, x => x.Description),
                MetaKeywords: await _localizationService.GetLocalizedAsync(manufacturer, x => x.MetaKeywords),
                MetaDescription: await _localizationService.GetLocalizedAsync(manufacturer, x => x.MetaDescription),
                MetaTitle: await _localizationService.GetLocalizedAsync(manufacturer, x => x.MetaTitle),
                SeName: await _urlRecordService.GetSeNameAsync(manufacturer),
                PictureId: manufacturer.PictureId));
        }

        return new ManufacturerReadResult(items, ManufacturerReadBackend.DotNet);
    }

    #endregion

    #region Methods

    /// <summary>
    /// Get published manufacturers visible in the current request context
    /// </summary>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the manufacturers and the reader that answered
    /// </returns>
    public virtual async Task<ManufacturerReadResult> GetManufacturersAsync()
    {
        if (!_catalogSettings.ManufacturersRust)
            return await ReadWithDotNetAsync();

        try
        {
            var items = await _catalogReadsHttpClient.GetManufacturersAsync(await PrepareRequestAsync());

            return new ManufacturerReadResult(items, ManufacturerReadBackend.Rust);
        }
        catch (Exception exception)
        {
            await _logger.WarningAsync($"Catalog reads service failed to serve manufacturers, answering from .NET: {exception.Message}", exception);

            return await ReadWithDotNetAsync();
        }
    }

    #endregion
}
