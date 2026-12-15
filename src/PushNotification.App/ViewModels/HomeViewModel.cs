using System.Collections.ObjectModel;
using System.Windows.Input;
using Microsoft.Extensions.Logging;
using PushNotification.App.Models;
using PushNotification.App.Services;
using PushNotification.App.Services.Notifications;
using PushNotification.App.Views;

namespace PushNotification.App.ViewModels;

/// <summary>
/// Home screen. Summarizes push state and shows a live log of messages received
/// while the app is running.
/// </summary>
public sealed class HomeViewModel : BaseViewModel
{
    private readonly IPushRegistrationCoordinator _coordinator;
    private readonly IPushNotificationService _pushNotificationService;
    private readonly INotificationPermissionService _permissionService;
    private readonly IPushPermissionFlowService _permissionFlow;
    private readonly INotificationPromptPresenter _promptPresenter;
    private readonly ILogger<HomeViewModel> _logger;

    public HomeViewModel(
        IPushRegistrationCoordinator coordinator,
        IPushNotificationService pushNotificationService,
        INotificationPermissionService permissionService,
        IPushPermissionFlowService permissionFlow,
        INotificationPromptPresenter promptPresenter,
        ILogger<HomeViewModel> logger)
    {
        _coordinator = coordinator;
        _pushNotificationService = pushNotificationService;
        _permissionService = permissionService;
        _permissionFlow = permissionFlow;
        _promptPresenter = promptPresenter;
        _logger = logger;

        _pushNotificationService.MessageReceived += OnMessageReceived;
        _pushNotificationService.NotificationTapped += OnNotificationTapped;

        RequestPermissionCommand = new Command(async () => await RequestPermissionAsync());
        RefreshCommand = new Command(async () => await RefreshAsync());
        ShowPromptAsPageCommand = new Command(async () => await ShowPromptAsync(NotificationPromptPresentation.Page));
        ShowPromptAsPopupCommand = new Command(async () => await ShowPromptAsync(NotificationPromptPresentation.Popup));
    }

    public ObservableCollection<PushMessage> ReceivedMessages { get; } = new();

    /// <summary>
    /// Starts the guided permission flow: in-app soft prompt, then the operating system
    /// dialog, then the notification preference popup once permission is granted.
    /// </summary>
    public ICommand RequestPermissionCommand { get; }

    public ICommand RefreshCommand { get; }

    /// <summary>Shows the prompt as a full page, to compare the two presentations.</summary>
    public ICommand ShowPromptAsPageCommand { get; }

    /// <summary>Shows the prompt as a CommunityToolkit popup, to compare the two presentations.</summary>
    public ICommand ShowPromptAsPopupCommand { get; }

    private string _permissionStatus = "Unknown";

    public string PermissionStatus
    {
        get => _permissionStatus;
        private set => SetProperty(ref _permissionStatus, value);
    }

    private string _deviceToken = "Not available";

    public string DeviceToken
    {
        get => _deviceToken;
        private set => SetProperty(ref _deviceToken, value);
    }

    public async Task LoadAsync()
    {
        await RefreshAsync().ConfigureAwait(true);
    }

    private async Task RequestPermissionAsync()
    {
        if (IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;
            StatusMessage = "Waiting for your choice...";

            var result = await _permissionFlow.RequestPermissionWithSoftPromptAsync().ConfigureAwait(true);

            StatusMessage = result.Outcome switch
            {
                PushPermissionOutcome.OsPermissionGranted =>
                    result.RegistrationResult?.Message ?? "Notifications enabled.",
                PushPermissionOutcome.OsPermissionDenied =>
                    "Notifications stay off until you allow them in system settings.",
                PushPermissionOutcome.SoftPromptDeclined =>
                    "No problem. You can turn notifications on later.",
                _ => "Could not request notification permission.",
            };

            await RefreshAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to run the push permission flow.");
            StatusMessage = "Could not request notification permission.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Shows the prompt in the requested presentation and reports the answer. Used by the two
    /// Home screen buttons so the page and popup hosts can be compared side by side.
    /// </summary>
    private async Task ShowPromptAsync(NotificationPromptPresentation presentation)
    {
        if (IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;

            var answer = await _promptPresenter.ShowAsync(presentation).ConfigureAwait(true);

            StatusMessage = answer switch
            {
                null => "No visible page to host the prompt.",
                true => $"Prompt shown as {presentation}: Yes.",
                false => $"Prompt shown as {presentation}: No."
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to show the prompt as {Presentation}.", presentation);
            StatusMessage = "Could not show the prompt.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task RefreshAsync()
    {
        try
        {
            var status = await _permissionService.GetStatusAsync().ConfigureAwait(true);
            PermissionStatus = status.ToString();

            var token = _coordinator.CurrentDeviceToken
                ?? await _pushNotificationService.GetDeviceTokenAsync().ConfigureAwait(true);
            DeviceToken = string.IsNullOrWhiteSpace(token) ? "Not available" : token;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not refresh push state.");
        }
    }

    private void OnMessageReceived(object? sender, PushMessage message) =>
        MainThread.BeginInvokeOnMainThread(() =>
        {
            ReceivedMessages.Insert(0, message);
            StatusMessage = $"Received: {message.Title ?? message.Body ?? message.MessageId}";
        });

    private void OnNotificationTapped(object? sender, PushMessage message) =>
        MainThread.BeginInvokeOnMainThread(() =>
        {
            ReceivedMessages.Insert(0, message);
            StatusMessage = $"Opened from notification: {message.Title ?? message.Body}";
        });
}
