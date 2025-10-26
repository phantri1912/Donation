using CharityDonation.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using System;
using CharityDonation.Services;
using Microsoft.AspNetCore.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

// Session
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(10);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// ✅ Authentication (Cookie)
builder.Services.AddAuthentication("MyCookieAuth")
    .AddCookie("MyCookieAuth", options =>
    {
        options.Cookie.Name = "MyAuthCookie";
        options.LoginPath = "/User/Account/Login";
        options.AccessDeniedPath = "/User/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        options.SlidingExpiration = true;
        options.ClaimsIssuer = "DonationApp";
    });

// ✅ Authorization với role
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("RequireUser", policy => policy.RequireRole("User"));
    options.AddPolicy("RequireAdmin", policy => policy.RequireRole("Admin"));
});
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
builder.Services.AddTransient<EmailService>();
builder.Services.AddSession();
// DbContext
builder.Services.AddDbContext<GrabTuThienContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddControllersWithViews();

var app = builder.Build();

app.UseSession();

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

// ✅ Route cho Areas
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

// ✅ Mặc định vào trang Project/Index trong Area Project
app.MapControllerRoute(
    name: "default",
    pattern: "{area=Project}/{controller=Project}/{action=Index}/{id?}");

// ✅ Redirect "/" sang Project/Index
app.MapGet("/", context =>
{
    context.Response.Redirect("/Project/Project/Index");
    return Task.CompletedTask;
});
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
