using System.Security.Cryptography;
using System.Text;

namespace HaeginBookstore.Utils;

public static class PasswordHelper
{
    public static string HashPassword(string plainText)
    {
        if (string.IsNullOrEmpty(plainText))
            return string.Empty;

        byte[] bytes = Encoding.UTF8.GetBytes("HAEGIN_XML_" + plainText);
        byte[] hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash);
    }

    public static bool VerifyPassword(string plainText, string storedHash)
    {
        if (string.IsNullOrWhiteSpace(storedHash))
            return false;

        string computed = HashPassword(plainText);
        return string.Equals(computed, storedHash, StringComparison.OrdinalIgnoreCase);
    }
}
