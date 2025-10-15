using System.Collections.Concurrent;
using System.Net.WebSockets;

namespace Donation.Services.WebSockets
{
    public class WebSocketConnectionManager : IWebSocketConnectionManager
    {
        private readonly ConcurrentDictionary<int, WebSocket> _sockets = new ConcurrentDictionary<int, WebSocket>();

        public void AddSocket(int id, WebSocket socket)
        {
            _sockets.AddOrUpdate(id, socket, (key, existingSocket) => socket);
            Console.WriteLine($"[Manager] Added socket with ID: {id}. Total active: {_sockets.Count}");
        }

        public WebSocket GetSocketById(int id)
        {
            _sockets.TryGetValue(id, out var socket);
            return socket;
        }

        public ConcurrentDictionary<int, WebSocket> GetAll()
        {
            return _sockets;
        }

        public async Task RemoveSocket(int id)
        {
            if (_sockets.TryRemove(id, out var socket))
            {
                if (socket.State != WebSocketState.Closed && socket.State != WebSocketState.Aborted)
                {
                    await socket.CloseAsync(
                        closeStatus: WebSocketCloseStatus.NormalClosure,
                        statusDescription: "Closed by the Connection Manager",
                        cancellationToken: CancellationToken.None);
                }
                Console.WriteLine($"[Manager] Removed socket with ID: {id}. Total active: {_sockets.Count}");
            }
        }
    }
}