# MyHotels · Day 6 | Web and MAUI verification

This incremental update targets the Day 5 v2 checkout on top of commit `670162b`. Use the folder containing `MyHotels.sln`. Keep your current solution, migration history, database and user secrets. This package has no Management or Data changes. The console projects run independently of the solution.

## 1. Check the starting point

Stop your apps. From the repository root in PowerShell, check your files before copying the update.

```powershell
git status --short
Test-Path .\MyHotels.Shared\Pages\Carrinho.razor
Test-Path .\MyHotels.API\Controllers\ReservationsController.cs
Test-Path .\MyHotels.Shared\Services\BookingClient.cs
```

All three should return True. If a file is missing, integrate Day 5 v2 first. Save your existing work in Git or a backup. Merge the folders from this ZIP into the solution root. Compare any local edits to the six existing files before replacing them.

- MyHotels.API/Repositories/CatalogRepository.cs keeps the SQL Server random ordering and supports SQLite in tests.
- MyHotels.Shared/MyHotels.Shared.csproj and Services/ApiAddress.cs read the local tunnel setting in Debug.
- MyHotels.Shared/Services/ApiClient.cs recognises an HTML or redirect response.
- MyHotels.Shared/Storefront.razor adds a collapsible diagnostics panel in Debug.
- MyHotels.Shared/Pages/Carrinho.razor clears private checkout state when the account changes.

## 2. Run the tests on your machine

Use the .NET 8 SDK. The first run restores NuGet packages. Run the following before starting Visual Studio debugging so that build output files are available.

```powershell
dotnet build MyHotels.Web
dotnet run --project Documentation/FlowQA
dotnet run --project Documentation/CheckoutChecks
```

FlowQA starts an in-process test server and uses a fresh SQLite database in memory, a random JWT key and fictional accounts. It checks Identity, access control, inventory, amounts, API response codes, booking history and Razor events. Expect `Passed 63 checks` on this version of the user interface. The UI selectors assume the Day 5 header sign-in form. If the team has moved sign-in to a separate page, adapt those selectors before interpreting a UI failure. CheckoutChecks comes from Day 5 v2.

The test database skips the SQL Server application lock. Activation and rejection are simulated by setting the respective status in test data. These tests do not exercise Management, migrations, LocalDB concurrency or a network tunnel.

For a quick local check, run MyHotels.API using its normal HTTPS profile with the populated demo database, then open a second PowerShell window at the solution root.

```powershell
dotnet run --project Documentation/TunnelQA -- --local
```

This checks https://localhost:7215/ with eight read-only requests. The Web frontend is at https://localhost:7213/. The local check leaves your Debug setting unchanged.

## 3. Connect the API through Visual Studio

1. Stop the local API if it is already running. Sign in to Visual Studio 2022 and set **only MyHotels.API** as the startup project. Select its API profile. Use a disposable demo database and fictional accounts.
2. Open the arrow next to the green Start button. Select **Dev Tunnels → Create a Tunnel**. Choose your account, a name such as MyHotelsDemo and **Persistent**. The project configuration assumes **Public** access so the app's HTTP client can reach the API without an interactive Microsoft login. Anyone with the URL can reach public endpoints while it runs. Keep Management on localhost and use no real data.
3. Select that tunnel in the same menu and press F5. In **View → Output**, choose **Dev Tunnels** under **Show output from**. Copy your API's HTTPS address ending in `.devtunnels.ms`. Keep the API running. Do not copy a login redirect, JWT, access token or query string.
4. In a separate PowerShell at the repository root, run the following and paste your own API URL at the prompt.

```powershell
dotnet run --project Documentation/TunnelQA
```

The expected result is 8/8. The program accepts the tunnel root or Swagger page. It saves the address only after all checks pass. The setting is in `.vs/MyHotels/tunnel.txt` and the most recent read-only log is in `.vs/MyHotels/tunnel-results.txt`. The repository ignores .vs. Do not commit the URL, credentials or binaries. A failed check leaves the previous setting intact.

| Request | Expected result |
| --- | --- |
| GET /health | 200 and status ok |
| GET /api/hotels and /api/categories | 200 and populated arrays |
| GET /api/accommodations?pageSize=1 | 200 and a valid bookable room |
| GET /api/accommodations/featured | 200 and a valid room |
| GET /api/accommodations?page=0 | 400 for invalid pagination |
| GET /api/auth/me and /api/reservations/mine without JWT | 401 on both |

