using ExpenseFlow.Application.Abstraction;
using ExpenseFlow.Application.Services.Interface;
using ExpenseFlow.Domain.Base;
using ExpenseFlow.Domain.Base.Language;
using ExpenseFlow.Domain.Model.Expense;
using ExpenseFlow.Domain.Shared.Enum;
using ExpenseFlow.Infrastructure.Data;
using Hangfire;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace ExpenseFlow.Application.Features.Expense.Command.Add
{
    public class AddExpenseHandler : BaseService, ICommandHandler<AddExpenseCommand.Request>
    {
        public AddExpenseHandler(AppDbContext context, IHttpContextAccessor httpContextAccessor) : base(context, httpContextAccessor)
        {
        }
        public async Task<Result> Handle(AddExpenseCommand.Request request, CancellationToken cancellationToken)
        {
            var result = new Result();
            var currentUserId = UserId;

            var currentUser = await context.User
                .Where(user => currentUserId != Guid.Empty
                    && user.Id == currentUserId
                    && user.IsActive)
                .Select(user => new { user.Id, user.CompanyId })
                .SingleOrDefaultAsync(cancellationToken);

            if (currentUser is null)
            {
                result.ThrowException(
                    ErrorMessages.CurrentUserUnavailable,
                    ResultStatus.ValidationError);

                return result;
            }
            var entity = new ExpenseModel
            {
                Amount = request.Amount,
                ReceiptImageUrl = request.ReceiptImageUrl,
                Title = request.Title.ToModel(),
                Description = request.Description.ToModel(),
                CategoryId = request.CategoryId,
                UserId = currentUser.Id,
                CompanyId = currentUser.CompanyId,
            };
            await context.Expense.AddAsync(entity, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);

            BackgroundJob.Schedule<IExpenseReminderJob>(
                job => job.RemindAsync(entity.Id),
                TimeSpan.FromMinutes(1));

            return result;
        }
    }
}



