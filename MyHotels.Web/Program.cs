using MyHotels.Shared;
using MyHotels.Shared.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddMyHotels(builder.Configuration["MyHotels:ApiUrl"] ?? ApiAddress.Default);

var app = builder.Build();
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAntiforgery();
app.MapRazorComponents<MyHotels.Web.App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(typeof(Storefront).Assembly);
app.Run();
