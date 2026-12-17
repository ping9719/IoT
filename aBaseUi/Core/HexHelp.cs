using System;
using System.Linq;
using System.Text;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// Hex 文本工具
    /// </summary>
    public static class HexHelp
    {
        /// <summary>
        /// "01 A0 FF" → bytes
        /// </summary>
        public static byte[] Parse(string hex)
        {
            if (string.IsNullOrWhiteSpace(hex))
                return Array.Empty<byte>();
            var clean = new string(hex.Where(c => !char.IsWhiteSpace(c) && c != '-' && c != ',').ToArray());
            if (clean.Length % 2 != 0)
                throw new FormatException("Hex长度必须为偶数");
            var bytes = new byte[clean.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
                bytes[i] = Convert.ToByte(clean.Substring(i * 2, 2), 16);
            return bytes;
        }

        /// <summary>
        /// bytes → "01 A0 FF"
        /// </summary>
        public static string ToHex(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0)
                return string.Empty;
            return string.Join(" ", bytes.Select(b => b.ToString("X2")));
        }
    }
}