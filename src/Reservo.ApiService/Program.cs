using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Reservo.ApiService.Endpoints;
using Reservo.ApiService.Services;
using Reservo.Contracts;
using Reservo.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

builder.Services.AddDbContext<ReservoDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("reservo")
        ?? throw new InvalidOperationException("Connexion 'reservo' absente.")));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IValidator<CreateBookingRequest>, CreateBookingValidator>();
builder.Services.AddScoped<IValidator<SaveRoomRequest>, SaveRoomValidator>();
builder.Services.AddScoped<IValidator<SaveBuildingRequest>, SaveBuildingValidator>();
builder.Services.AddScoped<IValidator<SaveEquipmentRequest>, SaveEquipmentValidator>();
builder.Services.AddScoped<BookingService>();
builder.Services.AddScoped<RoomService>();
builder.Services.AddScoped<CatalogService>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = builder.Configuration["Authentication:Authority"]
            ?? throw new InvalidOperationException("Authority absente.");
        options.Audience = builder.Configuration["Authentication:Audience"]
            ?? throw new InvalidOperationException("Audience absente.");
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            NameClaimType = "preferred_username",
            RoleClaimType = "role"
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(AppPolicies.Member, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole(AppRoles.Member, AppRoles.Manager))
    .AddPolicy(AppPolicies.Manager, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole(AppRoles.Manager));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    // Base créée au démarrage, pour un lancement en une commande.
    // Seed:DemoData (true par défaut) remplit une base vide avec le jeu de démonstration ;
    // à false, la base reste vide et le gestionnaire crée tout depuis l'application.
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<ReservoDbContext>();
    var time = scope.ServiceProvider.GetRequiredService<TimeProvider>();
    await db.Database.EnsureCreatedAsync();
    if (app.Configuration.GetValue("Seed:DemoData", defaultValue: true))
        await DbSeeder.SeedAsync(db, time.GetLocalNow().Date);

    app.MapOpenApi();
}

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    // Une requête mal formée reste une erreur client (400), pas une panne (500).
    StatusCodeSelector = exception =>
        exception is BadHttpRequestException badRequest ? badRequest.StatusCode : 500
});

app.UseAuthentication();
app.UseAuthorization();

app.MapCatalogEndpoints();
app.MapRoomEndpoints();
app.MapBookingEndpoints();

app.MapDefaultEndpoints();
app.Run();

/// <summary>Point d'entrée exposé pour les tests d'intégration (WebApplicationFactory).</summary>
public partial class Program { }
