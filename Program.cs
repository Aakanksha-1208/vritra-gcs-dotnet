using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using VritraGcsWeb.Data;
using VritraGcsWeb.Interfaces;
using VritraGcsWeb.Middleware;
using VritraGcsWeb.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<VritraDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("SqliteConnection")));

builder.Services.AddScoped(typeof(IRepository<>), typeof(EfRepository<>));
builder.Services.AddScoped<IPhysicsEngine, PhysicsEngine>();
builder.Services.AddScoped<ILimitsEvaluator, LimitsEngine>();
builder.Services.AddScoped<IRadioCalculator, RadioToolboxService>();
builder.Services.AddScoped<BasePacketParser, VritraCsvParser>();
builder.Services.AddSingleton<ITelemetryCsvExporter, TelemetryCsvExporter>();
builder.Services.AddScoped<TelemetryIngestionService>();

builder.Services.AddSingleton<FlightSimulatorService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<FlightSimulatorService>());

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<VritraDbContext>();
    db.Database.Migrate();
}
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseMiddleware<TelemetryAuditMiddleware>();
app.UseAuthentication();
app.UseAuthorization();

app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
