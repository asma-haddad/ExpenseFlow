namespace ExpenseFlow.Infrastructure.Notification
{
    public interface INotificationService
    {
        Task SendAsync(string fid,

              string title,
              string body,
              CancellationToken cancellationToken = default);

    }
}
