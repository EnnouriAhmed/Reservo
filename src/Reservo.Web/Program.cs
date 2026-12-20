using System.Globalization;
using FluentValidation;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.IdentityModel.Tokens;
using Reservo.Contracts;
using Reservo.Web.Api;
using Reservo.Web.Components;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddProblemDetails();
builder.Services.AddRazorComponents();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IValidator<CreateBookingRequest>, CreateBookingValidator>();
builder.Services.AddScoped<IValidator<SaveRoomRequest>, SaveRoomValidator>();
builder.Services.AddScoped<IValidator<SaveBuildingRequest>, SaveBuildingValidator>();
builder.Services.AddScoped<IValidator<SaveEquipmentRequest>, SaveEquipmentValidator>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient<RoomsClient>(client =>
    client.BaseAddress = new Uri("https+http://apiservice"));
builder.Services.AddHttpClient<BookingsClient>(client =>
    client.BaseAddress = new Uri("https+http://apiservice"));

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(AppPolicies.Member, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole(AppRoles.Member, AppRoles.Manager))
    .AddPolicy(AppPolicies.Manager, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole(AppRoles.Manager));

builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = "oidc";
})
.AddCookie(options =>
{
    options.SlidingExpiration = false;
    options.AccessDeniedPath = "/access-denied";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
})
.AddOpenIdConnect("oidc", options =>
{
    options.Authority = builder.Configuration["Authentication:Authority"]
        ?? throw new InvalidOperationException("Authority absente.");
    options.ClientId = builder.Configuration["Authentication:ClientId"]
        ?? throw new InvalidOperationException("ClientId absent.");
    options.ClientSecret = builder.Configuration["Authentication:ClientSecret"]
        ?? throw new InvalidOperationException(
            "ClientSecret absent : dotnet user-secrets set \"Authentication:ClientSecret\" \"...\" --project src/Reservo.Web");
    options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
    options.ResponseType = "code";
    options.UsePkce = true;
    options.SaveTokens = true;
    options.MapInboundClaims = false;
    options.CallbackPath = "/signin-oidc";
    options.SignedOutCallbackPath = "/signout-callback-oidc";
    options.Scope.Clear();
    options.Scope.Add("openid");
    options.Scope.Add("reservo-api");
    options.TokenValidationParameters = new TokenValidationParameters
    {
        NameClaimType = "preferred_username",
        RoleClaimType = "role"
    };
    // La session web expire avec le jeton d'accès : pas de jeton périmé envoyé à l'API.
    options.Events.OnTicketReceived = context =>
    {
        var properties = context.Properties
            ?? throw new InvalidOperationException("Ticket d'authentification absent.");
        var expiration = properties.GetTokenValue("expires_at");
        if (!DateTimeOffset.TryParse(expiration, CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out var expiresAt))
            throw new InvalidOperationException("Expiration du jeton absente ou invalide.");

        properties.ExpiresUtc = expiresAt;
        properties.AllowRefresh = false;
        return Task.CompletedTask;
    };
});

var app = builder.Build();
app.UseExceptionHandler("/Error");
app.UseRequestLocalization("fr-FR");
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();
app.MapStaticAssets();

// Seules les URL locales sont acceptées comme destination : pas de redirection ouverte.
app.MapGet("/login", (string? returnUrl) => Results.Challenge(
    new AuthenticationProperties { RedirectUri = IsLocalUrl(returnUrl) ? returnUrl : "/" },
    ["oidc"])).AllowAnonymous();

app.MapRazorComponents<App>();
app.MapDefaultEndpoints();
app.Run();

static bool IsLocalUrl(string? url) =>
    !string.IsNullOrEmpty(url)
    && url[0] == '/'
    && (url.Length == 1 || (url[1] != '/' && url[1] != '\\'));
