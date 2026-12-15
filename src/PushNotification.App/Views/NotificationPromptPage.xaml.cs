namespace PushNotification.App.Views;

/// <summary>
/// Shows <see cref="NotificationPromptView"/> as a full page pushed onto the navigation stack.
/// </summary>
public partial class NotificationPromptPage : ContentPage
{
    private readonly NotificationPromptView _promptView;

    /// <summary>
    /// Creates the page. The view is built in code because it takes constructor arguments, which
    /// XAML cannot supply.
    /// </summary>
    public NotificationPromptPage(
        string title = "Notification Request",
        string message = "Allow Bansoft to send notification for updates",
        string acceptText = "Yes",
        string declineText = "No")
    {
        InitializeComponent();

        Title = title;

        _promptView = new NotificationPromptView(title, message, acceptText, declineText)
        {
            // The navigation bar already shows Title.
            ShowTitle = false
        };
        _promptView.Answered += OnAnswered;
        Host.Content = _promptView;
    }

    /// <summary>Completes when the user answers. True when the user tapped Yes.</summary>
    public Task<bool> Result => _promptView.Result;

    /// <summary>
    /// Back navigation counts as a No, so the flow never hangs. The page also closes itself: as a
    /// full page it can be left by means the caller does not control (the back button, a swipe on
    /// iOS), and the caller's matching pop would otherwise remove the host page.
    /// </summary>
    protected override bool OnBackButtonPressed()
    {
        // Handled here rather than by the base implementation: CloseAsync pops the page, and
        // letting the base also pop would remove the host page as well.
        _ = CloseAsync(false);
        return true;
    }

    /// <summary>
    /// Covers dismissal routes that do not raise <see cref="OnBackButtonPressed"/> (an iOS swipe
    /// back, for example). Only fills in a No when nothing was answered, because this also runs
    /// while the page is being popped after a real tap.
    /// </summary>
    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        _promptView.CompleteIfUnanswered();
    }

    private async void OnAnswered(object? sender, bool accepted) => await CloseAsync(accepted);

    private async Task CloseAsync(bool accepted)
    {
        // Recorded before the pop: OnDisappearing runs while the pop is in flight and would
        // otherwise record a No over the user's Yes.
        _promptView.Answer(accepted);

        if (Navigation.NavigationStack.Contains(this))
        {
            await Navigation.PopAsync();
        }

        // Completed after the pop so the caller never resumes, and shows the OS permission
        // dialog, over a page that is still animating out.
        _promptView.Complete();
    }
}
