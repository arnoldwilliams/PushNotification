using CommunityToolkit.Maui.Extensions;

namespace PushNotification.App.Views;

/// <summary>How the notification prompt is presented to the user.</summary>
public enum NotificationPromptPresentation
{
    /// <summary>Pushed as a full page onto the navigation stack.</summary>
    Page,

    /// <summary>Shown as a CommunityToolkit popup over the current page.</summary>
    Popup
}

/// <summary>
/// Presents the notification prompt. Both presentations share
/// <see cref="NotificationPromptView"/>, so the wording and layout are identical and only the
/// host differs. Abstracted behind an interface so the permission flow does not depend on the
/// navigation stack directly.
/// </summary>
public interface INotificationPromptPresenter
{
    /// <summary>
    /// Shows the prompt and returns the answer: <c>true</c> for Yes, <c>false</c> for No or for
    /// any dismissal. Returns <c>null</c> when there is no visible page to host it.
    /// </summary>
    Task<bool?> ShowAsync(
        NotificationPromptPresentation presentation,
        CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class NotificationPromptPresenter : INotificationPromptPresenter
{
    public async Task<bool?> ShowAsync(
        NotificationPromptPresentation presentation,
        CancellationToken cancellationToken = default)
    {
        var page = Application.Current?.Windows.FirstOrDefault()?.Page;
        if (page is null)
        {
            return null;
        }

        return presentation == NotificationPromptPresentation.Popup
            ? await ShowPopupAsync(page, cancellationToken).ConfigureAwait(true)
            : await ShowPageAsync(page).ConfigureAwait(true);
    }

    private static async Task<bool> ShowPageAsync(Page host)
    {
        var prompt = new NotificationPromptPage();

        // The page dismisses itself once answered, so the caller does not pop: a pop here would
        // remove the host page if the user had already navigated back.
        await MainThread.InvokeOnMainThreadAsync(() => host.Navigation.PushAsync(prompt)).ConfigureAwait(true);

        return await prompt.Result.ConfigureAwait(true);
    }

    private static async Task<bool> ShowPopupAsync(Page host, CancellationToken cancellationToken)
    {
        var popup = new NotificationPromptPopup();

        var result = await MainThread.InvokeOnMainThreadAsync(
            () => host.ShowPopupAsync<bool>(popup, token: cancellationToken)).ConfigureAwait(true);

        // Reading Result throws when the popup was dismissed without one, so the dismissal flag
        // has to be checked first. A dismissal is a No, matching the page's back button.
        return !result.WasDismissedByTappingOutsideOfPopup && result.Result;
    }
}
