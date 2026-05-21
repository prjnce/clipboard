using System.Security.Cryptography;
using System.Text;

namespace ClipboardHistory.Services;

public static class ClipboardDataProtector
{
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("ClipboardHistory.v1");

    public static byte[]? ProtectString(string? value)
    {
        return string.IsNullOrEmpty(value) ? null : ProtectBytes(Encoding.UTF8.GetBytes(value));
    }

    public static string? UnprotectString(byte[]? value)
    {
        if (value is null || value.Length == 0)
        {
            return null;
        }

        return Encoding.UTF8.GetString(UnprotectBytes(value));
    }

    public static byte[]? ProtectBytes(byte[]? value)
    {
        if (value is null || value.Length == 0)
        {
            return null;
        }

        return ProtectedData.Protect(value, Entropy, DataProtectionScope.CurrentUser);
    }

    public static byte[] UnprotectBytes(byte[] value)
    {
        return ProtectedData.Unprotect(value, Entropy, DataProtectionScope.CurrentUser);
    }

    public static bool LooksProtected(byte[]? value)
    {
        if (value is null || value.Length == 0)
        {
            return false;
        }

        try
        {
            _ = UnprotectBytes(value);
            return true;
        }
        catch (CryptographicException)
        {
            return false;
        }
    }
}
