namespace PushNotification.App.Views;

/// <summary>
/// The single definition of the notification prompt: a message and a Yes / No pair. Hosted by
/// <see cref="NotificationPromptPage"/> as a full page and by <see cref="NotificationPromptPopup"/>
/// as a CommunityToolkit popup, so both presentations stay identical.
/// </summary>
public partial class NotificationPromptView : ContentView
{
    private readonly TaskCompletionSource<bool> _completion =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private bool? _answer;

    /// <summary>
    /// Creates the view. The wording defaults to the push permission copy and can be overridden
    /// per call.
    /// </summary>
    public NotificationPromptView(
        string title = "Notification Request",
        string message = "Allow Bansoft to send notification for updates",
        string acceptText = "Yes",
        string declineText = "No")
    {
        InitializeComponent();

        TitleLabel.Text = title;
        MessageLabel.Text = message;
        AcceptButton.Text = acceptText;
        DeclineButton.Text = declineText;
    }

    /// <summary>
    /// Whether the view draws its own title. The popup keeps it; the page hides it because the
    /// navigation bar already shows <see cref="Page.Title"/>.
    /// </summary>
    public bool ShowTitle
    {
        get => TitleLabel.IsVisible;
        set => TitleLabel.IsVisible = value;
    }

    /// <summary>
    /// Completes once the host reports an answer: <c>true</c> for Yes, <c>false</c> for No or
    /// for any dismissal.
    /// </summary>
    public Task<bool> Result => _completion.Task;

    /// <summary>
    /// Raised when the user taps a button, before the result completes. The host closes itself
    /// and then calls <see cref="Complete()"/>.
    /// </summary>
    public event EventHandler<bool>? Answered;

    /// <summary>
    /// Records the answer without completing <see cref="Result"/>. Recording and completing are
    /// separate because a page's <c>OnDisappearing</c> fires while it is being popped, so the
    /// answer has to be recorded first or the pop would be mistaken for a No.
    /// </summary>
    public void Answer(bool accepted) => _answer ??= accepted;

    /// <summary>
    /// Completes <see cref="Result"/> with the recorded answer, or No when nothing was recorded.
    /// Idempotent, so the first completion wins.
    /// </summary>
    public void Complete() => _completion.TrySetResult(_answer ?? false);

    /// <summary>
    /// Completes with No, but only when no answer was recorded, so a genuine tap is never
    /// overwritten by the dismissal that follows it.
    /// </summary>
    public void CompleteIfUnanswered()
    {
        if (_answer is null)
        {
            Answer(false);
            Complete();
        }
    }

    private void OnAcceptClicked(object? sender, EventArgs e) => Answered?.Invoke(this, true);

    private void OnDeclineClicked(object? sender, EventArgs e) => Answered?.Invoke(this, false);
}
