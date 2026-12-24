# MyHotels API | First integration

Copy the two directories into the existing solution. Preserve all unrelated files. This patch replaces API Program.cs, appsettings.json and MyHotels.API.csproj. Its only project file change from the supplied version is UserSecretsId. Use .NET 8 from the solution root. Prerequisites are the shared Data model from Developer A, the initial migration and SQL Server LocalDB.

## First run in PowerShell

```powershell
dotnet --version
dotnet build .\MyHotels.API\MyHotels.API.csproj
dotnet dev-certs https --trust
$key = New-Object byte[] 32
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$rng.GetBytes($key)
$rng.Dispose()
dotnet user-secrets set "Jwt:Key" ([Convert]::ToBase64String($key)) --project .\MyHotels.API
```

Generate the key once per machine. Replacing it invalidates issued tokens. Do not commit it. Once Developer A publishes the initial migration, apply it using the team's EF Core 8 CLI and start Management once to seed roles and records.

```powershell
dotnet ef database update --project MyHotels.Data --startup-project MyHotels.Management
dotnet run --project MyHotels.Management
```

Use a second terminal for the API. The following assumes the original API launch profile. Check the actual HTTPS port printed by the server.

```powershell
dotnet run --project MyHotels.API --launch-profile API
```

Open https://localhost:7215/swagger and run the read-only local checks in another terminal.

```powershell
.\MyHotels.API\SmokeTest.ps1 -BaseUrl https://localhost:7215
```

Health checks the process only. The catalog requires the database. A featured response of 404 is expected only if no bookable rooms exist. Check the Web launch profile against Cors:Origins. For later tunnel testing use the API tunnel HTTPS URL and send X-Tunnel-Skip-AntiPhishing-Page: true from the shared client. No tunnel is provisioned by this patch.

## Manual Identity test with fictional data

POST /api/auth/register

```json
{
  "email":"demo@example.test",
  "password":"Example!42Local",
  "firstName":"Demo",
  "lastName":"Client",
  "mobilePhone":"912345678",
  "taxId":"123456789"
}
```

Expect 200 with Pending. POST /api/auth/login with only email and password. Expect 403 until staff activate this account in Management. Repeat after activation and expect 200. Paste accessToken into Swagger Authorize. GET /api/auth/me should return 200. Deactivate the account and repeat with the same token. Expect 401. Wrong password should also return 401. Use only disposable test credentials locally.

## Integration assumptions

The handoff specifies MyHotels.Data.Entities and MyHotels.Data.Identity. Verify string TaxId, MobilePhone and Status, a DateTime-compatible RegisteredAt, and integer StarRating against the actual classes. Validate field limits against Data before merging. Registration uses Identity stores in a transaction. The catalog uses EF projections. The API does not create migrations, seed roles or change the schema. Checkout, date-specific inventory, reservation history and favorites remain separate tasks.
