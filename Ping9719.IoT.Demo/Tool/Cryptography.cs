using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Markup;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 密码学
    /// </summary>
    public static class Cryptography
    {
        /// <summary>
        /// DES 加密
        /// </summary>
        public static string DESEncrypt(string text, string key = "9C2A463B")
        {
            using (DESCryptoServiceProvider des = new DESCryptoServiceProvider())
            {
                des.Key = Encoding.ASCII.GetBytes(MD5Hash(key).Substring(0, 8));
                des.IV = Encoding.ASCII.GetBytes(MD5Hash(key).Substring(0, 8));
                MemoryStream ms = new MemoryStream();
                CryptoStream cs = new CryptoStream(ms, des.CreateEncryptor(), CryptoStreamMode.Write);
                byte[] inputByteArray = Encoding.UTF8.GetBytes(text);
                cs.Write(inputByteArray, 0, inputByteArray.Length);
                cs.FlushFinalBlock();
                StringBuilder ret = new StringBuilder();
                foreach (byte b in ms.ToArray())
                {
                    ret.AppendFormat("{0:X2}", b);
                }
                return ret.ToString();
            }
        }

        /// <summary>
        /// DES 解密
        /// </summary>
        public static string DESDecrypt(string text, string key = "9C2A463B")
        {
            using (DESCryptoServiceProvider des = new DESCryptoServiceProvider())
            {
                byte[] inputByteArray = new byte[text.Length / 2];
                for (int x = 0; x < text.Length / 2; x++)
                {
                    int i = (Convert.ToInt32(text.Substring(x * 2, 2), 16));
                    inputByteArray[x] = (byte)i;
                }

                des.Key = Encoding.ASCII.GetBytes(MD5Hash(key).Substring(0, 8));
                des.IV = Encoding.ASCII.GetBytes(MD5Hash(key).Substring(0, 8));
                MemoryStream ms = new MemoryStream();
                CryptoStream cs = new CryptoStream(ms, des.CreateDecryptor(), CryptoStreamMode.Write);
                cs.Write(inputByteArray, 0, inputByteArray.Length);
                cs.FlushFinalBlock();
                return Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        /// <summary>
        /// RSA 秘钥
        /// </summary>
        /// <returns>1公钥 2私钥</returns>
        public static Tuple<string, string> RSAKey()
        {
            using (var rsa = new RSACryptoServiceProvider())
            {
                return Tuple.Create(rsa.ToXmlString(false), rsa.ToXmlString(true));
            }
        }

        /// <summary>
        /// RSA 加密
        /// </summary>
        /// <param name="text">内容</param>
        /// <param name="publicKey">公钥</param>
        public static string RSAEncrypt(string text, string publicKey)
        {
            using (var rsa = new RSACryptoServiceProvider())
            {
                rsa.FromXmlString(publicKey);
                return Encoding.UTF8.GetString(rsa.Encrypt(Encoding.UTF8.GetBytes(text), false));
            }
        }

        /// <summary>
        /// RSA 解密
        /// </summary>
        /// <param name="text">内容</param>
        /// <param name="privateKey">私钥</param>
        public static string RSADecrypt(string text, string privateKey)
        {
            using (var rsa = new RSACryptoServiceProvider())
            {
                rsa.FromXmlString(privateKey);
                return Encoding.UTF8.GetString(rsa.Decrypt(Encoding.UTF8.GetBytes(text), false));
            }
        }

        /// <summary>
        /// RSA+DES 秘钥
        /// </summary>
        /// <returns>1公钥 2私钥</returns>
        public static Tuple<string, string> RSADESKey()
        {
            using (var rsa = new RSACryptoServiceProvider())
            {
                return Tuple.Create(DESEncrypt(rsa.ToXmlString(false)), DESEncrypt(rsa.ToXmlString(true)));
            }
        }

        /// <summary>
        /// RSA+DES 加密
        /// </summary>
        /// <param name="text">内容</param>
        /// <param name="publicKey">公钥</param>
        public static string RSADESEncrypt(string text, string publicKey)
        {
            using (var rsa = new RSACryptoServiceProvider())
            {
                rsa.FromXmlString(DESDecrypt(publicKey));
                return Convert.ToBase64String(rsa.Encrypt(Encoding.UTF8.GetBytes(text), false));
            }
        }

        /// <summary>
        /// RSA+DES 解密
        /// </summary>
        /// <param name="text">内容</param>
        /// <param name="privateKey">私钥</param>
        public static string RSADESDecrypt(string text, string privateKey)
        {
            using (var rsa = new RSACryptoServiceProvider())
            {
                rsa.FromXmlString(DESDecrypt(privateKey));
                return Encoding.UTF8.GetString(rsa.Decrypt(Convert.FromBase64String(text), false));
            }
        }

        /// <summary>
        /// 计算字符串的MD5哈希值
        /// </summary>
        /// <param name="text">待哈希的字符串</param>
        /// <returns>MD5哈希值的十六进制字符串表示</returns>
        public static string MD5Hash(string text)
        {
            using (MD5 md5 = MD5.Create())
            {
                byte[] inputBytes = Encoding.UTF8.GetBytes(text);
                byte[] hashBytes = md5.ComputeHash(inputBytes);
                StringBuilder sb = new StringBuilder();
                foreach (byte b in hashBytes)
                {
                    sb.Append(b.ToString("x2"));
                }
                return sb.ToString();
            }
        }
    }
}
