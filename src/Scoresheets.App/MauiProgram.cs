using Scoresheets.App.Services;
using Scoresheets.UI.Services;

namespace Scoresheets.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        builder.Services.AddMauiBlazorWebView();
#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
#endif
        builder.Services.AddScoresheetsUi();
        builder.Services.AddSingleton<IKeyValueStore, FileKeyValueStore>();

        return builder.Build();
    }
}
