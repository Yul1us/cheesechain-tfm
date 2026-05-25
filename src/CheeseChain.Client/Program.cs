using CheeseChain.Client;
using CheeseChain.Client.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.JSInterop;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// ── Leer configuración desde wwwroot/appsettings.json ────────────────────────
var config      = builder.Configuration;
var apiBaseStr  = config["ApiBaseUrl"] ?? "http://localhost:5165/";
var apiBase     = new Uri(apiBaseStr);

// ── HttpClient por defecto → propio host Blazor (archivos estáticos, ABI)
builder.Services.AddScoped(sp => new HttpClient
{
    BaseAddress = new Uri(builder.HostEnvironment.BaseAddress)
});

// ── Servicios con HttpClient propio apuntando al backend ──────────────────────
builder.Services.AddScoped<TrazabilidadService>(_ =>
    new TrazabilidadService(new HttpClient { BaseAddress = apiBase }));

builder.Services.AddScoped<WalletAuthService>(sp =>
    new WalletAuthService(
        new HttpClient { BaseAddress = apiBase },
        sp.GetRequiredService<IJSRuntime>()));

builder.Services.AddScoped<DashboardApiService>(sp =>
    new DashboardApiService(
        new HttpClient { BaseAddress = apiBase },
        sp.GetRequiredService<WalletAuthService>()));

// ── Unsplash: proxy a través del backend (evita CORP/COEP del navegador) ──────
builder.Services.AddScoped<UnsplashService>(_ =>
    new UnsplashService(new HttpClient { BaseAddress = apiBase }));

await builder.Build().RunAsync();
