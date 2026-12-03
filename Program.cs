using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using QaqcForms;
using QaqcForms.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddSingleton(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddSingleton<DataStore>();
builder.Services.AddSingleton<Session>();
builder.Services.AddSingleton<Loc>();
builder.Services.AddSingleton<ExcelExporter>();

await builder.Build().RunAsync();
