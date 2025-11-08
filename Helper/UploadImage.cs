using System;
using System.Text;

namespace Donation.Helpers
{
    public static class UploadImage
    {
        // Nhận dạng mime type từ magic bytes (các loại phổ biến)
        public static string GetImageMimeType(byte[] data)
        {
            if (data == null || data.Length < 4) return "image/jpeg";

            // JPEG: FF D8 FF
            if (data.Length >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF)
                return "image/jpeg";

            // PNG: 89 50 4E 47
            if (data.Length >= 4 && data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47)
                return "image/png";

            // GIF: 47 49 46 38
            if (data.Length >= 4 && data[0] == 0x47 && data[1] == 0x49 && data[2] == 0x46 && data[3] == 0x38)
                return "image/gif";

            // WebP: RIFF....WEBP -> 52 49 46 46 .... 57 45 42 50
            if (data.Length >= 12 &&
                data[0] == 0x52 && data[1] == 0x49 && data[2] == 0x46 && data[3] == 0x46 &&
                data[8] == 0x57 && data[9] == 0x45 && data[10] == 0x42 && data[11] == 0x50)
                return "image/webp";

            // BMP: 42 4D
            if (data.Length >= 2 && data[0] == 0x42 && data[1] == 0x4D)
                return "image/bmp";

            // fallback
            return "image/jpeg";
        }

        // Trả data: URI sẵn sàng dùng trong src của <img>
        public static string GetImageDataUri(byte[]? data)
        {
            if (data == null || data.Length == 0)
                return string.Empty;

            var mime = GetImageMimeType(data);
            var base64 = Convert.ToBase64String(data);
            return $"data:{mime};base64,{base64}";
        }
    }
}
