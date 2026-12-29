using System;
using System.Collections.Generic;

namespace Berneox.Legal
{
    /// <summary>Who answers for BERNEOX. Only the owner can write it: see docs/PUBLICAR.md.</summary>
    [Serializable]
    public sealed class LegalOwner
    {
        public string name = string.Empty;
        public string address = string.Empty;
        public string country = string.Empty;
        public string mail = string.Empty;
        /// <summary>The day from which the texts hold, as it is read: «1 de febrero de 2027».</summary>
        public string date = string.Empty;
        /// <summary>The person who knows about law and has read them.</summary>
        public string reviewedBy = string.Empty;

        /// <summary>What is still blank, in the words of the file.</summary>
        public IEnumerable<string> Missing()
        {
            if (string.IsNullOrWhiteSpace(name)) yield return "name";
            if (string.IsNullOrWhiteSpace(address)) yield return "address";
            if (string.IsNullOrWhiteSpace(country)) yield return "country";
            if (!IsMail(mail)) yield return "mail";
            if (string.IsNullOrWhiteSpace(date)) yield return "date";
            if (string.IsNullOrWhiteSpace(reviewedBy)) yield return "reviewedBy";
        }

        public bool IsComplete
        {
            get
            {
                foreach (string _ in Missing()) return false;
                return true;
            }
        }

        private static bool IsMail(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || text.IndexOf(' ') >= 0) return false;
            int at = text.IndexOf('@');
            return at > 0 && at == text.LastIndexOf('@') && text.IndexOf('.', at) > at + 1 && !text.EndsWith(".", StringComparison.Ordinal);
        }
    }

    /// <summary>What this version of the app has, because the texts only speak of that.</summary>
    [Flags]
    public enum LegalFeatures
    {
        None = 0,
        Google = 1,
        Ads = 2,
        Shop = 4,
        /// <summary>Two people playing at the same time.</summary>
        Duels = 8
    }

    public enum LegalKind
    {
        Title,
        Heading,
        Text,
        Point
    }

    public readonly struct LegalPart
    {
        public readonly LegalKind Kind;
        public readonly string Text;

        public LegalPart(LegalKind kind, string text)
        {
            Kind = kind;
            Text = text;
        }
    }

    /// <summary>One of the texts, and what it answers in a few words.</summary>
    public sealed class LegalDocument
    {
        /// <summary>The name of its file and of its page on the web.</summary>
        public readonly string Id;
        public readonly string Title;
        public readonly string Summary;

        internal LegalDocument(string id, string title, string summary)
        {
            Id = id;
            Title = title;
            Summary = summary;
        }
    }

    /// <summary>
    /// The four texts that an app needs before anybody pays. They are written once, and both the app and its web page
    /// (tools/legal) are made from them. Each line is a title (#), a heading (##), a point (-) or a paragraph. A mark
    /// in front, such as [tienda] or [!tienda], keeps the line only when the app has that or does not have it.
    /// </summary>
    public static class LegalTexts
    {
        public const string Blank = "(por completar)";

        public static readonly IReadOnlyList<LegalDocument> All = new[]
        {
            new LegalDocument("terminos", "Condiciones de uso", "Las reglas para usar BERNEOX"),
            new LegalDocument("privacidad", "Privacidad", "Qué datos hay y qué puedes hacer con ellos"),
            new LegalDocument("reembolsos", "Compras y devoluciones", "Cómo recuperar tu dinero"),
            new LegalDocument("licencia", "Licencia de la aplicación", "Tu permiso, y las letras y obras de otros")
        };

        public static LegalDocument Find(string id)
        {
            foreach (LegalDocument document in All) if (document.Id == id) return document;
            return null;
        }

        /// <exception cref="FormatException">A mark or a blank that nobody knows: better to see it in a test than in the app.</exception>
        public static List<LegalPart> Read(string text, LegalOwner owner, LegalFeatures features)
        {
            var parts = new List<LegalPart>();
            foreach (string raw in (text ?? string.Empty).Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length > 0 && line[0] == '[')
                {
                    int end = line.IndexOf(']');
                    if (end < 0) throw new FormatException("A mark without its end: " + line);
                    if (!Holds(line.Substring(1, end - 1), features)) continue;
                    line = line.Substring(end + 1).Trim();
                }
                if (line.Length == 0) continue;
                line = Complete(line, owner ?? new LegalOwner());
                if (line.StartsWith("## ", StringComparison.Ordinal)) parts.Add(new LegalPart(LegalKind.Heading, line.Substring(3)));
                else if (line.StartsWith("# ", StringComparison.Ordinal)) parts.Add(new LegalPart(LegalKind.Title, line.Substring(2)));
                else if (line.StartsWith("- ", StringComparison.Ordinal)) parts.Add(new LegalPart(LegalKind.Point, line.Substring(2)));
                else parts.Add(new LegalPart(LegalKind.Text, line));
            }
            return parts;
        }

        private static bool Holds(string mark, LegalFeatures features)
        {
            bool not = mark.StartsWith("!", StringComparison.Ordinal);
            LegalFeatures any = (not ? mark.Substring(1) : mark) switch
            {
                "google" => LegalFeatures.Google,
                "anuncios" => LegalFeatures.Ads,
                "tienda" => LegalFeatures.Shop,
                "linea" => LegalFeatures.Duels,
                "servidor" => LegalFeatures.Shop | LegalFeatures.Duels,
                "red" => LegalFeatures.Ads | LegalFeatures.Shop | LegalFeatures.Duels,
                _ => throw new FormatException("Nobody knows the mark " + mark)
            };
            return (features & any) != 0 != not;
        }

        private static string Complete(string line, LegalOwner owner)
        {
            line = Put(line, "{nombre}", owner.name);
            line = Put(line, "{direccion}", owner.address);
            line = Put(line, "{pais}", owner.country);
            line = Put(line, "{correo}", owner.mail);
            line = Put(line, "{fecha}", owner.date);
            if (line.IndexOf('{') >= 0) throw new FormatException("Nobody knows the blank of: " + line);
            return line;
        }

        private static string Put(string line, string blank, string value) => line.Replace(blank, string.IsNullOrWhiteSpace(value) ? Blank : value.Trim().Replace("{", string.Empty));
    }
}
