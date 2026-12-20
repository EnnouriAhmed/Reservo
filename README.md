# Reservo — réservation de salles de réunion

Reservo permet aux collaborateurs d'un site de **trouver une salle libre et de la réserver en quelques secondes**, et aux gestionnaires de **piloter le parc de salles** (création, mise hors service, suivi de l'occupation, annulations).

Projet de fin de trimestre du cours .NET : Blazor (SSR) · ASP.NET Core Minimal API · EF Core / SQL Server · Keycloak (OpenID Connect) · Aspire.

---

## Sommaire

1. [Fonctionnalités et rôles](#fonctionnalités-et-rôles)
2. [Architecture](#architecture)
3. [Prérequis](#prérequis)
4. [Lancer l'application](#lancer-lapplication)
5. [Configurer Keycloak (premier lancement)](#configurer-keycloak-premier-lancement)
6. [Comptes de démonstration](#comptes-de-démonstration)
7. [Tests et intégration continue](#tests-et-intégration-continue)
8. [Référence : pages, API, données](#référence--pages-api-données)
9. [Dépannage (Docker / Aspire)](#dépannage-docker--aspire)

---

## Fonctionnalités et rôles

| Qui | Peut… |
|---|---|
| **Visiteur** (non connecté) | parcourir le catalogue, filtrer (bâtiment, capacité, équipement), chercher les salles **libres sur un créneau**, consulter le planning anonymisé d'une salle |
| **Membre** (`member`) | tout ce qui précède + réserver une salle, voir ses réservations, annuler les siennes |
| **Gestionnaire** (`manager`) | tout ce qui précède + créer / modifier les bâtiments et les équipements, créer / modifier / désactiver des salles, voir **toutes** les réservations (avec leur auteur), annuler n'importe laquelle, consulter le **taux d'occupation** par salle |

Règles métier appliquées par l'API :

- pas de chevauchement de réservations sur une même salle (contrôle dans une transaction sérialisable, `409 Conflict`) ;
- créneaux au quart d'heure, entre 7h00 et 21h00, sur une seule journée, de 15 min à 8 h, au plus 90 jours à l'avance ;
- nombre de participants ≤ capacité de la salle ; une salle inactive n'est pas réservable ;
- seul l'auteur ou un gestionnaire peut annuler ; une réservation terminée ne peut plus l'être ;
- le planning public n'expose **jamais** l'identité de la personne qui a réservé.

## Architecture

```text
Navigateur <── redirections OIDC ──> Keycloak (realm "reservo")
Navigateur ── cookie ──> Reservo.Web (Blazor SSR) ── access token ──> Reservo.ApiService ── EF Core ──> SQL Server
                                     └──────────── orchestrés par Reservo.AppHost (Aspire) ────────────┘
```

| Projet | Rôle |
|---|---|
| `src/Reservo.AppHost` | Orchestration Aspire : SQL Server, Keycloak (import du realm), API, front |
| `src/Reservo.ApiService` | API REST (Minimal API), validation, règles métier (`Services/`), endpoints regroupés par domaine (`Endpoints/`) |
| `src/Reservo.Persistence` | Entités, `ReservoDbContext`, jeu de données de démonstration |
| `src/Reservo.Contracts` | DTO, validateurs FluentValidation, noms de rôles et de politiques — partagés par l'API et le front |
| `src/Reservo.Web` | Front Blazor Web App en SSR statique, Bootstrap, clients HTTP typés (`Api/`) |
| `src/Reservo.ServiceDefaults` | Télémétrie, health checks, découverte de services, résilience HTTP |
| `tests/Reservo.Contracts.Tests` | Tests unitaires des validateurs |
| `tests/Reservo.ApiService.Tests` | Tests d'intégration de l'API (statuts HTTP, autorisations, règles) |

Choix notables :

- **Contrats séparés des entités** : le front ne référence pas la persistance.
- **Double contrôle d'accès** : les pages sont protégées par des politiques (`[Authorize(Policy = ...)]`) **et** l'API vérifie elle-même le jeton, le rôle et, pour l'annulation, le propriétaire de la ressource.
- **Validation partagée** : le même validateur FluentValidation s'exécute dans le formulaire (retour immédiat) et dans l'API (seule source de vérité) ; l'API ajoute les règles qui dépendent de la base (capacité, chevauchement).
- **Pas de rejeu des POST/PUT/DELETE** par la politique de résilience HTTP, pour ne pas créer deux réservations identiques.

## Prérequis

- [SDK .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0)
- [CLI Aspire](https://aspire.dev/get-started/install-cli/)
- Docker Desktop (ou un moteur de conteneurs compatible) **démarré**
- Ports libres : `7240` (front), `8090` (Keycloak)

Le certificat HTTPS de développement doit être approuvé : `dotnet dev-certs https --trust`.

## Lancer l'application

```bash
git clone https://github.com/EnnouriAhmed/Reservo.git && cd reservo
aspire run            # ou : dotnet run --project src/Reservo.AppHost
```

Ouvrez le dashboard Aspire (URL affichée dans la console), attendez que toutes les ressources soient *Running*, puis ouvrez `webfrontend` : **https://localhost:7240**.

Au premier démarrage, l'API crée la base `reservo` et insère un jeu de démonstration (2 bâtiments, 6 salles dont une inactive, 6 équipements, quelques réservations sur les prochains jours ouvrés).

### Avec ou sans jeu de démonstration

Le réglage `Seed:DemoData` (lu par l'AppHost et transmis à l'API) choisit le contenu d'une base neuve :

| Valeur | Base au premier démarrage |
|---|---|
| `true` (par défaut) | jeu de démonstration ci-dessus, prêt pour tester tous les rôles |
| `false` | base vide : le gestionnaire crée les bâtiments, les équipements puis les salles depuis **Gestion › Bâtiments & équipements** et **Gestion › Parc de salles** |

Pour démarrer sans jeu de démonstration :

```bash
dotnet user-secrets set "Seed:DemoData" "false" --project src/Reservo.AppHost
docker volume rm reservo-sql-data
aspire run
```

Le jeu de démonstration n'est inséré que dans une base vide : changer le réglage n'a d'effet qu'après suppression du volume `reservo-sql-data` (AppHost arrêté). Pour revenir au jeu de démonstration : `dotnet user-secrets remove "Seed:DemoData" --project src/Reservo.AppHost`, puis supprimer de nouveau le volume. Le volume Keycloak (`reservo-keycloak-data`) n'est pas concerné : comptes et secret client sont conservés.

Les réservations de démonstration sont datées du prochain jour ouvré **par rapport au jour où la base a été créée**. Pour les recaler sur la date du jour, supprimez le volume `reservo-sql-data` avant de relancer.

> Les pages publiques fonctionnent tout de suite. Pour se connecter, il faut d'abord configurer Keycloak (une seule fois, voir ci-dessous) : le front refuse de démarrer sans secret client.

## Configurer Keycloak (premier lancement)

Le realm `reservo` est importé automatiquement depuis `src/Reservo.AppHost/Keycloak/reservo-realm.json`. Conformément aux consignes, **aucun mot de passe ni secret n'est versionné** : ils sont définis localement.

1. Dans le dashboard Aspire, ouvrez la ressource `keycloak` et connectez-vous à la console d'administration avec les identifiants admin affichés par Aspire (paramètre `keycloak-password`).
2. Sélectionnez le realm **reservo**.
3. **Utilisateurs** → pour `alice`, `bob` et `carla` : onglet *Credentials* → *Set password*, décochez *Temporary*. Dans l'onglet *Details*, retirez l'action requise *Update Password*.
4. **Clients** → `reservo-web` → onglet *Credentials* → copiez le *Client secret*.
5. Enregistrez ce secret dans les user-secrets du front (jamais dans un fichier versionné) :

   ```bash
   dotnet user-secrets set "Authentication:ClientSecret" "<secret-copié>" --project src/Reservo.Web
   ```

6. Relancez l'AppHost.

Vérification : `https://localhost:8090/realms/reservo/.well-known/openid-configuration` doit répondre, avec un `issuer` égal à `https://localhost:8090/realms/reservo`.

> **Volume Keycloak** : le realm n'est importé que s'il n'existe pas encore. Les mots de passe et le secret sont donc conservés d'un lancement à l'autre. Pour repartir de zéro, arrêtez l'AppHost et supprimez le volume `reservo-keycloak-data` (`docker volume rm reservo-keycloak-data`).

## Comptes de démonstration

| Utilisateur | Rôles | À montrer |
|---|---|---|
| `alice` | `member` | réserver, voir et annuler ses réservations ; accès refusé aux pages de gestion |
| `bob` | `member` | ne peut pas annuler la réservation d'Alice (403 côté API) |
| `carla` | `member`, `manager` | gestion du parc, toutes les réservations, taux d'occupation, annulation de n'importe quelle réservation |

Les mots de passe sont ceux que vous avez définis à l'étape précédente.

## Tests et intégration continue

```bash
dotnet test Reservo.slnx
```

- `Reservo.Contracts.Tests` : règles de validation (horaires, durée, quart d'heure, capacité…), avec une horloge figée.
- `Reservo.ApiService.Tests` : l'API complète démarrée en mémoire (`WebApplicationFactory`) avec SQLite et un schéma d'authentification de test qui émet les mêmes claims que Keycloak. Vérifie les 401/403/409/400, l'anonymisation du planning, l'annulation par l'auteur ou un gestionnaire, la recherche de créneaux libres, la gestion des bâtiments et équipements, et le démarrage sans jeu de démonstration.
  Ces tests ne remplacent pas un parcours réel avec Keycloak (signature des jetons, redirections) : à vérifier à la main avant la démo.

La CI GitHub Actions (`.github/workflows/ci.yml`) restaure, compile en Release et lance tous les tests à chaque push et pull request sur `main`. Les résultats (`.trx`) sont publiés en artefact.

## Référence : pages, API, données

### Pages

| Page | Accès | Contenu |
|---|---|---|
| `/` | public | présentation, recherche rapide d'un créneau |
| `/rooms` | public | catalogue filtrable, recherche de salles libres, lien « Réserver ce créneau » |
| `/rooms/{id}` | public | fiche salle, planning du jour (frise), navigation jour par jour |
| `/rooms/{id}/book` | membre | formulaire de réservation, frise d'occupation du jour choisi |
| `/my-bookings` | membre | réservations à venir (annulables) et historique |
| `/manage/rooms` | gestionnaire | parc de salles, y compris inactives |
| `/manage/rooms/new`, `/manage/rooms/{id}` | gestionnaire | création / modification d'une salle et de ses équipements |
| `/manage/catalog` | gestionnaire | liste des bâtiments et des équipements |
| `/manage/buildings/new`, `/manage/buildings/{id}` | gestionnaire | création / modification d'un bâtiment |
| `/manage/equipments/new`, `/manage/equipments/{id}` | gestionnaire | création / modification d'un équipement |
| `/manage/bookings` | gestionnaire | toutes les réservations d'une période, taux d'occupation, annulation |

### API

| Méthode | Route | Accès |
|---|---|---|
| GET | `/api/buildings`, `/api/equipments` | public |
| GET | `/api/rooms?buildingId&minCapacity&equipmentId&freeFrom&freeTo` | public (`includeInactive=true` : gestionnaire) |
| GET | `/api/rooms/{id}` | public |
| GET | `/api/rooms/{id}/schedule?date=yyyy-MM-dd` | public, sans identité |
| GET | `/api/bookings/mine` | membre |
| POST | `/api/bookings` | membre — `201`, `400`, `404`, `409` |
| DELETE | `/api/bookings/{id}` | membre (auteur) ou gestionnaire — `204`, `403`, `404`, `409` |
| GET | `/api/bookings?from&to&roomId&includeCancelled` | gestionnaire |
| GET | `/api/stats/occupancy?from&to` | gestionnaire |
| POST / PUT | `/api/rooms`, `/api/rooms/{id}` | gestionnaire |
| POST / PUT | `/api/buildings`, `/api/buildings/{id}` | gestionnaire — nom unique |
| POST / PUT | `/api/equipments`, `/api/equipments/{id}` | gestionnaire — nom unique |

Le document OpenAPI est exposé en développement sur `/openapi/v1.json` (API). `src/Reservo.ApiService/Reservo.ApiService.http` contient des requêtes d'exemple.

### Modèle de données

```mermaid
erDiagram
    Building ||--o{ Room : contient
    Room }o--o{ Equipment : "dispose de (RoomEquipments)"
    Room ||--o{ Booking : "est réservée par"

    Building {
        int Id PK
        string Name
        string Address
    }
    Room {
        int Id PK
        string Name
        string Description
        int Capacity
        bool IsActive
        int BuildingId FK
    }
    Equipment {
        int Id PK
        string Name
    }
    Booking {
        int Id PK
        string Title
        datetime Start
        datetime End
        int Attendees
        string OwnerUsername
        datetime CreatedAt
        datetime CancelledAt
        string CancelledBy
        int RoomId FK
    }
```

Cinq tables : `Buildings`, `Rooms`, `Equipments`, `RoomEquipments` (association), `Bookings`. Les annulations sont logiques (`CancelledAt`) pour conserver l'historique. Les heures sont des heures locales du site (Europe/Paris).

La base est créée par `EnsureCreated` au démarrage en développement. Après une modification du modèle, supprimez le volume `reservo-sql-data` pour la recréer.

## Dépannage (Docker / Aspire)

- **Port 7240 ou 8090 occupé** : changez ensemble l'URL du profil `https` de `src/Reservo.Web/Properties/launchSettings.json` et les URI de redirection du client `reservo-web` dans Keycloak.
- **« ClientSecret absent » au démarrage du front** : étape 5 de la configuration Keycloak.
- **Session expirée** : la session web dure autant que le jeton d'accès (30 min, réglage `accessTokenLifespan` du realm). La reconnexion réutilise la session Keycloak sans redemander le mot de passe.
- **Docker ou Aspire indisponible** (solution de secours, qui ne remplace pas le lancement Aspire attendu) :
  1. Lancez SQL Server et Keycloak à la main :

     ```bash
     docker run -d --name reservo-sql -e ACCEPT_EULA=Y -e "MSSQL_SA_PASSWORD=<mot-de-passe-local>" -p 1433:1433 mcr.microsoft.com/mssql/server:2022-latest
     docker run -d --name reservo-keycloak -p 8090:8080 -e KC_BOOTSTRAP_ADMIN_USERNAME=admin -e "KC_BOOTSTRAP_ADMIN_PASSWORD=<mot-de-passe-local>" \
       -v "$PWD/src/Reservo.AppHost/Keycloak:/opt/keycloak/data/import" quay.io/keycloak/keycloak:26.0 start-dev --import-realm
     ```

     Keycloak est alors en HTTP : remplacez `https://localhost:8090` par `http://localhost:8090` dans les `appsettings.Development.json` de l'API et du front.
  2. Donnez la chaîne de connexion à l'API, en user-secret :

     ```bash
     dotnet user-secrets init --project src/Reservo.AppHost
     dotnet user-secrets set "ConnectionStrings:reservo" "Server=localhost,1433;Database=reservo;User Id=sa;Password=<mot-de-passe-local>;TrustServerCertificate=True" --project src/Reservo.AppHost
     ```

  3. Indiquez au front où trouver l'API (la découverte de services lit cette clé quand Aspire n'est pas là) :

     ```bash
     dotnet user-secrets set "Services:apiservice:https:0" "https://localhost:7379" --project src/Reservo.Web
     ```

  4. Lancez l'API puis le front, chacun dans un terminal :

     ```bash
     dotnet run --project src/Reservo.AppHost --launch-profile https
     dotnet run --project src/Reservo.Web --launch-profile https
     ```
