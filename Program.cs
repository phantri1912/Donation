using Donation.Data;
using Donation.Data.Models;
using Donation.Services;
using Donation.Services.WebSockets;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

// ------------------ DI / SERVICES ------------------
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(10);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Authentication (single registration)
builder.Services
    .AddAuthentication("MyCookieAuth")
    .AddCookie("MyCookieAuth", options =>
    {
        options.Cookie.Name = "MyAuthCookie";
        options.LoginPath = "/User/Account/Login";
        options.AccessDeniedPath = "/User/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("RequireUser", policy => policy.RequireRole("User"));
    options.AddPolicy("RequireAdmin", policy => policy.RequireRole("Admin"));
});

// DbContext
builder.Services.AddDbContext<GrabTuThienContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// BLL / Services
builder.Services.AddScoped<IBuildProjectBLL, BuildProjectBLL>();
builder.Services.AddScoped<IProjectBLL, ProjectBLL>();
builder.Services.AddScoped<IOrganizationBLL, OrganizationBLL>();
builder.Services.AddScoped<IBuildOrganizationBLL, BuildOrganizationBLL>();
builder.Services.AddScoped<IProjectTypeBLL, ProjectTypeBLL>();
builder.Services.AddScoped<IProjectStatusBLL, ProjectStatusBLL>();
builder.Services.AddScoped<DonateHistoryBLL>();

builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
builder.Services.AddTransient<EmailService>();

// WebSocket manager (singleton)
builder.Services.AddSingleton<IWebSocketConnectionManager, WebSocketConnectionManager>();

// Hosted services
builder.Services.AddHostedService<ProjectExpiryService>();

// Controllers + Views
builder.Services.AddControllersWithViews();

var app = builder.Build();

// ------------------ MIDDLEWARE ------------------
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

// WebSockets
app.UseWebSockets();
app.UseWebSocketHandler(); // <-- gọi middleware WebSocket tách riêng

// MVC routes
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}"
);

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);

app.MapGet("/", ctx =>
{
    ctx.Response.Redirect("/Project/Project/Index");
    return Task.CompletedTask;
});

// Global error handler
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var error = context.Features.Get<IExceptionHandlerFeature>();
        Console.WriteLine($"🔥 ERROR: {error?.Error?.Message}");
        Console.WriteLine($"🔥 STACK: {error?.Error?.StackTrace}");
        await context.Response.WriteAsync("Internal Server Error");
    });
});

app.Run();
