using ExpenseFlow.Application.Abstraction;
using ExpenseFlow.Application.Services.Helper;
using ExpenseFlow.Application.Services.Interface;
using ExpenseFlow.Domain.Base;
using ExpenseFlow.Domain.Model.User;
using ExpenseFlow.Domain.Shared.Enum;
using ExpenseFlow.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace ExpenseFlow.Application.Features.Dashboard.User.Command.Add
{
    public class AddUserHandler : BaseService, ICommandHandler<AddUserCommand.Request>
    {
        private readonly IEnumerable<IUserRoleHandler> _roleHandlers;

        public AddUserHandler(
            AppDbContext context,
            IHttpContextAccessor httpContextAccessor,
            IEnumerable<IUserRoleHandler> roleHandlers)
            : base(context, httpContextAccessor)
        {
            _roleHandlers = roleHandlers;
        }

        public async Task<Result> Handle(
            AddUserCommand.Request request,
            CancellationToken cancellationToken)
        {
            var result = new Result();
            var currentUserId = UserId;

            var companyId = await context.User
                .Where(user => user.Id == currentUserId && user.IsActive)
                .Select(user => (Guid?)user.CompanyId)
                .SingleOrDefaultAsync(cancellationToken);

            if (currentUserId == Guid.Empty || companyId is null)
            {
                result.ThrowException(
                    ErrorMessages.CurrentUserUnavailable,
                    ResultStatus.ValidationError);

                return result;
            }

            var role = await context.Role
                .FirstOrDefaultAsync(
                    role => role.Id == request.RoleId,
                    cancellationToken);

            if (role is null)
            {
                result.ThrowException(
                    ErrorMessages.NotFound,
                    ResultStatus.NotFound);

                return result;
            }

            var roleHandler = _roleHandlers
                .FirstOrDefault(handler => handler.RoleType == role.RoleType);

            if (roleHandler?.RequiresDepartment == true && request.DepartmentId is null)
            {
                result.ThrowException(
                    ErrorMessages.DepartmentIsRequired,
                    ResultStatus.ValidationError);

                return result;
            }

            if (request.DepartmentId is Guid departmentId)
            {
                var departmentExists = await context.Department
                    .AnyAsync(
                        department => department.Id == departmentId
                            && department.CompanyId == companyId.Value,
                        cancellationToken);

                if (!departmentExists)
                {
                    result.ThrowException(
                        ErrorMessages.NotFound,
                        ResultStatus.NotFound);

                    return result;
                }
            }

            var user = new UserModel
            {
                FirstName = request.FirstName,
                LastName = request.LastName,
                Email = request.Email,
                PasswordHash = PasswordHelper.HashPassword(request.Password),
                RoleId = role.Id,
                DepartmentId = request.DepartmentId,
                CompanyId = companyId.Value
            };

            if (roleHandler is not null)
            {
                await roleHandler.BeforeSaveAsync(
                    user, request.DepartmentId, cancellationToken);
            }

            await context.User.AddAsync(user, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);

            if (roleHandler is not null)
            {
                await roleHandler.AfterSaveAsync(
                    user, request.DepartmentId, cancellationToken);
            }

            return result;
        }
    }
}