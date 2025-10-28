using CharityDonation.Data;
using CharityDonation.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<GrabTuThienContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
);

builder.Services.AddScoped<IBuildProjectBLL, BuildProjectBLL>();
builder.Services.AddScoped<IProjectBLL, ProjectBLL>();
builder.Services.AddScoped<IProjectTypeBLL, ProjectTypeBLL>();
builder.Services.AddScoped<IProjectStatusBLL, ProjectStatusBLL>();
builder.Services.AddScoped<IOrganizationBLL, OrganizationBLL>();
builder.Services.AddScoped<IBuildOrganizationBLL, BuildOrganizationBLL>();

// Add services to the container.
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

// 1. Route cho Areas
// Route này sẽ khớp với các URL có dạng /Admin/Products/List hoặc /User/Profile/Details
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}"
);

// 2. Route mặc định
// Route này sẽ khớp với các controller không nằm trong Areas, ví dụ: /Home/Index hoặc /Account/Login
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);

app.Run();
