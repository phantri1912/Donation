using Donation.Data;
using Donation.Data.Models;
using Donation.Services;
using Donation.Services.WebSockets;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using System.Net.WebSockets;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization; // Thêm thư viện này cho tùy chọn JSON
using Microsoft.AspNetCore.Authentication.Cookies;
using System;
using CharityDonation.Services;
using Microsoft.AspNetCore.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

// --- 1. DỊCH VỤ (Add Services to the container) ---

// 1.1 ĐĂNG KÝ DB CONTEXT
// LƯU Ý: Đảm bảo chuỗi kết nối là chính xác. Chỉ nên dùng một trong hai cách:
// Cách A: Dùng GetConnectionString (Tốt nhất cho Production)
// builder.Services.AddDbContext<GrabTuThienContext>(options =>
//     options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
// );

// Cách B: Hardcode (Chỉ dùng khi test cục bộ và không dùng cách A)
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
{
    options.UseSqlServer("Data Source=GIAAN\\SQLEXPRESS01;Initial Catalog=GrabTuThien;Integrated Security=True;Trust Server Certificate=True");
});
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddControllersWithViews();


var app = builder.Build();

// --- 2. MIDDLEWARE (Configure the HTTP request pipeline) ---

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
app.UseSession();

app.UseHttpsRedirection();
app.UseStaticFiles();

// Bắt buộc phải đặt trước UseAuthentication/UseAuthorization
app.UseRouting();

// Bắt buộc phải đặt sau UseRouting()
app.UseAuthentication();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

// 2.1 CẤU HÌNH WEB SOCKET MIDDLEWARE
// Phải đặt sau UseRouting(), UseAuthentication/Authorization
app.UseWebSockets();
app.Use(async (context, next) =>
{
    // Kiểm tra endpoint và kiểu request
    if (context.Request.Path == "/ws" && context.WebSockets.IsWebSocketRequest)
    {
        Console.WriteLine("🔹 WebSocket request received.");

        // 1. KIỂM TRA AUTHENTICATION
        var user = context.User;
        var userIdString = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (userIdString == null || !int.TryParse(userIdString, out int userId))
        {
            // Trả về lỗi 401 nếu người dùng chưa đăng nhập
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            Console.WriteLine("❌ WebSocket rejected: User not authenticated or missing ID.");
            return;
        }

        var connectionManager = context.RequestServices.GetRequiredService<IWebSocketConnectionManager>();

        using (var webSocket = await context.WebSockets.AcceptWebSocketAsync())
        {
            Console.WriteLine($"✅ WebSocket connection established for user {userId}");

            // Thêm và xử lý kết nối
            connectionManager.AddSocket(userId, webSocket);
            await HandleWebSocketMessages(context, webSocket, userId, connectionManager);
        }
    }
    else
    {
        // Chuyển request không phải WebSocket cho Middleware tiếp theo
        await next();
    }
});


// 2.2 MAPPING ENDPOINTS (Controllers)
// ✅ Route cho Areas
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

// ✅ Mặc định vào trang Project/Index trong Area Project
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}"
);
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

// --- CÁC HÀM XỬ LÝ WEB SOCKET (Được tách ra ngoài) ---

