
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using SaraAgro.Mobile.Services.Api;
using SaraAgro.Mobile.Services.Api.Authentication;
using SaraAgro.Mobile.Services.Api.Billing;
using SaraAgro.Mobile.Services.Api.Customer;
using SaraAgro.Mobile.Services.Api.Expenses;
using SaraAgro.Mobile.Services.Api.MilkDistribution;
using SaraAgro.Mobile.Services.Api.RateGroup;
using SaraAgro.Mobile.Services.Api.RateMaster;
using SaraAgro.Mobile.Services.Api.Reports;
using SaraAgro.Mobile.Services.Authentication;

namespace SaraAgro.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont(
                    "OpenSans-Regular.ttf",
                    "OpenSansRegular");

                fonts.AddFont(
                    "OpenSans-Semibold.ttf",
                    "OpenSansSemibold");
            });

        const string apiBaseUrl = ApiClient.BaseUrl;

        if (!Uri.TryCreate(
                apiBaseUrl,
                UriKind.Absolute,
                out var apiUri) ||
            (apiUri.Scheme != Uri.UriSchemeHttps &&
             apiUri.Scheme != Uri.UriSchemeHttp))
        {
            throw new InvalidOperationException(
                "Invalid API base URL configuration.");
        }

        // Authentication API must NOT use AuthenticatedHttpMessageHandler.
        // Otherwise refresh requests can recursively trigger refresh.
        builder.Services.AddHttpClient<AuthenticationApiService>(
            client =>
            {
                client.BaseAddress = apiUri;
                client.Timeout = TimeSpan.FromSeconds(30);
            });

        // Session service uses AuthenticationApiService for token refresh.
        builder.Services.AddSingleton<AuthSessionService>();

        // Register the handler as transient for HttpClientFactory.
        builder.Services.AddTransient<AuthenticatedHttpMessageHandler>();

        // All protected API services use the authentication handler.
        builder.Services
            .AddHttpClient<RateGroupApiService>(client =>
            {
                client.BaseAddress = apiUri;
                client.Timeout = TimeSpan.FromSeconds(60);
            })
            .AddHttpMessageHandler<AuthenticatedHttpMessageHandler>();

        builder.Services
            .AddHttpClient<RateMasterApiService>(client =>
            {
                client.BaseAddress = apiUri;
                client.Timeout = TimeSpan.FromSeconds(60);
            })
            .AddHttpMessageHandler<AuthenticatedHttpMessageHandler>();

        builder.Services
            .AddHttpClient<CustomerApiService>(client =>
            {
                client.BaseAddress = apiUri;
                client.Timeout = TimeSpan.FromSeconds(60);
            })
            .AddHttpMessageHandler<AuthenticatedHttpMessageHandler>();

        builder.Services
            .AddHttpClient<MilkDistributionApiService>(client =>
            {
                client.BaseAddress = apiUri;
                client.Timeout = TimeSpan.FromSeconds(60);
            })
            .AddHttpMessageHandler<AuthenticatedHttpMessageHandler>();

        builder.Services
            .AddHttpClient<BillingApiService>(client =>
            {
                client.BaseAddress = apiUri;
                client.Timeout = TimeSpan.FromSeconds(60);
            })
            .AddHttpMessageHandler<AuthenticatedHttpMessageHandler>();

        builder.Services
            .AddHttpClient<ReportsApiService>(client =>
            {
                client.BaseAddress = apiUri;
                client.Timeout = TimeSpan.FromSeconds(60);
            })
            .AddHttpMessageHandler<AuthenticatedHttpMessageHandler>();

        builder.Services
            .AddHttpClient<ExpenseApiService>(client =>
            {
                client.BaseAddress = apiUri;
                client.Timeout = TimeSpan.FromSeconds(60);
            })
            .AddHttpMessageHandler<AuthenticatedHttpMessageHandler>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
