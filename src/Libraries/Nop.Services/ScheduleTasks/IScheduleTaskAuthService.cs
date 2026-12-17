namespace Nop.Services.ScheduleTasks;

/// <summary>
/// Authenticates HTTP callbacks that execute schedule tasks
/// </summary>
public partial interface IScheduleTaskAuthService
{
    /// <summary>
    /// Gets the shared secret used to authenticate schedule task callbacks
    /// </summary>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the shared secret, or <c>null</c> when none can be resolved
    /// </returns>
    Task<string> GetSharedSecretAsync();

    /// <summary>
    /// Validates a provided schedule task authentication token
    /// </summary>
    /// <param name="providedToken">Token from the request</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains <c>true</c> when the token matches the expected secret
    /// </returns>
    Task<bool> ValidateTokenAsync(string providedToken);
}