// Hàm xử lý chính cho WebSocket
async Task HandleWebSocketMessages(HttpContext context, WebSocket webSocket, int userId, IWebSocketConnectionManager connectionManager)
{
    var buffer = new byte[1024 * 8];
    // Sử dụng CancellationToken của Context để hủy kết nối nếu app shutdown
    var cancellationToken = context.RequestAborted;
    var receiveResult = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);

    // Bộ nhớ tạm để lưu metadata của file đang chờ (LƯU Ý: Phải xử lý đồng bộ hóa nếu Manager là Singleton)
    Dictionary<int, PendingFileInfo> pendingFiles = new();

    while (!receiveResult.CloseStatus.HasValue && !cancellationToken.IsCancellationRequested)
    {
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<GrabTuThienContext>();

        using var ms = new MemoryStream();
        do
        {
            ms.Write(buffer, 0, receiveResult.Count);
            if (receiveResult.EndOfMessage) break;

            // Tiếp tục nhận các frame tiếp theo
            receiveResult = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);
        }
        while (!receiveResult.CloseStatus.HasValue && !cancellationToken.IsCancellationRequested);

        // Kiểm tra lại trạng thái đóng trước khi xử lý dữ liệu
        if (receiveResult.CloseStatus.HasValue || cancellationToken.IsCancellationRequested)
            break;


        // --- 1️⃣ Nếu là tin nhắn dạng Text (metadata hoặc chat)
        if (receiveResult.MessageType == WebSocketMessageType.Text)
        {
            var text = Encoding.UTF8.GetString(ms.ToArray());
            try
            {
                var meta = JsonSerializer.Deserialize<SocketMessage>(
                    text,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                )!; // Thêm ! để đảm bảo không null

                meta.SenderId = userId;
                meta.SentAt = DateTime.UtcNow;

                if (meta.Type == MessageType.CHAT)
                {
                    await SaveChatMessage(dbContext, meta, webSocket, connectionManager);
                }
                else if (meta.Type == MessageType.IMAGE || meta.Type == MessageType.FILE)
                {
                    // Lưu metadata cho binary message sắp tới
                    pendingFiles[userId] = new PendingFileInfo
                    {
                        Metadata = meta,
                        Timestamp = DateTime.UtcNow
                    };
                    Console.WriteLine($"🟡 Metadata file nhận từ user {userId}: {meta.FileName}");
                }
            }
            catch (JsonException)
            {
                Console.WriteLine("❌ Không parse được JSON hoặc JSON không hợp lệ.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Lỗi xử lý tin nhắn Text: {ex.Message}");
            }
        }
        // --- 2️⃣ Nếu là dữ liệu Binary (ảnh hoặc file)
        else if (receiveResult.MessageType == WebSocketMessageType.Binary)
        {
            if (!pendingFiles.TryGetValue(userId, out var info))
            {
                Console.WriteLine($"⚠️ Nhận binary mà không có metadata — bỏ qua (user {userId})");
            }
            else
            {
                // LƯU Ý: Bạn cần đảm bảo các Model sau tồn tại:
                // SocketMessage, MessageType, Message, Conversation

                var meta = info.Metadata;
                var uploads = Path.Combine("wwwroot", "uploads");
                Directory.CreateDirectory(uploads);

                var ext = Path.GetExtension(meta.FileName ?? ".bin");
                var fileName = $"{Guid.NewGuid()}{ext}";
                var filePath = Path.Combine(uploads, fileName);

                // Ghi dữ liệu binary vào tệp
                await File.WriteAllBytesAsync(filePath, ms.ToArray(), cancellationToken);

                meta.Content = $"/uploads/{fileName}";
                meta.SentAt = DateTime.UtcNow;

                await SaveAndBroadcastFile(dbContext, meta, webSocket, connectionManager);
                pendingFiles.Remove(userId);

                Console.WriteLine($"✅ Đã lưu file {fileName} từ user {userId}");
            }
        }

        // Nhận kết quả tiếp theo
        receiveResult = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);
    }

    // Đóng và dọn dẹp
    await connectionManager.RemoveSocket(userId);
    Console.WriteLine($"🔻 WebSocket đóng: user {userId}");
}


// === HÀM LƯU VÀ GỬI TIN NHẮN CHUNG (Tái sử dụng) ===
async Task SaveAndBroadcast(GrabTuThienContext db, SocketMessage msg, WebSocket socket, IWebSocketConnectionManager mgr)
{
    // 1. Lấy hoặc tạo ConversationId
    var conversationId = await GetOrCreateConversation(db, msg.SenderId, msg.ReceiverId);

    // 2. Lưu Message vào DB
    var message = new Message
    {
        ConversationId = conversationId,
        SenderId = msg.SenderId,
        Content = msg.Content,
        MessageType = msg.Type.ToString(),
        SentAt = msg.SentAt,
        IsRead = false
    };
    db.Messages.Add(message);
    await db.SaveChangesAsync();

    // 3. Chuẩn bị và Gửi broadcast
    msg.ConversationId = conversationId;

    // Đặt cấu hình CamelCase cho JSON
    var jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    var json = JsonSerializer.Serialize(msg, jsonOptions);
    var bytes = Encoding.UTF8.GetBytes(json);

    // Gửi cho người nhận
    var receiverSocket = mgr.GetSocketById(msg.ReceiverId);
    if (receiverSocket != null && receiverSocket.State == WebSocketState.Open)
        await receiverSocket.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None);

    // Gửi lại cho người gửi (để xác nhận hoặc cập nhật UI)
    await socket.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None);
}

// === HÀM LƯU VÀ GỬI TIN NHẮN TEXT (Sử dụng hàm chung) ===
async Task SaveChatMessage(GrabTuThienContext db, SocketMessage msg, WebSocket socket, IWebSocketConnectionManager mgr)
{
    await SaveAndBroadcast(db, msg, socket, mgr);
}

// === HÀM LƯU VÀ GỬI TIN NHẮN FILE (Sử dụng hàm chung) ===
async Task SaveAndBroadcastFile(GrabTuThienContext db, SocketMessage msg, WebSocket socket, IWebSocketConnectionManager mgr)
{
    await SaveAndBroadcast(db, msg, socket, mgr);
}


// === HÀM HỖ TRỢ ===
async Task<int> GetOrCreateConversation(GrabTuThienContext dbContext, int userId1, int userId2)
{
    var idA = Math.Min(userId1, userId2);
    var idB = Math.Max(userId1, userId2);

    // LƯU Ý: Nếu bạn dùng EF Core 6+, bạn có thể dùng FindAsync nếu ConversationId là khóa chính
    var conversation = await dbContext.Conversations
        .FirstOrDefaultAsync(c => c.User1Id == idA && c.User2Id == idB);

    if (conversation == null)
    {
        conversation = new Conversation { User1Id = idA, User2Id = idB, StartedAt = DateTime.UtcNow };
        dbContext.Conversations.Add(conversation);
        await dbContext.SaveChangesAsync();
        // LƯU Ý: Sau SaveChangesAsync(), ConversationId sẽ được tự động gán.
    }
    return conversation.ConversationId;
}

// === CLASS PHỤ ===
class PendingFileInfo
{
    public SocketMessage Metadata { get; set; }
    public DateTime Timestamp { get; set; }
}
