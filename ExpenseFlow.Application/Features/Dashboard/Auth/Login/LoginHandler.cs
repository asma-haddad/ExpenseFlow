using ExpenseFlow.Application.Abstraction;
using ExpenseFlow.Application.Services.Helper;
using ExpenseFlow.Application.Services.Token;
using ExpenseFlow.Domain.Base;
using ExpenseFlow.Domain.Model.User;
using ExpenseFlow.Domain.Shared.Enum;
using ExpenseFlow.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ExpenseFlow.Application.Features.Dashboard.Auth.Login
{
    public class LoginHandler : BaseService, ICommandHandler<LoginCommand.Request, LoginCommand.Response>
    {
        private readonly ITokenService tokenService;

        public LoginHandler(
            AppDbContext context,
            IHttpContextAccessor httpContextAccessor,
            ITokenService tokenService)
            : base(context, httpContextAccessor)
        {
            this.tokenService = tokenService;
        }

        public async Task<Result<LoginCommand.Response>> Handle(
            LoginCommand.Request request,
            CancellationToken cancellationToken)
        {
            var result = new Result<LoginCommand.Response>();

            var user = await context.User
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Email == request.Email, cancellationToken);

            if (user is null ||
                string.IsNullOrEmpty(request.Password) ||
                string.IsNullOrEmpty(user.PasswordHash))
            {
                result.ThrowException(
                    ErrorMessages.InvalidEmailOrPassword,
                    ResultStatus.ValidationError);
                return result;
            }

            PasswordVerificationResult verification;
            string newHash;

            try
            {
                verification = PasswordHelper.CheckPassword(
                    request.Password,
                    user.PasswordHash,
                    out newHash);
            }
            catch (FormatException)
            {
                result.ThrowException(
                    ErrorMessages.InvalidEmailOrPassword,
                    ResultStatus.ValidationError);
                return result;
            }

            if (verification == PasswordVerificationResult.Failed)
            {
                result.ThrowException(
                    ErrorMessages.InvalidEmailOrPassword,
                    ResultStatus.ValidationError);
                return result;
            }

            if (verification == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash = newHash;
            }

            var ip = _httpContextAccessor.HttpContext?.Connection?.RemoteIpAddress?.ToString()
                ?? request.Session?.IP;

            var ua = _httpContextAccessor.HttpContext?.Request?.Headers?.UserAgent.ToString()
                ?? request.Session?.BrowserInfo;

            var token = await tokenService.IssueTokensAsync(user.Id, ip, ua, false);

            await context.Session.AddAsync(
                new SessionModel
                {
                    UserId = user.Id,
                    RefId = user.Id,
                    AccessToken = token.Token,
                    RefreshToken = token.RefreshToken,
                    Language = acceptLanguage
                },
                cancellationToken);

            await context.SaveChangesAsync(cancellationToken);

            result.Data = new LoginCommand.Response
            {
                Token = token.Token
            };

            return result;
        }
    }
}