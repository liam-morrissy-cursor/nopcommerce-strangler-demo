using System.Security.Cryptography;
using System.Text;
using Nop.Core.Configuration;
using Nop.Core.Domain.Security;
using Nop.Services.Configuration;

namespace Nop.Services.ScheduleTasks;

/// <summary>
/// Authenticates HTTP callbacks that execute schedule tasks
/// </summary>
public partial class ScheduleTaskAuthService : IScheduleTaskAuthService
{
    #region Fields

    protected readonly AppSettings _appSettings;
    protected readonly ISettingService _settingService;

    #endregion

    #region Ctor

    public ScheduleTaskAuthService(AppSettings appSettings,
        ISettingService settingService)
    {
        _appSettings = appSettings;
        _settingService = settingService;
    }

    #endregion

    #region Utilities

    /// <summary>
    /// Derives a stable secret from the store encryption key when no explicit token is configured
    /// </summary>
    protected virtual string DeriveSecretFromEncryptionKey(string encryptionKey)
    {
        if (string.IsNullOrEmpty(encryptionKey))
            return null;

        var keyBytes = Encoding.UTF8.GetBytes(encryptionKey);
        var purposeBytes = Encoding.UTF8.GetBytes(NopTaskDefaults.ScheduleTaskAuthPurpose);

        return Convert.ToHexString(HMACSHA256.HashData(keyBytes, purposeBytes));
    }

    #endregion

    #region Methods

    /// <summary>
    /// Gets the shared secret used to authenticate schedule task callbacks
    /// </summary>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the shared secret, or <c>null</c> when none can be resolved
    /// </returns>
    public virtual async Task<string> GetSharedSecretAsync()
    {
        var configured = _appSettings.Get<CommonConfig>().ScheduleTaskAuthToken;
        if (!string.IsNullOrWhiteSpace(configured))
            return configured.Trim();

        var securitySettings = await _settingService.LoadSettingAsync<SecuritySettings>();
        return DeriveSecretFromEncryptionKey(securitySettings?.EncryptionKey);
    }

    /// <summary>
    /// Validates a provided schedule task authentication token
    /// </summary>
    /// <param name="providedToken">Token from the request</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains <c>true</c> when the token matches the expected secret
    /// </returns>
    public virtual async Task<bool> ValidateTokenAsync(string providedToken)
    {
        if (string.IsNullOrEmpty(providedToken))
            return false;

        var expected = await GetSharedSecretAsync();
        if (string.IsNullOrEmpty(expected))
            return false;

        var providedBytes = Encoding.UTF8.GetBytes(providedToken);
        var expectedBytes = Encoding.UTF8.GetBytes(expected);

        return providedBytes.Length == expectedBytes.Length
            && CryptographicOperations.FixedTimeEquals(providedBytes, expectedBytes);
    }

    #endregion
}
