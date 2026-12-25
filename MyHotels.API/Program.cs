using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using MyHotels.API.Repositories;
using MyHotels.API.Services;
using MyHotels.Data;
using MyHotels.Data.Identity;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;
var services = builder.Services;
var connection = config.GetConnectionString("MyHotels")
    ?? throw new InvalidOperationException("Missing ConnectionStrings:MyHotels.");
services.AddDbContext<ApplicationDbContext>(o => o.UseSqlServer(connection));
services.AddIdentityCore<ApplicationUser>(o => o.User.RequireUniqueEmail = true)
    .AddRoles<IdentityRole>().AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager().AddDefaultTokenProviders();

var secret = config["Jwt:Key"];
if (string.IsNullOrWhiteSpace(secret) || Convert.FromBase64String(secret).Length < 32)
    throw new InvalidOperationException("Set Jwt:Key to at least 32 random bytes encoded in Base64 using user-secrets.");
var jwt = new JwtSettings(config["Jwt:Issuer"]!, config["Jwt:Audience"]!,
    new SymmetricSecurityKey(Convert.FromBase64String(secret)));
services.AddSingleton(jwt);
services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;
    o.IncludeErrorDetails = false;
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true, ValidIssuer = jwt.Issuer,
        ValidateAudience = true, ValidAudience = jwt.Audience,
        ValidateLifetime = true, ClockSkew = TimeSpan.FromSeconds(30),
        ValidateIssuerSigningKey = true, IssuerSigningKey = jwt.Key,
        ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
        RoleClaimType = "role", NameClaimType = "sub"
    };
    o.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var id = context.Principal?.FindFirst("sub")?.Value;
            var users = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
            var user = id is null ? null : await users.FindByIdAsync(id);
            if (user is null || user.Status != "Active" || !await users.IsInRoleAsync(user, AuthService.Client)
                || await users.IsLockedOutAsync(user))
                context.Fail("Client is no longer active.");
        }
    };
});
services.AddAuthorization();
services.AddScoped<AuthService>();
services.AddScoped<CatalogRepository>();
services.AddScoped<CatalogService>();
services.AddScoped<BookingRepository>();
services.AddScoped<BookingService>();
services.AddProblemDetails(options => options.CustomizeProblemDetails = ctx =>
    ctx.ProblemDetails.Extensions.TryAdd("code", $"http_{ctx.ProblemDetails.Status}"));
services.AddControllers().ConfigureApiBehaviorOptions(o =>
{
    o.InvalidModelStateResponseFactory = context =>
    {
        var error = new Microsoft.AspNetCore.Mvc.ValidationProblemDetails(context.ModelState)
        {
            Status = 400, Title = "Invalid request.", Extensions = { ["code"] = "invalid_request" }
        };
        return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(error)
            { ContentTypes = { "application/problem+json" } };
    };
});
services.AddCors(options => options.AddPolicy("Frontend", policy =>
    policy.WithOrigins(config.GetSection("Cors:Origins").Get<string[]>() ?? Array.Empty<string>())
        .AllowAnyMethod().WithHeaders("Content-Type", "Authorization", "X-Tunnel-Skip-AntiPhishing-Page")));
services.AddEndpointsApiExplorer();
services.AddSwaggerGen(o =>
{
    o.SwaggerDoc("v1", new OpenApiInfo { Title = "MyHotels API", Version = "v1" });
    o.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "MyHotels.API.xml"));
    o.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT",
        Description = "Paste the access token without the Bearer prefix."
    });
    o.OperationFilter<MyHotels.API.ClientSecurityFilter>();
});

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseHttpsRedirection();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
app.Run();
