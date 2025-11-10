// Trong file SocketMessage.cs của bạn
using System;
using System.Text.Json.Serialization;

namespace Donation.Services.WebSockets
{
    public class SocketMessage
    {
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public MessageType Type { get; set; }

        // Báo cho JsonSerializer biết rằng thuộc tính này ánh xạ tới "receiverId" trong JSON
        [JsonPropertyName("receiverId")]
        public int ReceiverId { get; set; }

        [JsonPropertyName("content")]
        public string Content { get; set; }
        [JsonPropertyName("fileName")]
        public string? FileName { get; set; }

        [JsonPropertyName("mimeType")]
        public string? MimeType { get; set; }

        // Thêm các thuộc tính sau để lưu trữ thông tin về cuộc trò chuyện và thời gian gửi
        [JsonPropertyName("conversationId")]
        public int? ConversationId { get; set; }

        public int SenderId { get; set; }
        public DateTime SentAt { get; set; }
    }


    // Các loại tin nhắn mà Server có thể xử lý
    public enum MessageType
    {
        CHAT,
        IMAGE,
        FILE,
        PING,
        PONG
    }
    public class PendingFileInfo
    {
        public SocketMessage Metadata { get; set; } = new SocketMessage();
        public DateTime Timestamp { get; set; }
    }
}