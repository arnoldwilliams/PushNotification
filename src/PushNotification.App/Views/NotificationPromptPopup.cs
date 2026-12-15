using CommunityToolkit.Maui.Views;

namespace PushNotification.App.Views;

/// <summary>
/// Shows <see cref="NotificationPromptView"/> as a CommunityToolkit popup over the current page.
/// The popup closes itself and returns the answer through <see cref="Popup{T}.CloseAsync"/>.
/// </summary>
public sealed class NotificationPromptPopup : Popup<bool>
{
    private readonly NotificationPromptView _promptView;

    public NotificationPromptPopup(
        string title = "Notification Request",
        string message = "Allow Bansoft to send notification for updates",
        string acceptText = "Yes",
        string declineText = "No")
    {
        _promptView = new NotificationPromptView(title, message, acceptText, declineText);
        _promptView.Answered += OnAnswered;

        Content = _promptView;

        // Tapping outside resolves to No, matching the page's back-button behaviour.
        CanBeDismissedByTappingOutsideOfPopup = true;

        // An outside tap closes the popup without OnAnswered running, so the view's result would
        // otherwise never complete. This fills in a No and never overwrites a real tap.
        Closed += (_, _) => _promptView.CompleteIfUnanswered();
    }

    private async void OnAnswered(object? sender, bool accepted)
    {
        _promptView.Answer(accepted);
        await CloseAsync(accepted);
        _promptView.Complete();
    }
}
