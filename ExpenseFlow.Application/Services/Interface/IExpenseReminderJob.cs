namespace ExpenseFlow.Application.Services.Interface
{
    public interface IExpenseReminderJob
    {
        Task RemindAsync(Guid expenseId);
    }
}
