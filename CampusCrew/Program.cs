using CampusCrew.Services;
using CampusCrew.Data;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---------- 1. Services (things the app can use) ----------

// MVC: controllers + views
builder.Services.AddControllersWithViews();

// Database: EF Core + SQL Server (connection string is in appsettings.json)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Skill matching service (signature feature) - one instance per request
builder.Services.AddScoped<SkillMatchingService>();

// Login: cookie authentication
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";        // where to send students who are not logged in
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/Login";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;            // stays logged in while active
        options.Cookie.HttpOnly = true;              // JavaScript cannot read the cookie (safer)
        options.Cookie.Name = "CampusCrew.Auth";
    });

var app = builder.Build();

// Demo data for presentations - Development only, runs once
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DbSeeder.SeedDemoDataAsync(db);
}

// ---------- 2. Request pipeline (runs on every request, in this order) ----------

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Any 404 (wrong URL or NotFound()) shows our friendly page
app.UseStatusCodePagesWithReExecute("/Home/PageNotFound");

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();   // 1st: WHO are you? (reads the login cookie)
app.UseAuthorization();    // 2nd: are you ALLOWED here?

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();