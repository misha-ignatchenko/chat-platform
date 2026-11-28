using System.Collections.ObjectModel;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ChatPlatform.Client.Services;
using ChatPlatform.Shared;

namespace ChatPlatform.Client
{
    public partial class ChatPanel : UserControl
    {
        private const int PageSize = 50;

        private ApiClient _api = null!;
        private ChatHubClient _hub = null!;

        private Guid? _groupId;

        public ObservableCollection<MessageItem> Messages { get; } = new();

        public ChatPanel()
        {
            InitializeComponent();
            MessagesList.ItemsSource = Messages;

            MessageInput.MaxLength = MessageLimits.MaxTextLength;
        }

        public void Initialize(ApiClient api, ChatHubClient hub)
        {
            _api = api;
            _hub = hub;
        }

        public async Task OpenGroupAsync(GroupInfo group)
        {
            _groupId = group.Id;
            GroupTitle.Text = group.Name;
            StatusText.Text = string.Empty;
            Messages.Clear();
            LoadOlderButton.IsEnabled = false;

            try
            {
                await _hub.JoinGroupAsync(group.Id);
                var history = await _api.GetHistoryAsync(group.Id, limit: PageSize);

                if (_groupId != group.Id)
                    return;

                var live = Messages.Where(m => history.All(h => h.Id != m.Id)).ToList();

                Messages.Clear();
                foreach (var message in history)
                    Messages.Add(new MessageItem(message));
                foreach (var item in live)
                    Messages.Add(item);

                LoadOlderButton.IsEnabled = history.Count >= PageSize;
                ScrollToEnd();
            }
            catch (Exception ex) when (IsExpected(ex))
            {
                ShowError(ex);
            }
        }

        public void OnMessageReceived(ChatMessage message)
        {
            if (message.GroupId != _groupId)
                return;

            if (Messages.Any(m => m.Id == message.Id))
                return;

            Messages.Add(new MessageItem(message));
            ScrollToEnd();
        }

        private async void LoadOlderButton_Click(object sender, RoutedEventArgs e)
        {
            if (_groupId is not Guid groupId || Messages.Count == 0)
                return;

            LoadOlderButton.IsEnabled = false;
            StatusText.Text = string.Empty;

            try
            {
                var older = await _api.GetHistoryAsync(groupId, before: Messages[0].SentAt, limit: PageSize);

                if (_groupId != groupId)
                    return;

                for (var i = 0; i < older.Count; i++)
                    Messages.Insert(i, new MessageItem(older[i]));

                LoadOlderButton.IsEnabled = older.Count >= PageSize;
            }
            catch (Exception ex) when (IsExpected(ex))
            {
                ShowError(ex);
                LoadOlderButton.IsEnabled = true;
            }
        }

        private async void SendButton_Click(object sender, RoutedEventArgs e)
        {
            await SendAsync();
        }

        private async void MessageInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                await SendAsync();
            }
        }

        private async Task SendAsync()
        {
            var text = MessageInput.Text.Trim();

            if (_groupId is not Guid groupId || text.Length == 0)
                return;

            SendButton.IsEnabled = false;
            StatusText.Text = string.Empty;

            try
            {
                await _hub.SendMessageAsync(groupId, text);
                MessageInput.Clear();
            }
            catch (Exception ex) when (IsExpected(ex))
            {
                ShowError(ex);
            }
            finally
            {
                SendButton.IsEnabled = true;
                MessageInput.Focus();
            }
        }

        private void ScrollToEnd()
        {
            if (MessagesList.Items.Count > 0)
                MessagesList.ScrollIntoView(MessagesList.Items[MessagesList.Items.Count - 1]);
        }

        private static bool IsExpected(Exception ex) =>
            ex is ApiException or ChatHubException or HttpRequestException or InvalidOperationException;

        private void ShowError(Exception ex)
        {
            StatusText.Text = ex switch
            {
                ApiException or ChatHubException => ex.Message,
                HttpRequestException => "Could not connect to the server.",
                _ => "No real-time connection to the server."
            };
        }
    }
}
