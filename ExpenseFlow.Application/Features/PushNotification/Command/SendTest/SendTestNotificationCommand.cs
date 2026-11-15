using ExpenseFlow.Application.Abstraction;

namespace ExpenseFlow.Application.Features.PushNotification.Command.SendTest
{
    public class SendTestNotificationCommand
    {
        public class Request : ICommand
        {
            public string Fid { get; set; }

            public string Title { get; set; }

            public string Body { get; set; }
        }
    }
}
