using Donation.Data;
using Donation.Data.Models;
using Donation.Services;
using Donation.Services.WebSockets;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net.WebSockets;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;


var builder = WebApplication.CreateBuilder(args);

// --- 1. DỊCH VỤ (Add Services to the container) ---

// 1.1 ĐĂNG KÝ DB CONTEXT
// Sử dụng cấu hình Hardcode như trong code gốc
builder.Services.AddDbContext<GrabTuThienContext>(options =>
{
    options.UseSqlServer("Data Source=GIAAN\\SQLEXPRESS01;Initial Catalog=GrabTuThien;Integrated Security=True;Trust Server Certificate=True");
});


// 1.2 ĐĂNG KÝ PHÂN CẤP BUSINESS LOGIC (BLL)
// Giữ nguyên các service logic
builder.Services.AddScoped<IBuildProjectBLL, BuildProjectBLL>();
builder.Services.AddScoped<IProjectBLL, ProjectBLL>();
builder.Services.AddScoped<IProjectTypeBLL, ProjectTypeBLL>();
builder.Services.AddScoped<IProjectStatusBLL, ProjectStatusBLL>();
builder.Services.AddScoped<IOrganizationBLL, OrganizationBLL>();
builder.Services.AddScoped<IBuildOrganizationBLL, BuildOrganizationBLL>();


// 1.3 ĐĂNG KÝ WEB SOCKET MANAGER (Vẫn là Singleton)
builder.Services.AddSingleton<IWebSocketConnectionManager, WebSocketConnectionManager>();
// Cần đăng ký IServiceScopeFactory để sử dụng trong Middleware
//builder.Services.AddSingleton<IServiceScopeFactory, ServiceScopeFactory>();


// 1.4 ĐĂNG KÝ AUTHENTICATION
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Home/AccessDenied";
    });

// 1.5 ĐĂNG KÝ CONTROLLERS VÀ VIEWS
builder.Services.AddControllersWithViews();

var app = builder.Build();

// --- 2. MIDDLEWARE (Configure the HTTP request pipeline) ---

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Bổ sung để Middleware có thể tìm thấy thư mục wwwroot
app.UseStaticFiles();

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

// 2.1 CẤU HÌNH WEB SOCKET MIDDLEWARE
app.UseWebSockets();

// SỬ DỤNG EXTENSION METHOD ĐỂ GỌI MIDDLEWARE ĐÃ TÁCH
app.UseWebSocketHandler();


// 2.2 MAPPING ENDPOINTS (Controllers)
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}"
);

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}"
);


app.Run();

// LƯU Ý: Đã xóa tất cả các hàm và logic WebSocket (HandleWebSocketMessages, SaveAndBroadcast, v.v...) 
// khỏi Program.cs vì chúng đã được chuyển sang WebSocketMiddleware.cs.