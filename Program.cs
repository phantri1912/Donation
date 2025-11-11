using Donation.Data;
using Donation.Data.Models;
using Donation.Services;
using Donation.Services.WebSockets;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using System.Net.WebSockets;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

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

// IMPORTANT: register DbContext once (edit connection string as needed)
builder.Services.AddDbContext<GrabTuThienContext>(options =>
    options.UseSqlServer("Data Source=DESKTOP-T6L89Q5\\SQLEXPRESS;Initial Catalog=GrabTuThien;Integrated Security=True;Trust Server Certificate=True")
);

// Business services (example)
builder.Services.AddScoped<IBuildProjectBLL, BuildProjectBLL>();
builder.Services.AddScoped<IProjectBLL, ProjectBLL>();
builder.Services.AddScoped<IOrganizationBLL, OrganizationBLL>();
builder.Services.AddScoped<IBuildOrganizationBLL, BuildOrganizationBLL>();
builder.Services.AddScoped<IProjectTypeBLL, ProjectTypeBLL>();
builder.Services.AddScoped<IProjectStatusBLL, ProjectStatusBLL>();
builder.Services.AddScoped<DonateHistoryBLL>();

builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
builder.Services.AddTransient<EmailService>();

// WebSocket manager as singleton
builder.Services.AddSingleton<IWebSocketConnectionManager, WebSocketConnectionManager>();

builder.Services.AddControllersWithViews();

// ------------------ BUILD APP ------------------
var app = builder.Build();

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

// Enable WebSockets
app.UseWebSockets();

// Inline middleware for /ws
app.Use(async (context, next) =>
{
    if (context.Request.Path == "/ws" && context.WebSockets.IsWebSocketRequest)
    {
        var connectionManager = context.RequestServices.GetRequiredService<IWebSocketConnectionManager>();
        var scopeFactory = context.RequestServices.GetRequiredService<IServiceScopeFactory>();

        // Ensure authentication middleware has run; show claims for debug
        var user = context.User;
        var nameId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        Console.WriteLine($"[WS] Incoming /ws request. Authenticated: {user?.Identity?.IsAuthenticated}, NameIdentifier: {nameId}");

        if (string.IsNullOrEmpty(nameId) || !int.TryParse(nameId, out int userId))
        {
            Console.WriteLine("[WS] Unauthorized WebSocket attempt (no NameIdentifier).");
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("Unauthorized - missing user claim");
            return;
        }

        WebSocket webSocket = null!;
        try
        {
            webSocket = await context.WebSockets.AcceptWebSocketAsync();
            Console.WriteLine($"[WS] Accepted WebSocket for user {userId}. State: {webSocket.State}");

            // Add socket to manager (wrapped in try/catch)
            try
            {
                connectionManager.AddSocket(userId, webSocket);
                Console.WriteLine($"[WS] Added socket for user {userId} into manager.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[WS] Error AddSocket: {ex}");
                // close socket gracefully if manager failed
                try { await webSocket.CloseAsync(WebSocketCloseStatus.InternalServerError, "manager error", CancellationToken.None); } catch { }
                context.Response.StatusCode = 500;
                return;
            }

            // Start receive loop
            await HandleWebSocketMessages(app, context, webSocket, userId, connectionManager, scopeFactory);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[WS] Exception during WebSocket setup/loop: {ex}");
            if (webSocket != null && webSocket.State == WebSocketState.Open)
            {
                try { await webSocket.CloseAsync(WebSocketCloseStatus.InternalServerError, "server error", CancellationToken.None); } catch { }
            }
        }
        finally
        {
            try
            {
                await connectionManager.RemoveSocket(userId);
                Console.WriteLine($"[WS] Removed socket for user {userId} (final).");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[WS] Exception on RemoveSocket: {ex}");
            }
        }
    }
    else
    {
        await next();
    }
});

