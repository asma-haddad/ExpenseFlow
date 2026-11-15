using ExpenseFlow.Application.Abstraction;
using ExpenseFlow.Domain.Base;
using ExpenseFlow.Infrastructure.Data;
using ExpenseFlow.Infrastructure.Notification;
using Microsoft.AspNetCore.Http;

namespace ExpenseFlow.Application.Features.PushNotification.Command.SendTest
{
    public class SendTestNotificationHandler : BaseService, ICommandHandler<SendTestNotificationCommand.Request>
    {
        private readonly INotificationService notificationService;
        public SendTestNotificationHandler(AppDbContext context, IHttpContextAccessor httpContextAccessor, INotificationService _notificationService) : base(context, httpContextAccessor)
        {
            notificationService = _notificationService;
        }


        public async Task<Result> Handle(SendTestNotificationCommand.Request request, CancellationToken cancellationToken)
        {
            await notificationService.SendAsync(
              request.Fid,
              request.Title,
              request.Body,
              cancellationToken);

            return new Result();
        }
    }
}