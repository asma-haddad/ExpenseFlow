
using ExpenseFlow.Application.Abstraction;
using ExpenseFlow.Domain.Shared.Enum;
namespace ExpenseFlow.Application.Features.Expense.Command.ChangeExpenseStatus
{
    public class ChangeExpenseStatusCommand
    {
        public class Request : ICommand
        {
            public Guid ExpenseId { get; set; }
            public ExpenseStatus Status { get; set; }
        }

    }
}
