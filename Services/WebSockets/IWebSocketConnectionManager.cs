using System.Net.WebSockets;
using System.Collections.Concurrent;

namespace Donation.Services.WebSockets
{
    public interface IWebSocketConnectionManager
    {
        // Thêm một WebSocket vào danh sách quản lý
        void AddSocket(int  id, WebSocket socket);
        // Lấy một WebSocket theo ID
        WebSocket GetSocketById(int id);
        // Lấy tất cả các WebSocket
        ConcurrentDictionary<int, WebSocket> GetAll();
        // Xóa một WebSocket khỏi danh sách
        Task RemoveSocket(int id);
    }
}