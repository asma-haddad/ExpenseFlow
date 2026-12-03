using ExpenseFlow.Application.Abstraction;
using ExpenseFlow.Application.Features.Expense.Query.GetExpenseSummary;
using ExpenseFlow.Domain.Base;
using ExpenseFlow.Domain.Shared.Enum;
using ExpenseFlow.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

public class GetExpenseSummaryHandler : BaseService, IQueryHandler<GetExpenseSummaryQuery.Request, GetExpenseSummaryQuery.Response>
{
    public GetExpenseSummaryHandler(AppDbContext context, IHttpContextAccessor httpContextAccessor) : base(context, httpContextAccessor)
    {
    }

    public async Task<Result<GetExpenseSummaryQuery.Response>> Handle(
        GetExpenseSummaryQuery.Request request,
        CancellationToken cancellationToken)
    {
        var result = new Result<GetExpenseSummaryQuery.Response>();

        var currentUser = await context.User
            .Where(x => x.Id == UserId)
            .Select(x => new { x.Role.RoleType })
            .FirstOrDefaultAsync(cancellationToken);

        if (currentUser == null)
        {
            result.ThrowException(ErrorMessages.UnAuthenticated, ResultStatus.UnAuthenticated);
        }

        var query = context.Expense.AsNoTracking();

        switch (currentUser.RoleType)
        {
            case RoleType.Admin:
                break;
            case RoleType.Finance:
                query = query.Where(x =>
                    x.ExpenseStatus == ExpenseStatus.PendingFinanceApproval ||
                    x.ExpenseStatus == ExpenseStatus.Approved);
                break;

            case RoleType.Manager:
                query = query.Where(x => x.User.Department.ManagerId == UserId);
                break;

            default:
                result.ThrowException(ErrorMessages.Forbidden, ResultStatus.Forbidden);
                return result;
        }

        var from = request.From?.Date;
        var to = request.To?.Date;

        if (from.HasValue && to.HasValue && from.Value > to.Value)
        {
            result.ThrowException("Invalid date range.", ResultStatus.ValidationError);
        }

        if (from.HasValue)
        {
            var start = DateTime.SpecifyKind(from.Value, DateTimeKind.Utc);
            query = query.Where(x => x.CreatedAt >= start);
        }

        if (to.HasValue && to.Value < DateTime.MaxValue.Date)
        {
            var end = DateTime.SpecifyKind(to.Value.AddDays(1), DateTimeKind.Utc);
            query = query.Where(x => x.CreatedAt < end);
        }

        result.Data = await query
            .GroupBy(x => 1)
            .Select(group => new GetExpenseSummaryQuery.Response
            {
                TotalCount = group.Count(),
                TotalAmount = group.Sum(x => x.Amount)
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? new GetExpenseSummaryQuery.Response();

        return result;
    }
}