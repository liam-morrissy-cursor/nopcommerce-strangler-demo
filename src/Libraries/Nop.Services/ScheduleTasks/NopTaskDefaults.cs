namespace Nop.Services.ScheduleTasks;

/// <summary>
/// Represents default values related to task services
/// </summary>
public static partial class NopTaskDefaults
{
    /// <summary>
    /// Gets a running schedule task path
    /// </summary>
    public static string ScheduleTaskPath => "scheduletask/runtask";

    /// <summary>
    /// Gets the HTTP header name that carries the schedule task shared secret
    /// </summary>
    public static string ScheduleTaskTokenHeaderName => "X-Schedule-Task-Token";

    /// <summary>
    /// Gets the HMAC purpose string used when deriving a schedule task secret from the encryption key
    /// </summary>
    public static string ScheduleTaskAuthPurpose => "Nop.ScheduleTasks.RunTask";
}