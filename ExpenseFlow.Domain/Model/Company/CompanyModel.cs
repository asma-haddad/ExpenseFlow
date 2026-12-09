using ExpenseFlow.Domain.Base.Language;
using ExpenseFlow.Domain.Model.Base;
using ExpenseFlow.Domain.Model.Department;
using ExpenseFlow.Domain.Model.Expense;
using ExpenseFlow.Domain.Model.User;

namespace ExpenseFlow.Domain.Model.Company
{
    public class CompanyModel : BaseModel
    {
        public LanguagePropertyModel Title { get; set; }
        public ICollection<UserModel> Users { get; set; } = new List<UserModel>();
        public ICollection<DepartmentModel> Departments { get; set; } = new List<DepartmentModel>();
        public ICollection<ExpenseModel> Expenses { get; set; } = new List<ExpenseModel>();

    }
}
