$root = Split-Path -Parent $PSScriptRoot
$required = @(
    'MyHotels.Maui/MauiProgram.cs'
    'MyHotels.Web/Program.cs'
    'MyHotels.Web/App.razor'
    'MyHotels.Shared/_Imports.razor'
    'MyHotels.Shared/Storefront.razor'
    'MyHotels.Shared/MyHotels.Shared.csproj'
    'MyHotels.Shared/Home.razor'
    'Documentation/Frontend.md'
    'MyHotels.Maui/wwwroot/index.html'
    'MyHotels.Shared/wwwroot/app.css'
    'MyHotels.Shared/wwwroot/rails.js'
    'MyHotels.Shared/Services/Presentation.cs'
    'MyHotels.Shared/Services/JwtAuthStateProvider.cs'
    'MyHotels.Shared/Services/CartService.cs'
    'MyHotels.Shared/Services/ApiClient.cs'
    'MyHotels.Shared/Services/ApiAddress.cs'
    'MyHotels.Shared/Components/StoreLayout.razor'
    'MyHotels.Shared/Components/Rail.razor'
    'MyHotels.Shared/Components/StayImage.razor'
)
$missing = @($required | Where-Object { -not (Test-Path -LiteralPath (Join-Path $root $_)) })
if ($missing.Count) { throw ("Missing files: " + ($missing -join ', ')) }
Write-Output "Frontend files present. Building the Web host..."
dotnet build (Join-Path $root 'MyHotels.Web/MyHotels.Web.csproj')
if ($LASTEXITCODE -ne 0) { throw 'Web build failed.' }
