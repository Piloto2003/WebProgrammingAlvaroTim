# MyHotels | Project setup

Open MyHotels.sln in Visual Studio Community 2022 with .NET 8, ASP.NET and web development, .NET MAUI, and SQL Server LocalDB. Restore NuGet packages. Use matching .NET 8 MAUI workloads. The first restore resolves the latest available 8.0 servicing packages. Agree on exact versions before generating migrations.

## Project boundaries

- MyHotels.Data owns ApplicationUser, ApplicationDbContext, entity configurations and migrations. Both server applications use the same LocalDB database on the same Windows account.
- MyHotels.Contracts owns public request and response DTOs. Keep these independent of EF and Identity.
- MyHotels.API exposes HTTP endpoints. Use this as the startup project for migrations.
- MyHotels.Management uses Data directly. Keep staff-only pages here.
- MyHotels.Shared is the public Razor class library. Put public components, CSS and API clients here.
- MyHotels.Web and MyHotels.Maui host the same Home component. Keep platform-specific code in the hosts.

## Smoke checks

Start each server project with its Visual Studio development profile. Web serves the shared home page, Management serves a placeholder, and API exposes /swagger and /health. Health only checks the process. Select Windows Machine or an Android emulator for the hybrid client. Apple targets require a Mac build environment. Tizen has no target in this scaffold yet.

After agreeing on the entity model, run these from the solution folder with the EF Core 8 CLI installed.

```powershell
dotnet ef migrations add InitialCreate --project MyHotels.Data --startup-project MyHotels.API --output-dir Migrations
dotnet ef database update --project MyHotels.Data --startup-project MyHotels.API
```

## Remaining work

Implement the hotel domain, roles and Identity sign-in, JWT, authorization, Dev Tunnel and API clients, reservations, management screens, demo data and documentation. No real credentials or database files belong in Git. Include the populated database separately in the final Moodle archive.
