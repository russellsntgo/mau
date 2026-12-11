using Mau.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

// everything runs in the browser so it works on github pages
var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<Routes>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// one of each for the browser tab
builder.Services.AddScoped<Mau.Services.UserData>();
builder.Services.AddScoped<Mau.Services.FinderState>();

await builder.Build().RunAsync();
