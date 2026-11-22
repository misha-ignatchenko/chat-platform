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

        public MainWindow(ApiClient api)
        {
            InitializeComponent();
            _api = api;

            Loaded += async (_, _) => await LoadGroupsAsync();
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

                ChatPlaceholder.Text = groups.Count == 0
                    ? "You have no groups yet"
                    : "Select a group on the left";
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

        private void GroupsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (GroupsList.SelectedItem is GroupInfo group)
            {
                ChatPlaceholder.Text = $"Selected: {group.Name}";
            }
        }
    }
}