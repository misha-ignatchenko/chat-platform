using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using ChatPlatform.Client.Services;
using ChatPlatform.Shared;

namespace ChatPlatform.Client
{
    public partial class MainWindow : Window
    {
        private readonly ApiClient _api;
        private readonly ChatHubClient _hub;

        public MainWindow(ApiClient api)
        {
            InitializeComponent();
            _api = api;
            _hub = new ChatHubClient(api);

            Chat.Initialize(api, _hub);

            // Події SignalR приходять з фонового потоку, а змінювати інтерфейс можна лише з UI-потоку.
            // Dispatcher передає виклик у потрібний потік.
            _hub.MessageReceived += message => _ = Dispatcher.InvokeAsync(() => Chat.OnMessageReceived(message));

            Loaded += async (_, _) =>
            {
                await LoadGroupsAsync();
                await StartHubAsync();
            };

            Closed += async (_, _) => await _hub.DisposeAsync();
        }

        private async Task StartHubAsync()
        {
            try
            {
                await _hub.StartAsync();
            }
            catch (HttpRequestException)
            {
                StatusText.Text = "No real-time connection to the server. Restart the app after the server is up.";
            }
        }

        private async void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            await LoadGroupsAsync();
        }

        private async Task LoadGroupsAsync()
        {
            StatusText.Text = string.Empty;
            RefreshButton.IsEnabled = false;

            try
            {
                var groups = await _api.GetGroupsAsync();
                GroupsList.ItemsSource = groups;

                if (groups.Count == 0)
                    ChatPlaceholder.Text = "You have no groups yet";
            }
            catch (ApiException ex)
            {
                StatusText.Text = ex.Message;
            }
            catch (HttpRequestException)
            {
                StatusText.Text = "Could not connect to the server.";
            }
            finally
            {
                RefreshButton.IsEnabled = true;
            }
        }

        private async void GroupsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (GroupsList.SelectedItem is not GroupInfo group)
                return;

            ChatPlaceholder.Visibility = Visibility.Collapsed;
            Chat.Visibility = Visibility.Visible;

            await Chat.OpenGroupAsync(group);
        }
    }
}
