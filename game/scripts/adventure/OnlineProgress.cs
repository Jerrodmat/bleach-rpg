using System;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace Adventure;

internal static class OnlineRules
{
    public const int DefaultPort = 7788;
    public const int NonceLength = 24;
    public static string NewCode() =>
        RandomNumberGenerator.GetInt32(1_000_000).ToString("D6", CultureInfo.InvariantCulture);
    public static bool ValidCode(string code) => code.Length == 6 && code.All(char.IsAsciiDigit);

    // Bind each proof to the host's fresh challenge. The invite code never
    // appears in the handshake. ENet itself is an unencrypted game transport.
    public static byte[] Proof(string code, byte[] nonce) =>
        HMACSHA256.HashData(Encoding.ASCII.GetBytes("Bell co-op 1/" + code), nonce);
    public static bool ValidProof(string code, byte[] nonce, byte[] response) =>
        nonce.Length == NonceLength && response.Length == 32 && ValidCode(code) &&
        CryptographicOperations.FixedTimeEquals(response, Proof(code, nonce));

    public static bool ReadPort(string value, out int port) =>
        int.TryParse(value.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out port)
        && port is > 0 and <= 65535;

    public static bool ReadEndpoint(string text, out string host, out int port)
    {
        string[] parts = text.Trim().Split(':');
        host = parts[0].Trim();
        port = DefaultPort;
        if (parts.Length > 2 || (parts.Length == 2 && !ReadPort(parts[1], out port))) return false;
        if (host.Length is 0 or > 253) return false;
        // IPAddress also accepts abbreviated, hex and octal IPv4 addresses.
        // Require dotted decimal so copying an address has one clear meaning.
        if (IPAddress.TryParse(host, out var ip))
        {
            if (host != ip.ToString() || !ValidAddress(ip)) return false;
            return true;
        }
        return !host.All(c => c == '.' || char.IsAsciiDigit(c)) &&
            host.Split('.').All(part => part.Length is >= 1 and <= 63 && part[0] != '-' &&
            part[^1] != '-' && part.All(c => char.IsAsciiLetterOrDigit(c) || c == '-'));
    }

    public static bool ValidAddress(IPAddress ip) =>
        ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork &&
        ip.GetAddressBytes()[0] is > 0 and < 224;
}
