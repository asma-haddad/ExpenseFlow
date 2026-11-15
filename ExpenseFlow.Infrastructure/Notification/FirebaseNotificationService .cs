using FirebaseAdmin.Messaging;

namespace ExpenseFlow.Infrastructure.Notification
{
    public class FirebaseNotificationService : INotificationService
    {
        public async Task SendAsync(string fid, string title, string body, CancellationToken cancellationToken = default)
        {
            var message = new Message
            {
                Fid = fid,
                Notification = new FirebaseAdmin.Messaging.Notification
                {
                    Title = title,
                    Body = body
                }
            };

            await FirebaseMessaging.DefaultInstance
                .SendAsync(message, cancellationToken);
        }
    }
}

