using ExpenseFlow.Application.Abstraction;

namespace ExpenseFlow.Application.Features.Expense.Query.GetDetails
{
    public class GetDetailsExpenseQuery
    {
        public class Request : IQuery<Response>
        {
            public Guid ExpenseId { get; set; }
        }
        public class Response
        {

        }
    }
}
