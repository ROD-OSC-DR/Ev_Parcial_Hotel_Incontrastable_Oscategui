using HotelIncontrastable.Api.Services;
using Google.Api.Gax;
using Google.Cloud.Firestore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
var firestoreProjectId = builder.Configuration["FIRESTORE_PROJECT_ID"];
if (string.IsNullOrWhiteSpace(firestoreProjectId))
{
    throw new InvalidOperationException("Configura FIRESTORE_PROJECT_ID antes de iniciar la API.");
}

var firestoreDatabaseId = builder.Configuration["FIRESTORE_DATABASE_ID"] ?? "(default)";
builder.Services.AddSingleton(_ => new FirestoreDbBuilder
{
    ProjectId = firestoreProjectId,
    DatabaseId = firestoreDatabaseId,
    EmulatorDetection = EmulatorDetection.EmulatorOrProduction
}.Build());
builder.Services.AddSingleton<IHotelCatalog, HotelCatalog>();
var frontendOrigins = builder.Configuration["FRONTEND_ORIGINS"]?
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
    ?? ["http://localhost:5173", "http://127.0.0.1:5173"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins(frontendOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod());
});

var app = builder.Build();

app.UseCors("Frontend");
app.MapGet("/", () => Results.Ok(new
{
    nombre = "Hotel Incontrastable — API de demostración",
    documentacion = "Habitaciones públicas: /api/productos. Registro público de solicitudes: POST /api/reservas. La gestión requiere autenticación.",
    salud = "/api/salud"
}));
app.MapControllers();

await app.Services.GetRequiredService<IHotelCatalog>().InicializarAsync();

app.Run();
