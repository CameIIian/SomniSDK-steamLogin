using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace SomniumSteamLogin
{
    // Shared by the Unity editor, the Windows helper, and the offline tests.
    [Serializable]
    public sealed class BridgeMessage
    {
        public string secret;
        public string token;
        public string error;
    }

    public static class BridgeProtocol
    {
        public const int MaxMessageCharacters = 32768;
        public const int LoginTimeoutSeconds = 300;
        public const string Website = "https://somniumspace.com/ja/auth";
        public const string IdentityOrigin = "https://identity.somniumspace.org";

        public static bool IsSessionOrigin(string value)
        {
            Uri uri;
            return Uri.TryCreate(value, UriKind.Absolute, out uri) &&
                   uri.Scheme == Uri.UriSchemeHttps && uri.IsDefaultPort &&
                   uri.Host.Equals("somniumspace.com", StringComparison.OrdinalIgnoreCase) &&
                   string.IsNullOrEmpty(uri.UserInfo);
        }

        public static bool IsAllowedNavigation(string value)
        {
            Uri uri;
            if (!Uri.TryCreate(value, UriKind.Absolute, out uri) ||
                uri.Scheme != Uri.UriSchemeHttps || !uri.IsDefaultPort ||
                !string.IsNullOrEmpty(uri.UserInfo)) return false;
            switch (uri.Host.ToLowerInvariant())
            {
                case "somniumspace.com":
                case "www.somniumspace.com":
                case "identity.somniumspace.org":
                case "steamcommunity.com":
                case "store.steampowered.com":
                case "login.steampowered.com":
                case "help.steampowered.com":
                    return true;
                default: return false;
            }
        }

        public static string NormalizeToken(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) throw new FormatException("認証トークンがありません。");
            var token = value.Trim();
            if (token.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) token = token.Substring(7).Trim();
            if (token.Length > 16384 || !Regex.IsMatch(token, @"\A[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+\z"))
                throw new FormatException("認証トークンの形式が正しくありません。");
            // Shape checking is not authentication. The official SDK endpoint must verify it.
            return token;
        }

        public static bool IsValidSecret(string expected, string received)
        {
            if (expected == null || received == null || expected.Length != 64 || received.Length != 64) return false;
            int difference = 0;
            for (int index = 0; index < expected.Length; index++) difference |= expected[index] ^ received[index];
            return difference == 0;
        }

        public static string ReadMessage(Stream input)
        {
            using (var reader = new StreamReader(input, new UTF8Encoding(false, true)))
            {
                var builder = new StringBuilder();
                int next;
                while ((next = reader.Read()) != -1 && next != '\n')
                {
                    if (builder.Length >= MaxMessageCharacters) throw new InvalidDataException();
                    builder.Append((char)next);
                }
                if (next != '\n') throw new InvalidDataException();
                return builder.ToString();
            }
        }
    }
}