// MVC routes
app.MapControllerRoute(name: "areas", pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapGet("/", ctx => { ctx.Response.Redirect("/Project/Project/Index"); return Task.CompletedTask; });

// Global error handler - leave for non-development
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

// ------------------ WebSocket handling helper functions ------------------

async Task HandleWebSocketMessages(WebApplication app, HttpContext context, WebSocket webSocket, int userId, IWebSocketConnectionManager mgr, IServiceScopeFactory scopeFactory)
{
    var buffer = new byte[8192];
    var cancellationToken = context.RequestAborted;
    var pendingFiles = new Dictionary<int, PendingFileInfo>();

    try
    {
        var receiveResult = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);

        while (!receiveResult.CloseStatus.HasValue && !cancellationToken.IsCancellationRequested)
        {
            using var scope = scopeFactory.CreateScope();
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
                Console.WriteLine($"[WS message] from {userId}: {text}");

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
                catch (Exception ex)
                {
                    Console.WriteLine($"[WS] JSON parse/save error: {ex}");
                    // optionally send error to client
                    if (webSocket.State == WebSocketState.Open)
                    {
                        var err = JsonSerializer.Serialize(new { Type = "ERROR", Message = "Invalid message format" });
                        var bytes = Encoding.UTF8.GetBytes(err);
                        await webSocket.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None);
                    }
                }
            }
            else if (receiveResult.MessageType == WebSocketMessageType.Binary)
            {
                Console.WriteLine($"[WS] Received binary from {userId}, length {ms.Length}");
                if (!pendingFiles.TryGetValue(userId, out var info))
                {
                    Console.WriteLine("[WS] No pending metadata for binary payload - ignoring");
                }
                else
                {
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
            }

            receiveResult = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);
        }

        // Close handshake if requested
        if (receiveResult.CloseStatus.HasValue)
        {
            Console.WriteLine($"[WS] Close requested: {receiveResult.CloseStatus} - {receiveResult.CloseStatusDescription}");
            if (webSocket.State == WebSocketState.Open || webSocket.State == WebSocketState.CloseReceived)
            {
                await webSocket.CloseAsync(receiveResult.CloseStatus.Value, receiveResult.CloseStatusDescription, CancellationToken.None);
            }
        }
    }
    catch (OperationCanceledException)
    {
        Console.WriteLine("[WS] Receive loop cancelled (client disconnected or server shutting down).");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[WS] Exception in receive loop: {ex}");
        try
        {
            if (webSocket.State == WebSocketState.Open)
                await webSocket.CloseAsync(WebSocketCloseStatus.InternalServerError, "server error", CancellationToken.None);
        }
        catch { }
    }
}

async Task SaveAndBroadcast(GrabTuThienContext db, SocketMessage msg, WebSocket socket, IWebSocketConnectionManager mgr)
{
    try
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
        {
            await receiverSocket.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None);
            Console.WriteLine($"[WS] Sent message to receiver {msg.ReceiverId}");
        }
        else
        {
            Console.WriteLine($"[WS] Receiver {msg.ReceiverId} not connected");
        }

        if (socket.State == WebSocketState.Open)
        {
            await socket.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None);
            Console.WriteLine($"[WS] Echoed message back to sender {msg.SenderId}");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[WS] SaveAndBroadcast error: {ex}");
    }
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
    public SocketMessage Metadata { get; set; } = default!;
    public DateTime Timestamp { get; set; }
}

// ------------------ Simple thread-safe WebSocketConnectionManager ------------------
// Nếu bạn đã có implementation khác, hãy thay đổi theo giống dưới đây
public interface IWebSocketConnectionManager
{
    void AddSocket(int userId, WebSocket socket);
    Task RemoveSocket(int userId);
    WebSocket? GetSocketById(int userId);
    IReadOnlyCollection<int> GetAllConnectedUserIds();
}

public class WebSocketConnectionManager : IWebSocketConnectionManager
{
    private readonly ConcurrentDictionary<int, WebSocket> _sockets = new();

    public void AddSocket(int userId, WebSocket socket)
    {
        try
        {
            // If an old socket exists, try to close it first
            if (_sockets.TryGetValue(userId, out var existing))
            {
                Console.WriteLine($"[ConnMgr] Existing socket found for {userId}. Closing old socket.");
                try
                {
                    if (existing.State == WebSocketState.Open || existing.State == WebSocketState.CloseReceived)
                        existing.CloseAsync(WebSocketCloseStatus.NormalClosure, "replaced", CancellationToken.None).GetAwaiter().GetResult();
                }
                catch (Exception exClose)
                {
                    Console.WriteLine($"[ConnMgr] Error closing existing socket for {userId}: {exClose}");
                }

                _sockets.TryRemove(userId, out _);
            }

            if (!_sockets.TryAdd(userId, socket))
            {
                throw new InvalidOperationException($"Unable to add socket for user {userId}");
            }

            Console.WriteLine($"[ConnMgr] Socket added for user {userId}. Count={_sockets.Count}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ConnMgr] AddSocket exception for {userId}: {ex}");
            throw;
        }
    }

    public async Task RemoveSocket(int userId)
    {
        try
        {
            if (_sockets.TryRemove(userId, out var socket))
            {
                Console.WriteLine($"[ConnMgr] Removing socket for {userId}, state={socket.State}");
                try
                {
                    if (socket.State == WebSocketState.Open || socket.State == WebSocketState.CloseReceived)
                        await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "server disconnect", CancellationToken.None);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[ConnMgr] Error closing socket for {userId}: {ex}");
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ConnMgr] RemoveSocket exception: {ex}");
        }
    }

    public WebSocket? GetSocketById(int userId)
    {
        if (_sockets.TryGetValue(userId, out var socket))
            return socket;
        return null;
    }

    public IReadOnlyCollection<int> GetAllConnectedUserIds() => _sockets.Keys.ToList().AsReadOnly();
}
