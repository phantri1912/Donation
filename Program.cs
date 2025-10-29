// Thêm các using cần thiết
using Donation.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies; // Thêm thư viện này để sử dụng các hằng số mặc định
using System.Net.WebSockets;
using System.Text;
using Donation.Services.WebSockets;
using System.Text.Json;
using System.Security.Claims;
using Microsoft.Extensions.DependencyInjection;
using Donation.Models;

var builder = WebApplication.CreateBuilder(args);

// === PHẦN SERVICES (Add Services to the container) ===
builder.Services.AddSingleton<IWebSocketConnectionManager, WebSocketConnectionManager>();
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



var app = builder.Build();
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


    // Map các route Controller
    endpoints.MapControllerRoute(
        name: "areas",
        pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}"
    );

    endpoints.MapControllerRoute(
        name: "default",
        pattern: "{controller=Account}/{action=Login}/{id?}"
    //pattern: "{controller=Home}/{action=Index}/{id?}"
    );
});
app.UseWebSockets();
app.Use(async (context, next) =>
{
    // Chỉ xử lý các yêu cầu đến endpoint "/ws" và là WebSocket request
    if (context.Request.Path == "/ws")
    {
        Console.WriteLine("1");
        if (context.WebSockets.IsWebSocketRequest)
        {
            Console.WriteLine("2");
            var user = context.User;
            var userIdString = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (userIdString == null || !int.TryParse(userIdString, out int userId))
            {
                // Nếu người dùng chưa đăng nhập hoặc không có ID, không chấp nhận kết nối WebSocket
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                Console.WriteLine("khong co ID");
                return; // Ngăn không cho kết nối tiếp tục
            }

            var connectionManager = context.RequestServices.GetRequiredService<IWebSocketConnectionManager>();

            using (var webSocket = await context.WebSockets.AcceptWebSocketAsync())
            {
                Console.WriteLine("3");
                // Thêm WebSocket vào Manager
                connectionManager.AddSocket(userId, webSocket);

                // Lắng nghe và xử lý tin nhắn
                await HandleWebSocketMessages(context, webSocket, userId, connectionManager);
            }
        }
        else
        {
            // Trả về lỗi nếu request không đúng
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
        }
    }
    else
    {
        // Chuyển request không phải WebSocket cho Middleware tiếp theo (Controller, Static Files...)
        await next();
    }
});
//app.MapControllers();
//app.Run();

// === PHẦN MIDDLEWARE (Configure the HTTP request pipeline) ===

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}




app.Run();

