using HotelIncontrastable.Api.Authorization;
using HotelIncontrastable.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddHttpContextAccessor();
var supabaseConnectionString = builder.Configuration["SUPABASE_DB_CONNECTION_STRING"];
if (string.IsNullOrWhiteSpace(supabaseConnectionString))
{
    throw new InvalidOperationException("Configura SUPABASE_DB_CONNECTION_STRING antes de iniciar la API.");
}

var supabaseUrl = builder.Configuration["SUPABASE_URL"]?.TrimEnd('/');
if (string.IsNullOrWhiteSpace(supabaseUrl) ||
    !Uri.TryCreate(supabaseUrl, UriKind.Absolute, out var supabaseUri) ||
    supabaseUri.Scheme != Uri.UriSchemeHttps ||
    !string.IsNullOrEmpty(supabaseUri.Query) ||
    !string.IsNullOrEmpty(supabaseUri.Fragment))
{
    throw new InvalidOperationException("Configura SUPABASE_URL con la URL HTTPS del proyecto antes de iniciar la API.");
}

var supabaseIssuer = $"{supabaseUrl}/auth/v1";
builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(supabaseConnectionString));
builder.Services.AddSingleton<IHotelCatalog, HotelCatalog>();
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.Authority = supabaseIssuer;
        options.MetadataAddress = $"{supabaseIssuer}/.well-known/openid-configuration";
        options.Audience = "authenticated";
        options.RequireHttpsMetadata = true;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = supabaseIssuer,
            ValidateAudience = true,
            ValidAudience = "authenticated",
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            ValidAlgorithms = ["ES256", "RS256"],
            NameClaimType = "email"
        };
    });
builder.Services.AddScoped<IAuthorizationHandler, SupabaseAdminRoleHandler>();
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireAuthenticatedUser().AddRequirements(new AdminRoleRequirement()));
});
var configuredFrontendOrigins = builder.Configuration["FRONTEND_ORIGINS"];
string[] frontendOrigins;
if (string.IsNullOrWhiteSpace(configuredFrontendOrigins))
{
    if (!builder.Environment.IsDevelopment())
    {
        throw new InvalidOperationException(
            "Configura FRONTEND_ORIGINS con los orígenes HTTPS exactos del frontend en producción.");
    }

    frontendOrigins = ["http://localhost:5173", "http://127.0.0.1:5173"];
}
else
{
    frontendOrigins = configuredFrontendOrigins
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Select(origin =>
        {
            if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttps &&
                 !(builder.Environment.IsDevelopment() && uri.IsLoopback && uri.Scheme == Uri.UriSchemeHttp)) ||
                uri.AbsolutePath != "/" ||
                !string.IsNullOrEmpty(uri.Query) ||
                !string.IsNullOrEmpty(uri.Fragment) ||
                !string.IsNullOrEmpty(uri.UserInfo))
            {
                throw new InvalidOperationException(
                    $"FRONTEND_ORIGINS contiene un origen inválido: '{origin}'. Usa orígenes HTTPS sin rutas ni comodines.");
            }

            return uri.GetLeftPart(UriPartial.Authority);
        })
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToArray();

    if (frontendOrigins.Length == 0)
    {
        throw new InvalidOperationException("FRONTEND_ORIGINS debe incluir al menos un origen permitido.");
    }
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins(frontendOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod());
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/", () => Results.Ok(new
{
    nombre = "Hotel Incontrastable — API de demostración",
    documentacion = "Catálogo público: /api/productos. Registrar reserva requiere iniciar sesión. La administración requiere rol admin.",
    salud = "/api/salud"
}));
app.MapControllers();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

await app.Services.GetRequiredService<IHotelCatalog>().InicializarAsync();

app.Run();
