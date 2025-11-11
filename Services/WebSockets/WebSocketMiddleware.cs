using Donation.Data;
using Donation.Data.Models;
using Donation.Services.WebSockets;
using Microsoft.EntityFrameworkCore;
using System.Net.WebSockets;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
namespace Donation.Services.WebSockets
{
    public class WebSocketMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IWebHostEnvironment _env;

        // Dependency Injection qua Constructor
        public WebSocketMiddleware(RequestDelegate next, IServiceScopeFactory scopeFactory, IWebHostEnvironment env)
        {
            _next = next;
            _scopeFactory = scopeFactory;
            _env = env;
        }

        // Phương thức InvokeAsync để xử lý request
        public async Task InvokeAsync(HttpContext context)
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
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    Console.WriteLine("❌ WebSocket rejected: User not authenticated or missing ID.");
                    return;
                }

                // Lấy Connection Manager từ ServiceProvider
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
                await _next(context);
            }
        }

        // --- CÁC HÀM XỬ LÝ CHÍNH CHO WEB SOCKET ---

        private async Task HandleWebSocketMessages(HttpContext context, WebSocket webSocket, int userId, IWebSocketConnectionManager connectionManager)
        {
            var buffer = new byte[1024 * 8];
            var cancellationToken = context.RequestAborted;
            WebSocketReceiveResult? receiveResult = null;

            // Bộ nhớ tạm để lưu metadata của file đang chờ
            // Dictionary này chỉ cần thiết cho kết nối hiện tại, nên để cục bộ trong hàm Handle
            Dictionary<int, PendingFileInfo> pendingFiles = new();

            try
            {
                receiveResult = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);
            }
            catch (WebSocketException ex) when (ex.WebSocketErrorCode == WebSocketError.ConnectionClosedPrematurely)
            {
                Console.WriteLine($"🔻 WebSocket đóng sớm: user {userId}");
                await connectionManager.RemoveSocket(userId);
                return;
            }

            while (receiveResult != null && !receiveResult.CloseStatus.HasValue && !cancellationToken.IsCancellationRequested)
            {
                // Tạo Scope cho mỗi lần xử lý tin nhắn để lấy DBContext
                using var scope = _scopeFactory.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<GrabTuThienContext>();

                using var ms = new MemoryStream();
                do
                {
                    ms.Write(buffer, 0, receiveResult.Count);
                    if (receiveResult.EndOfMessage) break;

                    try
                    {
                        receiveResult = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);
                    }
                    catch (WebSocketException)
                    {
                        // Xử lý lỗi khi kết nối bị ngắt giữa chừng
                        receiveResult = null;
                        break;
                    }

                } while (receiveResult != null && !receiveResult.CloseStatus.HasValue && !cancellationToken.IsCancellationRequested);

                if (receiveResult == null || receiveResult.CloseStatus.HasValue || cancellationToken.IsCancellationRequested)
                    break;


                // --- 1️⃣ Nếu là tin nhắn dạng Text (metadata hoặc chat)
                if (receiveResult.MessageType == WebSocketMessageType.Text)
                {
                    var text = Encoding.UTF8.GetString(ms.ToArray());
                    await HandleTextMessage(dbContext, webSocket, userId, connectionManager, text, pendingFiles);
                }
                // --- 2️⃣ Nếu là dữ liệu Binary (ảnh hoặc file)
                else if (receiveResult.MessageType == WebSocketMessageType.Binary)
                {
                    await HandleBinaryMessage(dbContext, webSocket, userId, connectionManager, ms.ToArray(), pendingFiles);
                }

                // Nhận kết quả tiếp theo
                try
                {
                    receiveResult = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);
                }
                catch (WebSocketException)
                {
                    receiveResult = null;
                }
            }

            // Đóng và dọn dẹp
            await connectionManager.RemoveSocket(userId);
            Console.WriteLine($"🔻 WebSocket đóng: user {userId}");
        }

        // === HÀM XỬ LÝ TIN NHẮN TEXT ===
        private async Task HandleTextMessage(GrabTuThienContext dbContext, WebSocket webSocket, int userId,
                                            IWebSocketConnectionManager connectionManager, string text,
                                            Dictionary<int, PendingFileInfo> pendingFiles)
        {
            try
            {
                var meta = JsonSerializer.Deserialize<SocketMessage>(
                    text,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                )!;

                meta.SenderId = userId;
                meta.SentAt = DateTime.UtcNow;

                if (meta.Type == MessageType.CHAT)
                {
                    await SaveAndBroadcast(dbContext, meta, webSocket, connectionManager);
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
                Console.WriteLine($"❌ User {userId}: Không parse được JSON hoặc JSON không hợp lệ.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Lỗi xử lý tin nhắn Text từ user {userId}: {ex.Message}");
            }
        }

        // === HÀM XỬ LÝ TIN NHẮN BINARY ===
        private async Task HandleBinaryMessage(GrabTuThienContext dbContext, WebSocket webSocket, int userId,
                                            IWebSocketConnectionManager connectionManager, byte[] fileBytes,
                                            Dictionary<int, PendingFileInfo> pendingFiles)
        {
            if (!pendingFiles.TryGetValue(userId, out var info))
            {
                Console.WriteLine($"⚠️ Nhận binary mà không có metadata — bỏ qua (user {userId})");
                return;
            }

            var meta = info.Metadata;
            var uploads = Path.Combine(_env.WebRootPath, "uploads"); // Dùng WebRootPath thay vì Path.Combine("wwwroot")
            Directory.CreateDirectory(uploads);

            var ext = Path.GetExtension(meta.FileName ?? ".bin");
            var fileName = $"{Guid.NewGuid()}{ext}";
            var filePath = Path.Combine(uploads, fileName);

            try
            {
                // Ghi dữ liệu binary vào tệp
                await File.WriteAllBytesAsync(filePath, fileBytes, CancellationToken.None);

                meta.Content = $"/uploads/{fileName}";
                meta.SentAt = DateTime.UtcNow;

                await SaveAndBroadcast(dbContext, meta, webSocket, connectionManager);
                pendingFiles.Remove(userId);

                Console.WriteLine($"✅ Đã lưu file {fileName} từ user {userId}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Lỗi lưu file binary từ user {userId}: {ex.Message}");
                pendingFiles.Remove(userId); // Dọn dẹp metadata lỗi
            }
        }

        // === HÀM LƯU VÀ GỬI TIN NHẮN CHUNG (Tái sử dụng) ===
        private async Task SaveAndBroadcast(GrabTuThienContext db, SocketMessage msg, WebSocket socket, IWebSocketConnectionManager mgr)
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
            // Dùng WebSocket ban đầu (socket)
            if (socket.State == WebSocketState.Open)
                await socket.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None);
        }

        // === HÀM HỖ TRỢ TÌM/TẠO CUỘC TRÒ CHUYỆN ===
        private async Task<int> GetOrCreateConversation(GrabTuThienContext dbContext, int userId1, int userId2)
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
    }

    // Extension method để dễ dàng sử dụng trong Program.cs
    public static class WebSocketMiddlewareExtensions
    {
        public static IApplicationBuilder UseWebSocketHandler(this IApplicationBuilder builder)
        {
            return builder.UseMiddleware<WebSocketMiddleware>();
        }
    }
}
