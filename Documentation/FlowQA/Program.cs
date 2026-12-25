using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MyHotels.API.Controllers;
using MyHotels.Contracts;
using MyHotels.Data;
using MyHotels.Data.Entities;
using MyHotels.Shared;
using MyHotels.Shared.Services;
using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;

// Test server only. Never use a real connection string or production signing key here.
Environment.SetEnvironmentVariable("Jwt__Key", Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
Environment.SetEnvironmentVariable("ConnectionStrings__MyHotels", "Data Source=:memory:");
Environment.SetEnvironmentVariable("Logging__LogLevel__Default", "Error");
await using var conn = new SqliteConnection("Data Source=:memory:");
await conn.OpenAsync();
await using var app = new WebApplicationFactory<ReservationsController>().WithWebHostBuilder(builder =>
{
    builder.UseEnvironment("Testing");
    builder.ConfigureServices(services =>
    {
        services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
        services.RemoveAll<ApplicationDbContext>();
        services.AddDbContext<ApplicationDbContext>(o => o.UseSqlite(conn).AddInterceptors(new SkipAppLock()));
    });
});
using var client = app.CreateClient(new WebApplicationFactoryClientOptions
{
    BaseAddress = new Uri("https://localhost/"),
    AllowAutoRedirect = false,
    HandleCookies = false
});
int num = 0;
void Check(bool ok, string name)
{
    if (!ok) throw new Exception($"FAIL {name}");
    Console.WriteLine($"PASS {++num} {name}");
}
async Task WithDb(Func<ApplicationDbContext, IServiceProvider, Task> cb)
{
    using var scope = app.Services.CreateScope();
    await cb(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(), scope.ServiceProvider);
}
await WithDb(async (db, sp) =>
{
    if (!db.Database.IsSqlite()) throw new Exception("Test database was not isolated.");
    await db.Database.EnsureCreatedAsync();
    var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
    Check((await roles.CreateAsync(new IdentityRole("Client"))).Succeeded, "client role");
    db.Hotels.AddRange(new Hotel { Id = 1, Name = "Hotel A", Location = "A" }, new Hotel { Id = 2, Name = "Hotel B", Location = "B" });
    db.Categories.Add(new Category { Id = 1, Name = "Deluxe" });
    Accommodation Room(int id, int h, decimal p, int q = 3) => new() { Id = id, Name = $"room {id}", HotelId = h, CategoryId = 1, PricePerNight = p, Description = "Test", AvailableUnits = q };
    db.Accommodations.AddRange(Room(1, 1, 125), Room(2, 1, 150, 200), Room(3, 2, 170), Room(4, 1, 99999999.99m), Room(5, 1, 0.01m));
    await db.SaveChangesAsync();
});
var api = new ApiClient(client);
var catalog = new CatalogClient(api);
using var state = new JwtAuthStateProvider();
var auth = new AuthClient(api, state);
var bc = new BookingClient(api, state);
var today = DateOnly.FromDateTime(DateTime.Today);
var one = new CheckoutItem(1, 3, 125);
var two = new CheckoutItem(2, 1, 150);
CheckoutRequest Req(params CheckoutItem[] items) => new(today.AddDays(1), today.AddDays(3), items, true);
Check((await client.PostAsJsonAsync("api/reservations", Req(one))).StatusCode == HttpStatusCode.Unauthorized, "anonymous checkout denied");
var available = await catalog.Rooms(1, null, 1);
Check(available.Length == 4, "catalog top-level data");
var cart = new CartService();
var room = available.Single(x => x.Id == 2);
Check(cart.Add(room, 100) == null && cart.Add(room) != null && cart.Count == 100, "cart caps at 100 even when capacity is higher");
Check(cart.Add(await catalog.Detail(3)) != null, "cart refuses mixed hotel");
cart.Clear();
const string password = "Test123!Local";
async Task Login(string email)
{
    var a = await auth.Register(new RegisterRequest(email, password, "Jane", "Doe", "111111111", "912345678"));
    Check(a.Status == "Pending", "registered pending");
    try { await auth.Login(new LoginRequest(email, password)); throw new Exception("Pending login"); }
    catch (ApiException ex) { Check(ex.Status == HttpStatusCode.Forbidden, "pending login denied"); }
    await WithDb(async (db, sp) => { var u = await db.Users.SingleAsync(u => u.Id == a.Id); u.Status = "Active"; await db.SaveChangesAsync(); });
    var active = await auth.Login(new LoginRequest(email, password));
    Check(active.Id == a.Id, "authenticated client");
}
await Login("demo1@example.test");
async Task Reject(CheckoutRequest req, int status, string name)
{
    try { await bc.Checkout(req); throw new Exception("unexpected success " + name); }
    catch (ApiException ex) { Check((int?)ex.Status == status, name + " HTTP " + (int?)ex.Status); }
}
await Reject(Req(), 400, "empty cart");
await Reject(Req(one) with { ConfirmSimulatedPayment = false }, 400, "no consent");
await Reject(Req(one) with { CheckOutDate = today.AddDays(1) }, 400, "zero nights");
await Reject(Req(one) with { CheckInDate = today.AddDays(-1) }, 400, "past arrival");
await Reject(Req(two with { Quantity = 0 }), 400, "zero quantity");
await Reject(Req(two with { Quantity = 101 }), 400, "101 units");
await Reject(Req(one, one), 400, "duplicate lines");
await Reject(Req(one, new(3, 1, 170)), 400, "two hotels");
await Reject(Req(one with { ExpectedUnitPrice = 1 }), 409, "price changed");
await Reject(Req(one with { Quantity = 4 }), 409, "too many units");
await Reject(Req(one, new(4, 1, 99999999.99m)), 400, "amount exceeds decimal(10,2)");
Check((await bc.Mine()).Length == 0, "no partial writes");
var receipt = await bc.Checkout(Req(one));
Check(receipt.TotalAmount == 750 && receipt.IsPaid && receipt.Status == "Pending", "3 x 125 x 2 paid and pending");
await WithDb(async (db, sp) =>
{
    var saved = await db.Reservations.Include(r => r.Items).SingleAsync();
    Check(saved.PaidAt != null && saved.Items.Single().Quantity == 3 && saved.Items.Single().UnitPricePerNight == 125, "persisted reservation and items");
});
await Reject(Req(one), 409, "overlap rejected");
await Reject(Req(two, one), 409, "multi-line rollback");
var next = await bc.Checkout(Req(one) with { CheckInDate = today.AddDays(3), CheckOutDate = today.AddDays(4) });
Check(next.TotalAmount == 375, "adjacent dates accepted");
await WithDb(async (db, sp) =>
{
    var saved = await db.Reservations.SingleAsync(r => r.Id == receipt.Id); saved.Status = "Rejected"; await db.SaveChangesAsync();
    Check((await db.Accommodations.SingleAsync(a => a.Id == 1)).AvailableUnits == 3, "rejection does not raise physical capacity");
});
var replaced = await bc.Checkout(Req(one, two));
Check(replaced.TotalAmount == 1050, "released nights and multi-line total");
await Reject(Req(one), 409, "no duplicate capacity after rejection");
Check((await bc.Checkout(Req(two with { Quantity = 100 }))).TotalAmount == 30000, "100 units accepted");
Check((await bc.Checkout(Req(new CheckoutItem(4, 1, 99999999.99m)) with { CheckOutDate = today.AddDays(2) })).TotalAmount == 99999999.99m, "max amount accepted");
Check((await bc.Checkout(Req(new CheckoutItem(5, 1, 0.01m)) with { CheckOutDate = today.AddDays(2) })).TotalAmount == 0.01m, "min amount accepted");
Check((await bc.Mine()).Length == 6, "correct purchase history");
auth.Logout();
await Login("demo2@example.test");
Check((await bc.Mine()).Length == 0, "client isolation");
var probes = await TunnelChecks.Run(client);
foreach (var probe in probes)
    Check(probe.Passed, "in-process GET " + probe.Name + " " + probe.Detail);
Check(probes.Count == 8, "eight anonymous probes completed");
Check(TunnelChecks.TryRoot("https://example-7215.euw.devtunnels.ms/swagger/index.html", out var url)
    && url.AbsolutePath == "/", "Swagger URL normalized");
foreach (var bad in new[] { "http://example.euw.devtunnels.ms/", "https://example.devtunnels.ms.invalid/",
    "https://a@b.devtunnels.ms", "https://x.devtunnels.ms/?token=demo", "https://x.devtunnels.ms/api" })
    Check(!TunnelChecks.TryRoot(bad, out _), "reject malformed or non-tunnel URL");

// Exercise the actual Razor components in memory. JS interop is stubbed, no physical device is used.
using (var context = new Bunit.TestContext())
{
    context.JSInterop.Mode = JSRuntimeMode.Loose;
    context.Services.RemoveAll<Microsoft.AspNetCore.Authorization.IAuthorizationService>();
    context.Services.RemoveAll<Microsoft.AspNetCore.Authorization.IAuthorizationPolicyProvider>();
    context.Services.AddMyHotels("https://localhost/");
    context.Services.AddSingleton(client);
    var root = context.RenderComponent<Storefront>();
    var timeout = TimeSpan.FromSeconds(10);
    // Keep lookup and dispatch together. Login may trigger several renders before it finishes.
    Task Click(string selector) => root.InvokeAsync(() => root.Find(selector).ClickAsync(new MouseEventArgs()));
    Task Change(string selector, object value) => root.InvokeAsync(() =>
        root.Find(selector).ChangeAsync(new ChangeEventArgs { Value = value }));
    root.WaitForState(() => root.FindAll("article").Count == 5 && root.FindAll("button.hotel:disabled").Count == 0, timeout);
    Check(root.FindAll(".hotel").Count == 2, "two hotels rendered");
    await Click(".hotel");
    root.WaitForState(() => root.FindAll("article").Count == 4 && root.FindAll("button.hotel:disabled").Count == 0, timeout);
    Check(root.FindAll("article").All(a => a.TextContent.Contains("Hotel A")), "hotel filter");
    await Click("article button.primary");
    root.WaitForState(() => root.Find(".basket-link").TextContent.Contains("1"), timeout);
    Check(root.Find(".basket-link").TextContent.Contains("1"), "anonymous cart");
    var nav = context.Services.GetRequiredService<NavigationManager>();
    await root.InvokeAsync(() => nav.NavigateTo("carrinho"));
    root.WaitForState(() => root.FindAll(".booking-line").Count == 1 &&
        root.FindAll(".summary h2").Any(h => h.TextContent == "Hotel A"), timeout);
    Check(root.FindAll(".pay").Count == 0, "anonymous checkout requires sign-in");
    await Click("header button.plain");
    root.WaitForState(() => root.FindAll("input[type=email]").Count == 1, timeout);
    await Change("input[type=email]", "demo2@example.test");
    await Change("input[type=password]", password);
    await root.InvokeAsync(() => root.Find("form").SubmitAsync());
    root.WaitForState(() => root.FindAll(".pay").Count == 1 && root.FindAll("form").Count == 0, timeout);
    Check(root.Find(".pay").HasAttribute("disabled"), "payment disabled until consent");
    await Change(".dates label:first-child input", today.AddDays(10).ToString("yyyy-MM-dd"));
    await Change(".dates label:last-child input", today.AddDays(12).ToString("yyyy-MM-dd"));
    await Change(".confirm input", true);
    await Click(".qty button:last-child");
    root.WaitForState(() => root.Find(".basket-link").TextContent.Contains("2"), timeout);
    Check(root.Find(".pay").HasAttribute("disabled"), "quantity change resets consent");
    await Click(".qty button:last-child");
    root.WaitForState(() => root.Find(".pay").TextContent.Contains("750.00"), timeout);
    Check(root.Find(".pay").TextContent.Contains("750.00"), "checkout shows 3 x 125 x 2");
    await Change(".confirm input", true);
    await Click(".pay");
    root.WaitForState(() => root.FindAll(".receipt").Count == 1, timeout);
    Check(root.Find(".receipt").TextContent.Contains("Pending"), "receipt rendered after API success");
    Check(root.Find(".basket-link").TextContent.Contains("0"), "basket cleared");
    var actual = await bc.Mine();
    Check(actual.Length == 1 && actual[0].IsPaid && actual[0].TotalAmount == 750m,
        "checkout persisted for the correct account");
#if DEBUG
    var connection = root.FindComponent<MyHotels.Shared.Components.ConnectionCheck>();
    await Click("details.wrap button");
    connection.WaitForState(() => connection.Markup.Contains("10 of 10 passed"), timeout);
    Check(connection.Markup.Contains("10 of 10 passed"), "signed-in panel probes");
#else
    Check(root.FindAll("details.wrap").Count == 0, "test panel hidden in Release");
#endif
    await Click("header button.plain");
    root.WaitForState(() => root.FindAll(".receipt").Count == 0, timeout);
    Check(root.FindAll(".receipt").Count == 0, "sign-out hides receipt");
}
Console.WriteLine($"Passed {num} checks");

sealed class SkipAppLock : DbCommandInterceptor
{
    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command,
        CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default) =>
        ValueTask.FromResult(command.CommandText.Contains("sys.sp_getapplock") ?
            InterceptionResult<int>.SuppressWithResult(0) : result);
}

