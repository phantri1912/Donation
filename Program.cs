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
        if (context.WebSockets.IsWebSocketRequest)
        {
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
                // Thêm WebSocket vào Manager
                connectionManager.AddSocket(userId, webSocket);

                // Lắng nghe và xử lý tin nhắn
                await HandleWebSocketMessages(webSocket, userId, connectionManager);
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
async Task HandleWebSocketMessages(WebSocket webSocket, int userId, IWebSocketConnectionManager connectionManager)
{
    var buffer = new byte[1024 * 4];
    var receiveResult = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

    while (!receiveResult.CloseStatus.HasValue)
    {
        // 1. Tạo scope cho DbContext
        using (var scope = app.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<GrabTuThienContext>();
            
            var receivedJson = Encoding.UTF8.GetString(buffer, 0, receiveResult.Count);
            
            SocketMessage incomingMessage;
            try
            {
                // Sử dụng JsonSerializerOptions để tự động xử lý PascalCase/camelCase
                incomingMessage = JsonSerializer.Deserialize<SocketMessage>(
                    receivedJson, 
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                );
                incomingMessage.SenderId = userId;
                incomingMessage.SentAt = DateTime.UtcNow;
            }
            catch (JsonException)
            {
                receiveResult = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
                continue;
            }

            if (incomingMessage.Type == MessageType.CHAT)
            {
                // 2. Tìm hoặc tạo ConversationId
                var conversationId = await GetOrCreateConversation(dbContext, incomingMessage.SenderId, incomingMessage.ReceiverId);
                
                // 3. Lưu tin nhắn vào database
                var message = new Message
                {
                    ConversationId = conversationId,
                    SenderId = incomingMessage.SenderId,
                    Content = incomingMessage.Content,
                    SentAt = incomingMessage.SentAt,
                    IsRead = false
                };
                dbContext.Messages.Add(message);
                await dbContext.SaveChangesAsync();
                
                // Cập nhật ConversationId cho tin nhắn gửi đi
                incomingMessage.ConversationId = conversationId;

                // 4. Định tuyến và gửi tin nhắn (logic giữ nguyên)
                var messageToSendJson = JsonSerializer.Serialize(incomingMessage, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
                var messageToSendBytes = Encoding.UTF8.GetBytes(messageToSendJson);

                var receiverSocket = connectionManager.GetSocketById(incomingMessage.ReceiverId);
                if (receiverSocket != null && receiverSocket.State == WebSocketState.Open)
                {
                    await receiverSocket.SendAsync(
                        new ArraySegment<byte>(messageToSendBytes, 0, messageToSendBytes.Length),
                        receiveResult.MessageType, true, CancellationToken.None);
                }
                await webSocket.SendAsync(
                    new ArraySegment<byte>(messageToSendBytes, 0, messageToSendBytes.Length),
                    receiveResult.MessageType, true, CancellationToken.None);
            }
        }
        receiveResult = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
    }
    await connectionManager.RemoveSocket(userId);
}

// Thêm hàm hỗ trợ GetOrCreateConversation vào Program.cs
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