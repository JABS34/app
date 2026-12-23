using System;
using System.Text;

namespace Berneox.Account
{
    public enum AccountKind
    {
        /// <summary>Nobody has chosen yet: the app asks after the logo.</summary>
        None,
        /// <summary>Plays everything, but cannot buy.</summary>
        Guest,
        Google
    }

    /// <summary>
    /// Who plays on this device. Only a name to greet with is kept: no mail, no picture and no token.
    /// </summary>
    [Serializable]
    public sealed class PlayerAccount
    {
        public const int LongestName = 24;

        public int kind;
        public string name = string.Empty;

        public AccountKind Kind => kind == (int)AccountKind.Guest ? AccountKind.Guest : kind == (int)AccountKind.Google ? AccountKind.Google : AccountKind.None;
        public bool HasEntered => Kind != AccountKind.None;

        public static PlayerAccount Guest() => new PlayerAccount { kind = (int)AccountKind.Guest };
        public static PlayerAccount Google(string displayName) => new PlayerAccount { kind = (int)AccountKind.Google, name = CleanName(displayName) };

        /// <summary>Repairs whatever was stored by hand or by another version.</summary>
        public PlayerAccount Checked() => new PlayerAccount { kind = (int)Kind, name = Kind == AccountKind.Google ? CleanName(name) : string.Empty };

        /// <summary>One line, without control characters, that always fits where it is written.</summary>
        public static string CleanName(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            StringBuilder clean = new StringBuilder(LongestName);
            for (int i = 0; i < text.Length; i++)
            {
                char letter = text[i];
                bool space = char.IsWhiteSpace(letter);
                if (space && (clean.Length == 0 || clean[clean.Length - 1] == ' ')) continue;
                if (!space && (char.IsControl(letter) || char.GetUnicodeCategory(letter) == System.Globalization.UnicodeCategory.Format)) continue;
                bool pair = char.IsHighSurrogate(letter) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]);
                // Half of a letter made of two pieces would be drawn as a box.
                if (!pair && char.IsSurrogate(letter)) continue;
                if (clean.Length + (pair ? 2 : 1) > LongestName) break;
                clean.Append(space ? ' ' : letter);
                if (pair) clean.Append(text[++i]);
            }
            return clean.ToString().Trim();
        }
    }

    /// <summary>What stands between a player and a purchase.</summary>
    public enum PurchaseGate
    {
        Open,
        /// <summary>A guest has to sign in first.</summary>
        NeedsAccount,
        /// <summary>Only a server can confirm who somebody is and what was paid.</summary>
        NeedsServer
    }

    public static class Purchases
    {
        public static PurchaseGate GateFor(PlayerAccount account, bool serverConfirmsAccount)
        {
            if (account == null || account.Kind != AccountKind.Google) return PurchaseGate.NeedsAccount;
            return serverConfirmsAccount ? PurchaseGate.Open : PurchaseGate.NeedsServer;
        }
    }

    /// <summary>The identifier that Google gives to BERNEOX. It is public; the secret that comes with it is not.</summary>
    [Serializable]
    public sealed class GoogleClient
    {
        private const string Ending = ".apps.googleusercontent.com";

        public string webClientId = string.Empty;

        public bool IsValid => IsClientId(webClientId);

        /// <summary>A number, a dash, letters and digits, and always the same ending.</summary>
        public static bool IsClientId(string id)
        {
            if (string.IsNullOrEmpty(id) || !id.EndsWith(Ending, StringComparison.Ordinal)) return false;
            string own = id.Substring(0, id.Length - Ending.Length);
            int dash = own.IndexOf('-');
            if (dash < 6 || own.Length - dash - 1 < 8) return false;
            for (int i = 0; i < own.Length; i++)
            {
                char letter = own[i];
                bool digit = letter >= '0' && letter <= '9';
                if (i < dash ? !digit : i > dash && !digit && (letter < 'a' || letter > 'z')) return false;
            }
            return true;
        }

        /// <summary>A secret of Google pasted by mistake, which must never travel inside the app.</summary>
        public static bool LooksLikeSecret(string text) =>
            !string.IsNullOrEmpty(text) && (text.IndexOf("GOCSPX-", StringComparison.Ordinal) >= 0 || text.IndexOf("client_secret", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("PRIVATE KEY", StringComparison.Ordinal) >= 0);
    }
}
