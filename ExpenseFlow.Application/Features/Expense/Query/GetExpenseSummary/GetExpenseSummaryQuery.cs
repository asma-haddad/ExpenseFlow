using ExpenseFlow.Application.Abstraction;
using ExpenseFlow.Domain.Shared.Enum;

namespace ExpenseFlow.Application.Features.Expense.Query.GetExpenseSummary
{
    public class GetExpenseSummaryQuery
    {
        public class Request : IQuery<Response>
        {
            public DateTime? From { get; set; }
            public DateTime? To { get; set; }
        }
        public class Response
        {
            public double TotalAmount { get; set; }
            public int TotalCount { get; set; }
            public int AwaitingMyApprovalCount { get; set; }
            public double AwaitingMyApprovalAmount { get; set; }

            public List<StatusDto> ByStatus { get; set; } = new();

            public class StatusDto
            {
                public ExpenseStatus ExpenseStatus { get; set; }
                public int Count { get; set; }
                public double Amount { get; set; }
            }
        }
    }
}
