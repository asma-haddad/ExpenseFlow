using ExpenseFlow.Application.Services.Interface;
using ExpenseFlow.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ExpenseFlow.Application.Services.Helper
{
    public class ExpenseReminderJob : IExpenseReminderJob
    {
        public readonly AppDbContext _context;
        public readonly ILogger<ExpenseReminderJob> _logger;
        public ExpenseReminderJob(AppDbContext context, ILogger<ExpenseReminderJob> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task RemindAsync(Guid expenseId)
        {
            var expense = await _context.Expense
       .AsNoTracking()
       .Include(x => x.User)
           .ThenInclude(x => x.Department)
               .ThenInclude(x => x.Manager)
       .FirstOrDefaultAsync(x => x.Id == expenseId);

            if (expense == null)
                return;

            if (expense.ExpenseStatus !=
                Domain.Shared.Enum.ExpenseStatus.PendingManagerApproval)
                return;

            var manager = expense.User?.Department?.Manager;

            if (manager == null)
            {
                _logger.LogWarning(
                    "No department manager found for expense {ExpenseId}.",
                    expenseId);

                return;
            }

            _logger.LogInformation(
                "Reminder for manager {ManagerId} ({ManagerEmail}): " +
                "expense {ExpenseId} is still waiting for approval.",
                manager.Id,
                manager.Email,
                expense.Id);
        }
    }
}