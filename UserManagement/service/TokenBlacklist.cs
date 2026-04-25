using System.Collections.Concurrent;

namespace UserManagementAPI.Services
{
    public static class TokenBlacklistService
    {
        private static readonly ConcurrentDictionary<string, DateTime> _blacklistedTokens = new();

        public static void Revoke(string token)
        {
            _blacklistedTokens[token] = DateTime.UtcNow;
        }

        public static bool IsRevoked(string token)
        {
            return _blacklistedTokens.ContainsKey(token);
        }
    }
}