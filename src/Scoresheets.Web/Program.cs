using Scoresheets.UI;
using Scoresheets.UI.Services;
using Scoresheets.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<Routes>("#app");

builder.Services.AddScoresheetsUi();
builder.Services.AddSingleton<IKeyValueStore, LocalStorageKeyValueStore>();

await builder.Build().RunAsync();
