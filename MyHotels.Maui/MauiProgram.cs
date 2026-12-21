using Microsoft.AspNetCore.Components.WebView.Maui;

namespace MyHotels.Maui;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
        builder.Services.AddMauiBlazorWebView();
        return builder.Build();
    }
}

public class App : Application
{
    public App()
    {
        var view = new BlazorWebView { HostPage = "wwwroot/index.html" };
        view.RootComponents.Add(new RootComponent
        {
            Selector = "#app",
            ComponentType = typeof(MyHotels.Shared.Home)
        });
        MainPage = new ContentPage { Content = view };
    }
}
