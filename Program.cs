using Donation.Data;
using Donation.Data.Models;
using Donation.Services;
using Donation.Services.WebSockets;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net.WebSockets;
using System.Security.Claims;
using System.Text;
using System.Text.Json;


var builder = WebApplication.CreateBuilder(args);

// ------------------ 1️⃣ CẤU HÌNH DỊCH VỤ ------------------

// Session
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(10);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Authentication + Authorization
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
// 1.1 ĐĂNG KÝ DB CONTEXT
// Sử dụng cấu hình Hardcode như trong code gốc
builder.Services.AddDbContext<GrabTuThienContext>(options =>
{
    options.UseSqlServer("Data Source=GIAAN\\SQLEXPRESS01;Initial Catalog=GrabTuThien;Integrated Security=True;Trust Server Certificate=True");
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("RequireUser", policy => policy.RequireRole("User"));
    options.AddPolicy("RequireAdmin", policy => policy.RequireRole("Admin"));
});
// đăng ký các business services

// 1.2 ĐĂNG KÝ PHÂN CẤP BUSINESS LOGIC (BLL)
// Giữ nguyên các service logic
builder.Services.AddScoped<IBuildProjectBLL, BuildProjectBLL>();
builder.Services.AddScoped<IProjectBLL, ProjectBLL>();
builder.Services.AddScoped<IBuildProjectBLL, BuildProjectBLL>();

// <-- thêm dòng này -->
builder.Services.AddScoped<IOrganizationBLL, OrganizationBLL>();

builder.Services.AddScoped<IBuildOrganizationBLL, BuildOrganizationBLL>();
builder.Services.AddScoped<IProjectTypeBLL, ProjectTypeBLL>();
builder.Services.AddScoped<IProjectStatusBLL, ProjectStatusBLL>();

// after configuring DbContext
builder.Services.AddScoped<DonateHistoryBLL>();

// Email
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
builder.Services.AddTransient<EmailService>();
// 1.3 ĐĂNG KÝ WEB SOCKET MANAGER (Vẫn là Singleton)
builder.Services.AddSingleton<IWebSocketConnectionManager, WebSocketConnectionManager>();
// Cần đăng ký IServiceScopeFactory để sử dụng trong Middleware
//builder.Services.AddSingleton<IServiceScopeFactory, ServiceScopeFactory>();

// DbContext — dùng connection string từ appsettings.json
builder.Services.AddDbContext<GrabTuThienContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
});

// 1.4 ĐĂNG KÝ AUTHENTICATION
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Home/AccessDenied";
    });


builder.Services.AddControllersWithViews();

// ------------------ 2️⃣ BUILD APP ------------------
var app = builder.Build();

// ------------------ 3️⃣ MIDDLEWARE ------------------
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Bổ sung để Middleware có thể tìm thấy thư mục wwwroot
app.UseStaticFiles();

app.UseRouting();

app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

// WebSocket middleware
// 2.1 CẤU HÌNH WEB SOCKET MIDDLEWARE
app.UseWebSockets();
app.Use(async (context, next) =>
{
    if (context.Request.Path == "/ws" && context.WebSockets.IsWebSocketRequest)
    {
        var user = context.User;
        var userIdStr = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userIdStr == null || !int.TryParse(userIdStr, out int userId))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

// SỬ DỤNG EXTENSION METHOD ĐỂ GỌI MIDDLEWARE ĐÃ TÁCH
app.UseWebSocketHandler();


        var connectionManager = context.RequestServices.GetRequiredService<IWebSocketConnectionManager>();
        using var webSocket = await context.WebSockets.AcceptWebSocketAsync();

        connectionManager.AddSocket(userId, webSocket);
        await HandleWebSocketMessages(context, webSocket, userId, connectionManager);
    }
    else
    {
        await next();
    }
});

// 2.2 MAPPING ENDPOINTS (Controllers)
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}"
);

// Default route for controllers outside Areas (root Controllers folder)
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);

// Optional: keep root redirect if you want the site root to go to Project area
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