// Hàm xử lý chính cho WebSocket
async Task HandleWebSocketMessages(HttpContext context, WebSocket webSocket, int userId, IWebSocketConnectionManager connectionManager)
{
    var buffer = new byte[1024 * 8];
    var receiveResult = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
    Console.WriteLine("🔹 WebSocket started for user " + userId);

    // Bộ nhớ tạm để lưu metadata của file đang chờ
    Dictionary<int, PendingFileInfo> pendingFiles = new();

    while (!receiveResult.CloseStatus.HasValue)
    {
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<GrabTuThienContext>();

        using var ms = new MemoryStream();
        do
        {
            ms.Write(buffer, 0, receiveResult.Count);
            if (receiveResult.EndOfMessage) break;
            receiveResult = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
        }
        while (!receiveResult.CloseStatus.HasValue);

        // --- 1️⃣ Nếu là tin nhắn dạng Text (metadata hoặc chat)
        if (receiveResult.MessageType == WebSocketMessageType.Text)
        {
            var text = Encoding.UTF8.GetString(ms.ToArray());
            try
            {
                var meta = JsonSerializer.Deserialize<SocketMessage>(
                    text,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                );
                meta.SenderId = userId;
                meta.SentAt = DateTime.UtcNow;

                if (meta.Type == MessageType.CHAT)
                {
                    await SaveChatMessage(dbContext, meta, webSocket, connectionManager);
                }
                else if (meta.Type == MessageType.IMAGE || meta.Type == MessageType.FILE)
                {
                    pendingFiles[userId] = new PendingFileInfo
                    {
                        Metadata = meta,
                        Timestamp = DateTime.UtcNow
                    };
                    Console.WriteLine($"🟡 Metadata file nhận từ user {userId}: {meta.FileName}");
                }
            }
            catch
            {
                Console.WriteLine("❌ Không parse được JSON");
            }
        }
        // --- 2️⃣ Nếu là dữ liệu Binary (ảnh hoặc file)
        else if (receiveResult.MessageType == WebSocketMessageType.Binary)
        {
            if (!pendingFiles.TryGetValue(userId, out var info))
            {
                Console.WriteLine($"⚠️ Nhận binary mà không có metadata — bỏ qua (user {userId})");
                receiveResult = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
                continue;
            }

            var meta = info.Metadata;
            var uploads = Path.Combine("wwwroot", "uploads");
            Directory.CreateDirectory(uploads);

            var ext = Path.GetExtension(meta.FileName ?? ".png");
            var fileName = $"{Guid.NewGuid()}{ext}";
            var filePath = Path.Combine(uploads, fileName);

            await File.WriteAllBytesAsync(filePath, ms.ToArray());

            meta.Content = $"/uploads/{fileName}";
            meta.SentAt = DateTime.UtcNow;

            await SaveAndBroadcastImage(dbContext, meta, webSocket, connectionManager);
            pendingFiles.Remove(userId);

            Console.WriteLine($"✅ Đã lưu file {fileName} từ user {userId}");
        }

        receiveResult = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
    }

    await connectionManager.RemoveSocket(userId);
    Console.WriteLine($"🔻 WebSocket đóng: user {userId}");
}


// === HÀM LƯU VÀ GỬI TIN NHẮN TEXT ===
async Task SaveChatMessage(GrabTuThienContext db, SocketMessage msg, WebSocket socket, IWebSocketConnectionManager mgr)
{
    var conversationId = await GetOrCreateConversation(db, msg.SenderId, msg.ReceiverId);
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

    msg.ConversationId = conversationId;
    var json = JsonSerializer.Serialize(msg, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
    var bytes = Encoding.UTF8.GetBytes(json);

    var receiverSocket = mgr.GetSocketById(msg.ReceiverId);
    if (receiverSocket != null && receiverSocket.State == WebSocketState.Open)
        await receiverSocket.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None);

    await socket.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None);
}


// === HÀM LƯU VÀ GỬI TIN NHẮN ẢNH ===
async Task SaveAndBroadcastImage(GrabTuThienContext db, SocketMessage msg, WebSocket socket, IWebSocketConnectionManager mgr)
{
    var conversationId = await GetOrCreateConversation(db, msg.SenderId, msg.ReceiverId);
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

    msg.ConversationId = conversationId;
    var json = JsonSerializer.Serialize(msg, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
    var bytes = Encoding.UTF8.GetBytes(json);

    var receiverSocket = mgr.GetSocketById(msg.ReceiverId);
    if (receiverSocket != null && receiverSocket.State == WebSocketState.Open)
        await receiverSocket.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None);

    await socket.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None);
}


// === HÀM HỖ TRỢ ===
async Task<int> GetOrCreateConversation(GrabTuThienContext dbContext, int userId1, int userId2)
{
    var idA = Math.Min(userId1, userId2);
    var idB = Math.Max(userId1, userId2);

    var conversation = await dbContext.Conversations
        .FirstOrDefaultAsync(c => c.User1Id == idA && c.User2Id == idB);

    if (conversation == null)
    {
        conversation = new Conversation { User1Id = idA, User2Id = idB, StartedAt = DateTime.UtcNow };
        dbContext.Conversations.Add(conversation);
        await dbContext.SaveChangesAsync();
    }
    return conversation.ConversationId;
}


// === CLASS PHỤ ===
class PendingFileInfo
{
    public SocketMessage Metadata { get; set; }
    public DateTime Timestamp { get; set; }
}