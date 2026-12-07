namespace PushNotification.App.Views;

/// <summary>
/// Customisable prompt shown before the operating system permission dialog. It is a normal
/// <see cref="ContentPage"/> pushed onto the navigation stack, so the wording, styling, buttons
/// and layout can be changed without touching the permission flow.
/// </summary>
public partial class NotificationSoftPromptPage : ContentPage
{
    private readonly TaskCompletionSource<bool> _completion =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private bool _answered;

    /// <summary>
    /// Creates the prompt. The title and message default to the push permission wording and
    /// can be overridden per call.
    /// </summary>
    public NotificationSoftPromptPage(
        string title = "Notification Request",
        string message = "Allow Bansoft to send notification for updates",
        string acceptText = "Yes",
        string declineText = "No")
    {
        InitializeComponent();

        Title = title;
        MessageLabel.Text = message;
        AcceptButton.Text = acceptText;
        DeclineButton.Text = declineText;
    }

    /// <summary>Completes when the user answers. True when the user tapped Yes.</summary>
    public Task<bool> Result => _completion.Task;

    /// <summary>
    /// Back navigation counts as a No, so the flow never hangs. The page also closes itself:
    /// as a full page it can be left by means the caller does not control (the back button, a
    /// swipe on iOS), and the caller's matching pop would otherwise remove the host page.
    /// </summary>
    protected override bool OnBackButtonPressed()
    {
        // Handled here rather than by the base implementation: Complete pops the page, and letting
        // the base also pop would remove the host page as well.
        Complete(false);
        return true;
    }

    /// <summary>
    /// Covers dismissal routes that do not raise <see cref="OnBackButtonPressed"/> (an iOS swipe
    /// back, for example). The answer defaults to No so the flow can never hang.
    /// </summary>
    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        if (!_answered)
        {
            _answered = true;
            _completion.TrySetResult(false);
        }
    }

    private void OnAcceptClicked(object? sender, EventArgs e) => Complete(true);

    private void OnDeclineClicked(object? sender, EventArgs e) => Complete(false);

    private void Complete(bool accepted)
    {
        if (_answered)
        {
            return;
        }

        _answered = true;

        if (!Navigation.NavigationStack.Contains(this))
        {
            _completion.TrySetResult(accepted);
            return;
        }

        // The caller resumes only once the page has left the screen, so the next step of the
        // flow (the OS permission dialog) does not appear over a page that is still animating out.
        Dispatcher.Dispatch(async () =>
        {
            try
            {
                await Navigation.PopAsync();
            }
            finally
            {
                _completion.TrySetResult(accepted);
            }
        });
    }
}
