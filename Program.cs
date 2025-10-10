// Thêm các using cần thiết
using Donation.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies; // Thêm thư viện này để sử dụng các hằng số mặc định

var builder = WebApplication.CreateBuilder(args);

// === PHẦN SERVICES (Add Services to the container) ===

builder.Services.AddControllersWithViews();

// 1. ĐĂNG KÝ DB CONTEXT
// Lấy chuỗi kết nối từ cấu hình
builder.Services.AddDbContext<GrabTuThienContext>(options =>
{
    // Đảm bảo chuỗi kết nối là chính xác
    options.UseSqlServer("Data Source=GIAAN\\SQLEXPRESS01;Initial Catalog=GrabTuThien;Integrated Security=True;Trust Server Certificate=True");
});


// 2. ĐĂNG KÝ AUTHENTICATION (CHỈ GỌI MỘT LẦN DUY NHẤT)
// Sử dụng CookieAuthenticationDefaults.AuthenticationScheme ("Cookies") làm scheme mặc định
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
    {
        // Cấu hình cho scheme "Cookies"
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Home/AccessDenied";
        // Có thể thêm các cấu hình khác như ExpireTimeSpan, SecurityStampValidator, v.v.
    });


// 3. ĐĂNG KÝ SIGNALR
builder.Services.AddSignalR();


var app = builder.Build();


// === PHẦN MIDDLEWARE (Configure the HTTP request pipeline) ===

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// 4. THÊM USEAUTHENTICATION VÀ USEAUTHORIZATION (CHỈ GỌI MỘT LẦN DUY NHẤT VÀ PHẢI ĐẶT SAU UseRouting())
// RẤT QUAN TRỌNG: Phải đặt UseAuthentication trước UseAuthorization
app.UseAuthentication();
app.UseAuthorization();


// 5. MAPPING ENDPOINTS
app.UseEndpoints(endpoints =>
{
    // Map Hub trước các route Controller thông thường
    endpoints.MapHub<Donation.Hubs.ChatHub>("/chatHub");

    // Map các route Controller
    endpoints.MapControllerRoute(
        name: "areas",
        pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}"
    );

    endpoints.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}"
    );
});


// Note: Trong các phiên bản .NET Core hiện đại, MapControllerRoute có thể được gọi trực tiếp trên app object
// app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
// app.MapControllerRoute(name: "areas", pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");
// Tuy nhiên, việc sử dụng app.UseEndpoints() là cần thiết khi bạn sử dụng SignalR (MapHub).

app.Run();
