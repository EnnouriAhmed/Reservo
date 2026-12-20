var builder = DistributedApplication.CreateBuilder(args);

var database = builder.AddSqlServer("sql")
    .WithDataVolume("reservo-sql-data")
    .AddDatabase("reservo");

// Realm importé au premier démarrage depuis le dossier Keycloak/.
// Le volume conserve ensuite la configuration (mots de passe, secret client).
var keycloak = builder.AddKeycloak("keycloak", 8090)
    .WithDataVolume("reservo-keycloak-data")
    .WithRealmImport(Path.Combine(builder.AppHostDirectory, "Keycloak"));

// Jeu de démonstration d'une base neuve (true par défaut).
// Pour démarrer à vide : dotnet user-secrets set "Seed:DemoData" "false" --project src/Reservo.AppHost
var demoData = builder.Configuration["Seed:DemoData"] ?? "true";

var api = builder.AddProject<Projects.Reservo_ApiService>("apiservice")
    .WithEnvironment("Seed__DemoData", demoData)
    .WithReference(database)
    .WaitFor(database)
    .WaitFor(keycloak);

builder.AddProject<Projects.Reservo_Web>("webfrontend", launchProfileName: "https")
    .WithExternalHttpEndpoints()
    .WithReference(api)
    .WaitFor(api)
    .WaitFor(keycloak);

builder.Build().Run();
