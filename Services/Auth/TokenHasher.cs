using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace CoWorkingHub.Services.Auth;

// Random tokens for cookies and email links; only the hash is stored
public static class TokenHasher
{
    public static string NewToken() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    // SHA-256 hash of the token (64 hex characters)
    public static string Hash(string rawToken) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));
}
