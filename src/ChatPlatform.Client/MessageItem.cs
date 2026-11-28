using ChatPlatform.Shared;

namespace ChatPlatform.Client
{
    public class MessageItem
    {
        public MessageItem(ChatMessage message)
        {
            Id = message.Id;
            SentAt = message.SentAt;
            SenderLogin = message.SenderLogin;
            Text = message.Text;

            var local = message.SentAt.ToLocalTime();
            TimeText = local.Date == DateTime.Today
                ? local.ToString("HH:mm")
                : local.ToString("dd.MM HH:mm");
        }

        public Guid Id { get; }
        public DateTimeOffset SentAt { get; }
        public string SenderLogin { get; }
        public string Text { get; }
        public string TimeText { get; }
    }
}
