using ExpenseFlow.Application.Features.PushNotification.Command.SendTest;
using ExpenseFlow.Domain.Base;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseFlow.Api.Controllers.Dashboard
{
    [Route("api/Dashboard/[controller]/[action]")]
    [ApiController]
    public class DashboardNotificationController(ISender sender) : ControllerBase
    {
        [HttpPost]
        public async Task<IActionResult> SendTestNotification(
            [FromBody] SendTestNotificationCommand.Request request)
        {
            var result = await sender.Send(request);
            return result.GetResult();
        }
    }
}