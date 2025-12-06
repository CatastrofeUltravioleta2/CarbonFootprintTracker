using System.Text;
using System.Security.Cryptography;

public static class TokenHelpers
{
    public static int ValidateToken(string token, byte[] HMAC_KEY)
    {
        try
        {
            var parts = token.Split(new[] { ':' }, 2);
            if (parts.Length != 2) 
                return -1;
            var idPart = parts[0];
            var sigPart = parts[1];

            if (!int.TryParse(idPart, out var id)) return -1;

            var sig = Base64UrlDecode(sigPart);
            if (sig == null) 
                return -1;

            var idBytes = Encoding.UTF8.GetBytes(idPart);
            using var hmac = new HMACSHA256(HMAC_KEY);
            var expected = hmac.ComputeHash(idBytes);

            if (!CryptographicOperations.FixedTimeEquals(expected, sig)) 
                return -1;

            return id;
        }
        catch
        {
            return -1;
        }
    }

    private static byte[]? Base64UrlDecode(string s)
    {
        if (string.IsNullOrEmpty(s)) return null;
        s = s.Replace('-', '+').Replace('_', '/');
        switch (s.Length % 4)
        {
            case 2: s += "=="; break;
            case 3: s += "="; break;
        }
        try { return Convert.FromBase64String(s); }
        catch { return null; }
    }
}