using System.Data;
using System.Text;
using CheeseChain.Server.Configuration;
using CheeseChain.Server.Data.Interfaces;
using CheeseChain.Server.Data.PostgreSQL;
using CheeseChain.Server.Data.Sqlite;
using CheeseChain.Server.Middleware;
using CheeseChain.Server.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Npgsql;
using Scalar.AspNetCore;
const string unsplashKey = "h27MXvU2-R2XcU5v4xLi7z4nNqzIOkBlcPK2WgSWLBY";
// ─── Builder ──────────────────────────────────────────────────────────────────
var builder = WebApplication.CreateBuilder(args);

// ─── 1. Configuración tipada ──────────────────────────────────────────────────
// Cada sección de appsettings.json se vincula a una clase de opciones fuertemente tipada
builder.Services.Configure<BlockchainOptions>(
    builder.Configuration.GetSection(BlockchainOptions.Section));

builder.Services.Configure<PinataOptions>(
    builder.Configuration.GetSection(PinataOptions.Section));

builder.Services.Configure<StripeOptions>(
    builder.Configuration.GetSection(StripeOptions.Section));

builder.Services.Configure<JwtOptions>(
    builder.Configuration.GetSection(JwtOptions.Section));

builder.Services.Configure<ApiKeySettings>(
    builder.Configuration.GetSection(ApiKeySettings.Section));

// ─── 2. OpenAPI / Swagger (con comentarios XML) ──────────────────────────────
// Microsoft.AspNetCore.OpenApi genera el documento OpenAPI 3.1
// Scalar.AspNetCore proporciona la UI interactiva en /scalar/v1
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, _) =>
    {
        document.Info.Title       = "CheeseChain API";
        document.Info.Version     = "v1";
        document.Info.Description =
            "API REST de trazabilidad de quesos madurados con blockchain. " +
            "**Flujo**: Fabricante → Hub Logístico → Comercio → Consumidor (QR público). " +
            "**Autenticación**: JWT Bearer para rutas internas · API Key para rutas externas · " +
            "Sin auth para la ruta pública `/api/v1/trazabilidad/{id}`.";

        // Declarar el esquema Bearer — Scalar lo detecta y muestra el panel de auth
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type         = SecuritySchemeType.Http,
            Scheme       = "bearer",
            BearerFormat = "JWT",
            Description  = "Token JWT de CheeseChain. " +
                           "Obtenerlo en POST /api/v1/auth/dev-token (desarrollo) " +
                           "o POST /api/v1/auth/login (producción con MetaMask)."
        };

        return Task.CompletedTask;
    });
});

// ─── 3. CORS para Blazor WebAssembly ─────────────────────────────────────────
// Permite peticiones desde el cliente Blazor WASM en localhost
builder.Services.AddCors(options =>
{
    options.AddPolicy("BlazorPolicy", policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:5199",
                "https://localhost:7197")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });

    // Política permisiva solo para desarrollo
    options.AddPolicy("DevPolicy", policy =>
    {
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    });
});

