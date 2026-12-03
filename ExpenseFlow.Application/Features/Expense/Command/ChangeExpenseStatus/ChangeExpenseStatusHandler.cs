using ExpenseFlow.Application.Abstraction;
using ExpenseFlow.Domain.Base;
using ExpenseFlow.Domain.Shared.Enum;
using ExpenseFlow.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace ExpenseFlow.Application.Features.Expense.Command.ChangeExpenseStatus;

public class ChangeExpenseStatusHandler
    : BaseService, ICommandHandler<ChangeExpenseStatusCommand.Request>
{
    public ChangeExpenseStatusHandler(
        AppDbContext context,
        IHttpContextAccessor httpContextAccessor)
        : base(context, httpContextAccessor)
    {
    }

    public async Task<Result> Handle(
        ChangeExpenseStatusCommand.Request request,
        CancellationToken cancellationToken)
    {
        var result = new Result();

        PermissionType requiredPermission;
        ExpenseStatus expectedStatus;
        string statusError;

        switch (request.Status)
        {
            case ExpenseStatus.PendingFinanceApproval:
                requiredPermission = PermissionType.ExpenseManagerApprove;
                expectedStatus = ExpenseStatus.PendingManagerApproval;
                statusError = ErrorMessages.ExpenseNotPendingManagerApproval;
                break;

            case ExpenseStatus.Approved:
                requiredPermission = PermissionType.ExpenseFinanceApprove;
                expectedStatus = ExpenseStatus.PendingFinanceApproval;
                statusError = ErrorMessages.ExpenseNotPendingFinanceApproval;
                break;

            default:
                result.ThrowException(
                    ErrorMessages.UnsupportedExpenseStatus,
                    ResultStatus.ValidationError);

                return result;
        }

        var requiresSameDepartment =
            requiredPermission == PermissionType.ExpenseManagerApprove;

        var expenseQuery = context.Expense
            .Where(expense => expense.Id == request.ExpenseId);

        var approverQuery = context.User.Where(user =>
            user.Id == UserId &&
            user.Role.RolePermissions.Any(link =>
                link.Permission.Code == requiredPermission));

        var departmentEmployees = context.User.Where(employee =>
            approverQuery.Any(approver =>
                approver.DepartmentId != null &&
                approver.DepartmentId == employee.DepartmentId));

        var approval = await expenseQuery
            .Select(expense => new
            {
                CurrentStatus = expense.ExpenseStatus,
                HasPermission = approverQuery.Any(),
                CanAccessDepartment = !requiresSameDepartment ||
                    departmentEmployees.Any(employee =>
                        employee.Id == expense.UserId)
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (approval is null)
        {
            result.ThrowException(
                ErrorMessages.ExpenseNotFound,
                ResultStatus.NotFound);

            return result;
        }

        result.FailIf(
            !approval.HasPermission,
            ErrorMessages.Forbidden,
            ResultStatus.Forbidden);

        result.FailIf(
            !approval.CanAccessDepartment,
            ErrorMessages.ExpenseOutsideYourDepartment,
            ResultStatus.Forbidden);

        result.FailIf(
            approval.CurrentStatus != expectedStatus,
            statusError,
            ResultStatus.ValidationError);

        // Recheck at write time in case another request already approved the expense.
        var updatedRows = await expenseQuery
            .Where(expense =>
                expense.ExpenseStatus == expectedStatus &&
                approverQuery.Any() &&
                (!requiresSameDepartment ||
                    departmentEmployees.Any(employee =>
                        employee.Id == expense.UserId)))
            .ExecuteUpdateAsync(
                update => update.SetProperty(
                    expense => expense.ExpenseStatus,
                    request.Status),
                cancellationToken);

        result.FailIf(
            updatedRows == 0,
            ErrorMessages.ExpenseApprovalConditionsChanged,
            ResultStatus.ValidationError);

        return result;
    }
}