// ------------------ 4️⃣ WEB SOCKET XỬ LÝ ------------------
async Task HandleWebSocketMessages(HttpContext context, WebSocket webSocket, int userId, IWebSocketConnectionManager mgr)
{
    var buffer = new byte[1024 * 8];
    var cancellationToken = context.RequestAborted;
    var receiveResult = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);
    Dictionary<int, PendingFileInfo> pendingFiles = new();

    while (!receiveResult.CloseStatus.HasValue && !cancellationToken.IsCancellationRequested)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GrabTuThienContext>();
        using var ms = new MemoryStream();

        do
        {
            ms.Write(buffer, 0, receiveResult.Count);
            if (receiveResult.EndOfMessage) break;
            receiveResult = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);
        }
        while (!receiveResult.CloseStatus.HasValue && !cancellationToken.IsCancellationRequested);

        if (receiveResult.MessageType == WebSocketMessageType.Text)
        {
            var text = Encoding.UTF8.GetString(ms.ToArray());
            try
            {
                var msg = JsonSerializer.Deserialize<SocketMessage>(text, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
                msg.SenderId = userId;
                msg.SentAt = DateTime.UtcNow;

                if (msg.Type == MessageType.CHAT)
                    await SaveAndBroadcast(db, msg, webSocket, mgr);
                else if (msg.Type == MessageType.FILE || msg.Type == MessageType.IMAGE)
                    pendingFiles[userId] = new PendingFileInfo { Metadata = msg, Timestamp = DateTime.UtcNow };
            }
            catch (Exception ex) { Console.WriteLine($"❌ JSON parse lỗi: {ex.Message}"); }
        }
        else if (receiveResult.MessageType == WebSocketMessageType.Binary)
        {
            if (!pendingFiles.TryGetValue(userId, out var info)) continue;
            var meta = info.Metadata;
            var uploads = Path.Combine("wwwroot", "uploads");
            Directory.CreateDirectory(uploads);
            var ext = Path.GetExtension(meta.FileName ?? ".bin");
            var fileName = $"{Guid.NewGuid()}{ext}";
            var filePath = Path.Combine(uploads, fileName);
            await File.WriteAllBytesAsync(filePath, ms.ToArray(), cancellationToken);
            meta.Content = $"/uploads/{fileName}";
            meta.SentAt = DateTime.UtcNow;
            await SaveAndBroadcast(db, meta, webSocket, mgr);
            pendingFiles.Remove(userId);
        }
        receiveResult = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);
    }

    await mgr.RemoveSocket(userId);
    Console.WriteLine($"🔻 WebSocket đóng: user {userId}");
}

async Task SaveAndBroadcast(GrabTuThienContext db, SocketMessage msg, WebSocket socket, IWebSocketConnectionManager mgr)
{
    var conversationId = await GetOrCreateConversation(db, msg.SenderId, msg.ReceiverId);
    db.Messages.Add(new Message
    {
        ConversationId = conversationId,
        SenderId = msg.SenderId,
        Content = msg.Content,
        MessageType = msg.Type.ToString(),
        SentAt = msg.SentAt,
        IsRead = false
    });
    await db.SaveChangesAsync();
    msg.ConversationId = conversationId;
    var json = JsonSerializer.Serialize(msg, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
    var bytes = Encoding.UTF8.GetBytes(json);
    var receiverSocket = mgr.GetSocketById(msg.ReceiverId);
    if (receiverSocket?.State == WebSocketState.Open)
        await receiverSocket.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None);
    await socket.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None);
}

async Task<int> GetOrCreateConversation(GrabTuThienContext db, int a, int b)
{
    var idA = Math.Min(a, b);
    var idB = Math.Max(a, b);
    var convo = await db.Conversations.FirstOrDefaultAsync(c => c.User1Id == idA && c.User2Id == idB);
    if (convo == null)
    {
        convo = new Conversation { User1Id = idA, User2Id = idB, StartedAt = DateTime.UtcNow };
        db.Conversations.Add(convo);
        await db.SaveChangesAsync();
    }
    return convo.ConversationId;
}

class PendingFileInfo
{
    public SocketMessage Metadata { get; set; }
    public DateTime Timestamp { get; set; }
}
// LƯU Ý: Đã xóa tất cả các hàm và logic WebSocket (HandleWebSocketMessages, SaveAndBroadcast, v.v...) 
// khỏi Program.cs vì chúng đã được chuyển sang WebSocketMiddleware.cs.