// ─── 4. Autenticación JWT ─────────────────────────────────────────────────────
// JWT para el frontend Blazor (actores autenticados: Fabricante, Hub, Comercio)
var jwtSection = builder.Configuration.GetSection(JwtOptions.Section);
var jwtOptions = jwtSection.Get<JwtOptions>()
    ?? throw new InvalidOperationException("Configuración JWT no encontrada en appsettings.json");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer           = true,
            ValidateAudience         = true,
            ValidateLifetime         = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer              = jwtOptions.Issuer,
            ValidAudience            = jwtOptions.Audience,
            IssuerSigningKey         = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtOptions.SecretKey)),
            ClockSkew = TimeSpan.Zero   // Sin margen de tiempo — el token expira exacto
        };

        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = ctx =>
            {
                ctx.HttpContext.RequestServices
                    .GetRequiredService<ILogger<Program>>()
                    .LogWarning("JWT inválido desde {Ip}: {Error}",
                        ctx.HttpContext.Connection.RemoteIpAddress,
                        ctx.Exception.Message);
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

// ─── 5. Dapper + Npgsql (PostgreSQL) ─────────────────────────────────────────
// IDbConnection es Scoped: una conexión por request HTTP (buena práctica con Dapper)
builder.Services.AddScoped<IDbConnection>(sp =>
{
    var connectionString = builder.Configuration.GetConnectionString("PostgreSQL")
        ?? throw new InvalidOperationException("Connection string 'PostgreSQL' no encontrada");

    // NpgsqlConnection implementa IDbConnection — Dapper funciona con cualquier IDbConnection
    return new NpgsqlConnection(connectionString);
});

// ─── 6. Repositorios PostgreSQL (Scoped — por request) ───────────────────────
builder.Services.AddScoped<IActorRepository, ActorRepository>();
builder.Services.AddScoped<ILoteRepository, LoteRepository>();
builder.Services.AddScoped<ICheckpointRepository, CheckpointRepository>();
builder.Services.AddScoped<ITransferenciaRepository, TransferenciaRepository>();

// Repositorio de auditoría — Scoped, una conexión por request/scope de auditoría
builder.Services.AddScoped<IAuditRepository, AuditRepository>();

// ─── 7. Repositorio caché SQLite (Scoped — instancia propia de conexión) ─────
builder.Services.AddScoped<ITrazabilidadCacheRepository, TrazabilidadCacheRepository>();

// ─── 8. Servicios de aplicación ───────────────────────────────────────────────

// IMemoryCache: necesario para almacenar nonces temporales del flujo de auth web3
// (caché en proceso, sin dependencias externas)
builder.Services.AddMemoryCache();

// AuthService: genera nonces, verifica firmas Ethereum (Nethereum) y emite JWT
// Singleton porque IMemoryCache y JwtOptions no tienen estado mutable por request
builder.Services.AddSingleton<IAuthService, AuthService>();

// BlockchainService: Singleton (cliente Web3 reutilizable; no tiene estado mutable)
builder.Services.AddSingleton<IBlockchainService, BlockchainService>();

// QrCodeService: Scoped (sin estado, seguro reutilizar por request)
builder.Services.AddScoped<IQrCodeService, QrCodeService>();

// PinataService: registrado como HttpClient typed service (gestiona el HttpClient lifecycle)
builder.Services.AddHttpClient<IPinataService, PinataService>();

// StripeService: Scoped (configura la API key en el constructor)
builder.Services.AddScoped<IStripeService, StripeService>();

// SyncService: Scoped — lee eventos blockchain y hace upsert en PostgreSQL
// Debe ser Scoped porque depende de IDbConnection (también Scoped)
builder.Services.AddScoped<ISyncService, SyncService>();

// ─── 9. Controllers ───────────────────────────────────────────────────────────
builder.Services.AddControllers();

// IHttpClientFactory — usado por UnsplashController para llamadas server-side
builder.Services.AddHttpClient();

// ─── Build ────────────────────────────────────────────────────────────────────
var app = builder.Build();

// ─── 10. Pipeline HTTP ────────────────────────────────────────────────────────

if (app.Environment.IsDevelopment())
{
    // Exponer documento OpenAPI en /openapi/v1.json
    app.MapOpenApi();

    // Scalar API UI disponible en /scalar/v1
    // Permite probar todos los endpoints interactivamente (alternativa moderna a Swagger UI)
    app.MapScalarApiReference(options =>
    {
        options
            .WithTitle("CheeseChain API")
            .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient)
            .WithTheme(ScalarTheme.DeepSpace)
            // Configura autenticación JWT Bearer en la UI de Scalar.
            // El token se pega una sola vez y se aplica automáticamente a todos
            // los endpoints protegidos. Usá POST /api/v1/auth/dev-token para obtenerlo.
            .AddPreferredSecuritySchemes("Bearer")
            .AddHttpAuthentication("Bearer", bearer =>
            {
                bearer.Token = string.Empty;
            });
    });
}

// CORS antes de cualquier autenticación
app.UseCors(app.Environment.IsDevelopment() ? "DevPolicy" : "BlazorPolicy");

// HTTPS redirect solo en producción (Anvil no tiene certificado)
if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();

// ── Middleware de Auditoría ────────────────────────────────────────────────────
// Debe estar ANTES de autenticación y controllers para capturar todo el tráfico.
// Registra en PostgreSQL: método, ruta, IP, wallet, body request/response, status, duración.
app.UseMiddleware<AuditMiddleware>();

// Middleware API Key — se aplica solo a rutas /api/v1/external/*
app.UseMiddleware<ApiKeyMiddleware>();

// Autenticación y autorización JWT
app.UseAuthentication();
app.UseAuthorization();

// Mapear todos los controllers
app.MapControllers();

// ─── 11. Inicialización de SQLite ─────────────────────────────────────────────
// Crear la tabla de caché QR en SQLite si no existe (se ejecuta al arrancar)
using (var scope = app.Services.CreateScope())
{
    var cache = scope.ServiceProvider.GetRequiredService<ITrazabilidadCacheRepository>();
    await cache.InicializarAsync();
}

app.Logger.LogInformation("🧀 CheeseChain API iniciada correctamente");
app.Logger.LogInformation("📖 Scalar UI disponible en: /scalar/v1");
app.Logger.LogInformation("📄 OpenAPI doc en: /openapi/v1.json");
app.Logger.LogInformation("🔍 Auditoría activa → GET /api/v1/audit | Estadísticas → /api/v1/audit/estadisticas");

app.Run();
