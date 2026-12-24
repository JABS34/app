using System;
using System.Collections.Generic;

namespace Berneox.Choices
{
    /// <summary>
    /// What is said when two choices are uncovered. It laughs with the players and never at one of them, and none
    /// of its sentences needs to know whether they are he or she. {0} is who guessed and {1} is who chose.
    /// </summary>
    public sealed class PairLines
    {
        /// <summary>Hits in a row from which they are told.</summary>
        public const int StreakFrom = 3;

        private static readonly string[] HitWords = { "¡Exacto!", "¡Clavado!", "¡Telepatía!", "¡Eso es!", "¡De libro!" };
        private static readonly string[] MissWords = { "¡Sorpresa!", "¡Anda!", "¡Vaya giro!", "¿En serio?", "¡Quién lo diría!" };
        private static readonly string[] HitLines =
        {
            "{0} lleva tiempo tomando nota.",
            "Dos cabezas y una sola idea.",
            "¿Seguro que {0} no miró?",
            "{1}, eres un libro abierto.",
            "{0} ya puede escribir la biografía de {1}.",
            "{0} ni siquiera pestañeó.",
            "Esto ya no es suerte: es brujería de la buena.",
            "{1} piensa en voz alta, está claro.",
            "Alguien ha estado prestando mucha atención.",
            "Ni el búho de Trivia lo habría hecho mejor."
        };
        private static readonly string[] MissLines =
        {
            "{1} todavía guarda algún misterio.",
            "Nadie lo vio venir. {0}, menos que nadie.",
            "{0} acaba de conocer un poco más a {1}.",
            "Apunta, {0}: esto cae en el examen.",
            "Casi. Bueno, no: ni casi.",
            "{0} lo tenía en la punta de la lengua.",
            "Esto pide una explicación, {1}. Con calma.",
            "Giro de guion: {1} tenía otros planes.",
            "{0} pide que se repita la pregunta.",
            "Hasta la hoguera se ha quedado sin palabras."
        };
        // Each one has a single hand to put in the fire: two of each are enough for a game.
        private static readonly string[] VowHitWords = { "¡Sin quemarse!", "¡Ni una chispa!" };
        private static readonly string[] VowMissWords = { "¡Quema, quema!", "¡Ay, ay, ay!" };
        private static readonly string[] VowHitLines = { "La mano de {0} sale del fuego tan fresca.", "{0} se la jugó por {1} y salió de maravilla." };
        private static readonly string[] VowMissLines = { "Un cubo de agua para {0}, por favor.", "{0} sopla la mano y sonríe: valió la pena." };
        private static readonly string[] StreakLines = { "Entre {0} y {1} hay buena señal.", "{0} y {1} van en la misma onda.", "Que alguien compruebe si hay cables." };
        private static readonly string[] Invitations =
        {
            "{1}, cuéntale a {0} por qué.",
            "{0}, pregúntale a {1} qué le hizo decidirse.",
            "¿Cambiaría {1} de idea? Que lo cuente."
        };

        private readonly Random random;
        private readonly Dictionary<string[], Queue<string>> decks = new Dictionary<string[], Queue<string>>();
        private readonly Dictionary<string[], string> dealt = new Dictionary<string[], string>();

        public PairLines(Random random) => this.random = random;

        /// <summary>Writes the word and the sentence of a result. Nothing is said twice until everything has been said.</summary>
        internal void Tell(PairResult result, string guessing, string answering)
        {
            bool hit = result.IsHit, streak = hit && result.Streak >= StreakFrom;
            result.Word = result.Vowed ? Deal(hit ? VowHitWords : VowMissWords) : streak ? "¡" + result.Streak + " seguidas!" : Deal(hit ? HitWords : MissWords);
            string[] kind = result.Vowed ? hit ? VowHitLines : VowMissLines : !hit ? MissLines : result.Streak == StreakFrom ? StreakLines : HitLines;
            result.Line = string.Format(Deal(kind), guessing, answering);
        }

        private string Deal(string[] all)
        {
            if (!decks.TryGetValue(all, out Queue<string> deck)) decks[all] = deck = new Queue<string>();
            if (deck.Count == 0)
            {
                string[] mixed = (string[])all.Clone();
                for (int i = mixed.Length - 1; i > 0; i--)
                {
                    int other = random.Next(i + 1);
                    (mixed[i], mixed[other]) = (mixed[other], mixed[i]);
                }
                // The last one said does not come out first again.
                if (dealt.TryGetValue(all, out string before) && mixed[0] == before) (mixed[0], mixed[mixed.Length - 1]) = (mixed[mixed.Length - 1], mixed[0]);
                foreach (string line in mixed) deck.Enqueue(line);
            }
            return dealt[all] = deck.Dequeue();
        }

        // ---- The end -------------------------------------------------------------------------

        /// <summary>What a percentage means. Every one of them has something good.</summary>
        public static string Verdict(int percent) =>
            percent >= 100 ? "¿Seguro que no son la misma persona?"
            : percent >= 90 ? "Se leen la mente. Da hasta un poco de miedo."
            : percent >= 70 ? "Una mirada y ya se entienden."
            : percent >= 50 ? "Se conocen bien y aún se sorprenden."
            : percent >= 30 ? "Quedan muchas sorpresas por contar."
            : "Está casi todo por descubrir: menuda suerte.";

        /// <summary>What happened in a decision, only with what they did.</summary>
        public static string Tale(PairResult result, string guessing, string answering) =>
            result.IsHit ? answering + " eligió «" + result.Answer + "». " + guessing + " dio con ello en " + Spell(result.Seconds) + "."
            : (result.Vowed ? guessing + " puso la mano en el fuego por «" : "En " + Spell(result.Seconds) + ", " + guessing + " dijo «")
            + result.Guess + "». " + answering + " eligió «" + result.Answer + "».";

        /// <summary>Something to begin to talk about it.</summary>
        internal string Invite(string guessing, string answering) => string.Format(Deal(Invitations), guessing, answering);

        /// <summary>A time as people say it.</summary>
        public static string Spell(double seconds)
        {
            int whole = Math.Max(1, (int)Math.Round(seconds));
            return whole == 1 ? "1 segundo" : whole < 60 ? whole + " segundos" : "más de un minuto";
        }
    }
}
