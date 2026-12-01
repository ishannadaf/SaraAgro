
using SaraAgro.Mobile.Services.Authentication;

namespace SaraAgro.Mobile;

public partial class App : Application
{
    private readonly AuthSessionService _authSessionService;
    private bool _startupCompleted;

    public App(AuthSessionService authSessionService)
    {
        InitializeComponent();
        _authSessionService = authSessionService;
    }

    protected override Window CreateWindow(
        IActivationState? activationState)
    {
        var window = new Window(new AppShell());

        window.Created += Window_Created;

        return window;
    }

    private async void Window_Created(
        object? sender,
        EventArgs e)
    {
        if (_startupCompleted)
            return;

        _startupCompleted = true;

        await InitializeApplicationAsync();
    }

    private async Task InitializeApplicationAsync()
    {
        try
        {
            // Allow Shell to finish initializing.
            await Task.Delay(300);

            var hasSession =
                await _authSessionService.HasSessionAsync();

            if (!hasSession)
            {
                await GoToLoginAsync();
                return;
            }

            var sessionValid =
                await _authSessionService.EnsureValidSessionAsync();

            if (sessionValid)
            {
                await GoToDashboardAsync();
                return;
            }

            // The server may be temporarily unavailable.
            // Preserve credentials; do not destroy the session.
            if (_authSessionService.LastValidationWasNetworkFailure)
            {
                System.Diagnostics.Debug.WriteLine(
                    "API unavailable. Preserving saved authentication session.");

                await GoToLoginAsync();
                return;
            }

            // Invalid or expired credentials are handled by
            // AuthSessionService. Do not clear them a second time.
            await GoToLoginAsync();
        }
        catch (OperationCanceledException)
        {
            System.Diagnostics.Debug.WriteLine(
                "Application startup was cancelled.");

            await GoToLoginAsync();
        }
        catch (Exception ex)
        {
            // Unexpected startup errors must not automatically
            // destroy the user's saved credentials.
            System.Diagnostics.Debug.WriteLine(
                $"Application startup error: {ex}");

            await GoToLoginAsync();
        }
    }

    private static async Task GoToLoginAsync()
    {
        try
        {
            if (Shell.Current == null)
                return;

            var currentLocation =
                Shell.Current.CurrentState.Location.OriginalString;

            if (currentLocation.Contains(
                    "LoginPage",
                    StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            await Shell.Current.GoToAsync("//LoginPage");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Navigation to Login failed: {ex}");
        }
    }

    private static async Task GoToDashboardAsync()
    {
        try
        {
            if (Shell.Current == null)
                return;

            await Shell.Current.GoToAsync("DashboardPage");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Navigation to Dashboard failed: {ex}");
        }
    }
}
