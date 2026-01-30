using Microsoft.AspNetCore.Http;
using System.Text.Json;

namespace MenFashionProject.Helpers
{
    public static class SessionExtensions
    {
        /// <summary>
        /// Lưu một đối tượng vào Session dưới dạng chuỗi JSON
        /// </summary>
        /// <typeparam name="T">Kiểu dữ liệu của đối tượng</typeparam>
        /// <param name="session">Interface ISession</param>
        /// <param name="key">Khóa định danh trong Session</param>
        /// <param name="value">Giá trị đối tượng cần lưu</param>
        public static void Set<T>(this ISession session, string key, T value)
        {
            if (value == null) return;
            session.SetString(key, JsonSerializer.Serialize(value));
        }

        /// <summary>
        /// Lấy một đối tượng từ Session và giải mã từ chuỗi JSON
        /// </summary>
        /// <typeparam name="T">Kiểu dữ liệu cần trả về</typeparam>
        /// <param name="session">Interface ISession</param>
        /// <param name="key">Khóa định danh trong Session</param>
        /// <returns>Đối tượng kiểu T hoặc giá trị mặc định nếu không tìm thấy</returns>
        public static T? Get<T>(this ISession session, string key)
        {
            var value = session.GetString(key);
            // Nếu không tìm thấy giá trị (null), trả về default (null cho class)
            return value == null ? default : JsonSerializer.Deserialize<T>(value);
        }
    }
}