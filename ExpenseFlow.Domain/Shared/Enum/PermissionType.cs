namespace ExpenseFlow.Domain.Shared.Enum
{
    public enum PermissionType
    {

        ExpenseViewAll = 3004,
        AddUser = 3005,
        // Employee
        ExpenseViewOwn = 1001,
        ExpenseCreate = 1002,
        ExpenseEditOwnDraft = 1003,
        ExpenseDeleteOwnDraft = 1004,
        ExpenseSubmit = 1005,
        AddExpense = 1006,

        // Manager
        ExpenseViewDepartment = 2001,
        ExpenseManagerApprove = 2002,
        ExpenseReject = 2003,
        ExpenseFinanceApprove = 2004,

        // Finance
        ExpenseViewApproved = 3001,
        ExpenseMarkAsPaid = 3002,
        ExpenseViewReports = 3003,

        // Admin
        UserManage = 4001,
        RoleManage = 4002,
        PermissionManage = 4003,
        DepartmentManage = 4004,
        ExpenseCategoryManage = 4005,
        SystemSettingManage = 4006,
        GetRole
    }
}
