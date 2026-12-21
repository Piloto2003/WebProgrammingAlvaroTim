using Android.App;
using Android.Runtime;

namespace MyHotels.Maui;

[Activity(Theme = "@style/Maui.MainTheme", MainLauncher = true, Exported = true)]
public class MainActivity : MauiAppCompatActivity
{
}

[Application]
public class MainApplication(IntPtr handle, JniHandleOwnership ownership)
    : MauiApplication(handle, ownership)
{
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