A populated catalogue is a precondition. A 404 on the featured endpoint can mean that no room is bookable. If health fails, check the selected profile, the URL and the running API. HTML or redirects often indicate a login page or an incorrect URL. Keep HTTPS certificate checks enabled.

## 4. Test the actual hosts

Restart each frontend after setting the URL. The Debug build embeds the address in the shared Razor library. The Web server calls the tunnel even though its browser address remains localhost. Android uses the same embedded URL. On a phone, localhost would refer to the phone itself.

```powershell
dotnet run --project MyHotels.Web
```

For MAUI, open the solution in a second Visual Studio instance. Use the .NET 8 MAUI workload and select **MyHotels.Maui** in **Debug**. Rebuild and run **Windows Machine**, then an Android emulator or device. Keep the API running in the first instance. Avoid exposing other ASP.NET projects through the active tunnel.

On each host, expand **Connection check · Debug** at the bottom. Confirm it shows **Dev Tunnel** and the intended host. Click **Run checks** when signed out, then sign in as an active demo Client and repeat. Expect **8 of 8** followed by **10 of 10**. The extra requests validate the current account and its reservation history. The panel makes no bookings. A direct API result only verifies the local route.

If Web still reports a direct connection, check whether MyHotels__ApiUrl or the MyHotels API URL setting in Web overrides the shared default. Stop the clients, remove only that override for the test and rebuild. For a stale build use `dotnet clean MyHotels.Shared` and rebuild both hosts. Re-run setup if the tunnel address changes.

## 5. Record the live results

Use different future dates per run. All payments must be simulated. Use only a disposable set of rooms and users. Record the tested commit, platform and UTC time. Mask host names and personal details in shared evidence.

| Scenario | Expected result | Web | MAUI Windows | MAUI Android |
| --- | --- | --- | --- | --- |
| Tunnel and JWT | Dev Tunnel label, 8/8 then 10/10 | Pending | Pending | Pending |
| Navigation | Both rails move when overflowing. Filters, details and featured stay work | Pending | Pending | Pending |
| Mixed hotel | After one room is added, adding a second hotel leaves the basket unchanged | Pending | Pending | Pending |
| Dates and consent | Invalid dates block payment. Changing quantity or dates clears consent | Pending | Pending | Pending |
| Valid checkout | 3 rooms at EUR 125 for 2 nights total EUR 750. One paid, Pending receipt. Empty basket | Pending | Pending | Pending |
| Client isolation | Sign out, change account and check the first receipt is absent | Pending | Pending | Pending |
| Layout | No page overflow. Check touch, portrait and landscape where supported | Pending | Pending | Pending |

### Cross-host checks with the team

- In local Swagger, sign in through POST /api/auth/login and use Authorize with the returned access token. Verify that GET /api/reservations/mine contains the same ID, amount and payment flag as the receipt. Keep the token out of screenshots. Check the same record in local Management with Tim.
- For a room with a single free unit, send two overlapping bookings from distinct clients on Web and MAUI. Exactly one should succeed and the other should receive HTTP 409. Verify one saved booking. Test the next arrival on the previous departure date.
- Ask Tim to check rejection on the disposable database. Record the physical AvailableUnits before and after. Rejection should release the occupied dates once, leaving physical capacity unchanged. The Management version reviewed at 670162b also increases AvailableUnits. This issue is assigned to Developer A.
- If the connection drops during payment, check recent reservations before retrying. Avoid a second payment when the first request may have succeeded.

## 6. Close the test

Stop the clients and the API. Select **Dev Tunnels → None**. Remove the demo tunnel in Visual Studio when it is no longer needed. Reset the Debug setting from the solution root and rebuild before local development.

```powershell
dotnet run --project Documentation/TunnelQA -- --reset
```

The reset writes a local marker so an incremental build sees the change. Release excludes the embedded URL and hides the panel. Debug packages may contain the URL. Keep them private.

## Evidence and handover

QA-Evidence contains local CLI results and Chromium test output from an isolated SQLite fixture. The narrow layout was tested in a browser viewport. Replace pending entries only with observed results. Add the final client and staff demo credentials to the private submission documents, alongside the team's identification, ER model, business rules and populated database. Keep real credentials out of Git. This patch is a developer update and must be merged with the rest of the project before submission.

[Microsoft Learn · Dev tunnels in Visual Studio](https://learn.microsoft.com/en-us/aspnet/core/test/dev-tunnels?view=aspnetcore-8.0)
