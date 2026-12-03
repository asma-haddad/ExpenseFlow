namespace ExpenseFlow.Domain.Shared.Enum
{
    public enum ResultStatus
    {
        Failed,
        IsExist,
        Success,
        Forbidden,
        NotFound,
        BadRequest,
        UnOthorized,
        ValidationError,
        UnAuthenticated,
        InternalServerError,
        Conflict,
    }
}
