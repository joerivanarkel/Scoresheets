using Scoresheets.Core.Localization;
using Microsoft.Extensions.DependencyInjection;

namespace Scoresheets.UI.Services;

public static class ServiceCollectionExtensions
{
    /// <summary>Registers the shared UI services. The host adds its own <see cref="IKeyValueStore"/>.</summary>
    public static IServiceCollection AddScoresheetsUi(this IServiceCollection services) => services
        .AddSingleton<Localizer>()
        .AddSingleton<SessionStore>()
        .AddSingleton<LanguageSettings>()
        .AddSingleton<ThemeSettings>();
}
