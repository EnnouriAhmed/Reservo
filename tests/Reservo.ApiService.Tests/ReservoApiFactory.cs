using System.Data.Common;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Reservo.Persistence;

namespace Reservo.ApiService.Tests;

/// <summary>
/// API complète en mémoire : SQLite à la place de SQL Server, horloge figée et
/// schéma d'authentification de test à la place de Keycloak. Ces tests vérifient
/// les règles et les politiques ; ils ne prouvent pas l'intégration réelle avec Keycloak.
/// </summary>
/// <param name="demoData">À <c>false</c>, l'API démarre sans jeu de démonstration (base vide).</param>
public sealed class ReservoApiFactory(bool demoData = true) : WebApplicationFactory<Program>
{
    /// <summary>Lundi 7 décembre 2026, 8h00. Le jeu de démo réserve le mardi et le mercredi suivants.</summary>
    public static readonly DateTime Now = new(2026, 12, 7, 8, 0, 0);

    public static DateTime Tuesday => Now.Date.AddDays(1);

    private readonly DbConnection connection = new SqliteConnection("DataSource=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        connection.Open();

        builder.UseEnvironment("Development"); // Création et remplissage de la base au démarrage.
        builder.UseSetting("ConnectionStrings:reservo", "Server=non-utilise");
        builder.UseSetting("Authentication:Authority", "https://idp.invalid/realms/reservo");
        builder.UseSetting("Authentication:Audience", "reservo-api");
        builder.UseSetting("Seed:DemoData", demoData ? "true" : "false");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<ReservoDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ReservoDbContext>>();
            services.AddDbContext<ReservoDbContext>(options => options.UseSqlite(connection));

            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(new FixedTimeProvider(new DateTimeOffset(Now, TimeSpan.Zero)));

            services.AddAuthentication(TestAuthHandler.Scheme)
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.Scheme, _ => { });
        });
    }

    public HttpClient Anonymous() => CreateClient();

    public HttpClient As(string username, params string[] roles)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.UserHeader, username);
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, string.Join(',', roles));
        return client;
    }

    public HttpClient Alice() => As("alice", "member");

    public HttpClient Bob() => As("bob", "member");

    public HttpClient Carla() => As("carla", "member", "manager");

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            connection.Dispose();
    }
}

internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}
