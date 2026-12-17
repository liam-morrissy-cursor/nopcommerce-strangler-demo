using Microsoft.AspNetCore.Mvc;
using Nop.Services.Helpers;
using Nop.Services.ScheduleTasks;

namespace Nop.Web.Controllers;

//do not inherit it from BasePublicController. otherwise a lot of extra action filters will be called
//they can create guest account(s), etc
[AutoValidateAntiforgeryToken]
public partial class ScheduleTaskController : Controller
{
    protected readonly IScheduleTaskAuthService _scheduleTaskAuthService;
    protected readonly IScheduleTaskService _scheduleTaskService;
    protected readonly IScheduleTaskRunner _taskRunner;
    protected readonly IWebHelper _webHelper;

    public ScheduleTaskController(IScheduleTaskAuthService scheduleTaskAuthService,
        IScheduleTaskService scheduleTaskService,
        IScheduleTaskRunner taskRunner,
        IWebHelper webHelper)
    {
        _scheduleTaskAuthService = scheduleTaskAuthService;
        _scheduleTaskService = scheduleTaskService;
        _taskRunner = taskRunner;
        _webHelper = webHelper;
    }

    [HttpPost]
    // Antiforgery cannot be used for the in-process scheduler callback; authentication
    // is enforced via shared secret header (or loopback) instead.
    [IgnoreAntiforgeryToken]
    public virtual async Task<IActionResult> RunTask(string taskType)
    {
        var providedToken = Request.Headers[NopTaskDefaults.ScheduleTaskTokenHeaderName].FirstOrDefault();
        var tokenValid = await _scheduleTaskAuthService.ValidateTokenAsync(providedToken);
        var isLocal = _webHelper.IsLocalRequest(Request);

        if (!tokenValid && !isLocal)
            return Unauthorized();

        var scheduleTask = await _scheduleTaskService.GetTaskByTypeAsync(taskType);
        if (scheduleTask == null)
            //schedule task cannot be loaded
            return NoContent();

        await _taskRunner.ExecuteAsync(scheduleTask);

        return NoContent();
    }
}
