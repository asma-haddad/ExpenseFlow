using ExpenseFlow.Api.Authorization;
using ExpenseFlow.Application.Features.Expense.Command.Add;
using ExpenseFlow.Application.Features.Expense.Command.ChangeExpenseStatus;
using ExpenseFlow.Application.Features.Expense.Query.GetAll;
using ExpenseFlow.Application.Features.Expense.Query.GetExpenseSummary;
using ExpenseFlow.Domain.Base;
using ExpenseFlow.Domain.Base.Dto;
using ExpenseFlow.Domain.Shared.Enum;
using MediatR;
using Microsoft.AspNetCore.Mvc;
namespace ExpenseFlow.Api.Controllers.Dashboard
{
    [Route("api/Dashboard/[controller]/[action]")]
    [ApiController]
    public class DashboardExpenseController(ISender sender) : ControllerBase
    {
        [HttpGet]
        [DashboardAuthorized(
        PermissionType.ExpenseViewOwn,
        PermissionType.ExpenseViewDepartment,
        PermissionType.ExpenseViewAll)]
        [Produces(typeof(GetAllDataResponse<GetAllExpenseQuery.Response>))]
        public async Task<IActionResult> GetAllExpense([FromQuery] GetAllExpenseQuery.Request request)
        {
            var result = await sender.Send(request);
            return result.GetResult();
        }
        [HttpGet]
        [DashboardAuthorized(
         PermissionType.ExpenseViewAll,
         PermissionType.ExpenseViewDepartment,
         PermissionType.ExpenseFinanceApprove)]
        [Produces(typeof(GetExpenseSummaryQuery.Response))]
        public async Task<IActionResult> GetExpenseSummary(
         [FromQuery] GetExpenseSummaryQuery.Request request,
         CancellationToken cancellationToken)
        {
            var result = await sender.Send(request, cancellationToken);
            return result.GetResult();
        }
        [HttpPost]
        // [Produces(typeof(GetAllDataResponse<GetAllUserQuery.Response>))]
        [DashboardAuthorized((PermissionType.AddExpense))]
        public async Task<IActionResult> AddExpense([FromBody] AddExpenseCommand.Request request)
        {
            var result = await sender.Send(request);
            return result.GetResult();
        }
        [HttpPut]
        [DashboardAuthorized(
        PermissionType.ExpenseManagerApprove, PermissionType.ExpenseFinanceApprove)]
        public async Task<IActionResult> ChangeExpenseStatus(
        [FromBody] ChangeExpenseStatusCommand.Request request)
        {
            var result = await sender.Send(request);
            return result.GetResult();
        }

    }
}