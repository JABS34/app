using Berneox.Choices;
using Berneox.Piano;

namespace Berneox.Duels
{
    public enum DuelVerdict
    {
        Won,
        Lost,
        Tied,
        /// <summary>In ¿Qué prefieres? nobody wins: the two of them agree or not.</summary>
        Compared
    }

    /// <summary>Who won, and how everything about a duel is said.</summary>
    public static class DuelWords
    {
        public static DuelVerdict Judge(DuelGame game, int mine, int theirs)
        {
            if (game == DuelGame.Choices) return DuelVerdict.Compared;
            if (mine == theirs) return DuelVerdict.Tied;
            // On the board of Memory less is more. Whoever did not finish has the largest mark there is.
            return game == DuelGame.Memory == mine < theirs ? DuelVerdict.Won : DuelVerdict.Lost;
        }

        /// <summary>What is played, as in «Memory, nivel 12 con límite».</summary>
        public static string What(Challenge duel)
        {
            switch (duel.Game)
            {
                case DuelGame.Zombie: return "Zombie Survival";
                case DuelGame.Piano: return duel.Song.Title + (duel.Mode == PianoMode.Calm ? ", en Piano tranquilo" : ", en Piano");
                case DuelGame.Memory: return "Memory, nivel " + duel.Level + (duel.Timed ? " con límite" : " sin límite");
                case DuelGame.Trivia: return duel.Timed ? "Trivia con tiempo" : "Trivia sin tiempo";
                default: return "¿Qué prefieres?" + (duel.Category == DilemmaCategories.All ? string.Empty : ", " + DilemmaCategories.Names[duel.Category].ToLowerInvariant());
            }
        }

        /// <summary>A mark on its own: «1240 puntos», «0:48,3».</summary>
        public static string Mark(DuelGame game, int mark)
        {
            if (game == DuelGame.Choices) return "Diez respuestas";
            if (game != DuelGame.Memory) return mark + (mark == 1 ? " punto" : " puntos");
            if (mark >= Challenge.Unfinished) return "Sin acabar";
            return mark / 600 + ":" + (mark / 10 % 60).ToString("00") + "," + mark % 10;
        }

        /// <summary>What both of them have the same.</summary>
        public static string Same(DuelGame game)
        {
            switch (game)
            {
                case DuelGame.Zombie: return "Los dones salen de la misma baraja para los dos.";
                case DuelGame.Piano: return "La misma canción, con las mismas teclas.";
                case DuelGame.Memory: return "El mismo tablero, con las cartas en el mismo sitio.";
                case DuelGame.Trivia: return "Las mismas preguntas, y los mismos libros para elegir.";
                default: return "Las mismas diez decisiones.";
            }
        }

        /// <summary>What there is to beat.</summary>
        public static string Goal(Challenge duel)
        {
            switch (duel.Game)
            {
                case DuelGame.Zombie: return "Supera " + Mark(duel.Game, duel.Mark) + (duel.Hordes == 0 ? string.Empty : duel.Hordes == 1 ? " y 1 horda" : " y " + duel.Hordes + " hordas") + ".";
                case DuelGame.Memory: return "Resuélvelo en menos de " + Mark(duel.Game, duel.Mark) + ".";
                case DuelGame.Choices: return "Al final verás en cuántas coinciden.";
                default: return "Supera " + Mark(duel.Game, duel.Mark) + ".";
            }
        }

        /// <summary>The message that is sent to a friend.</summary>
        public static string Invite(Challenge duel)
        {
            string code = "Código: " + ChallengeCode.Show(ChallengeCode.Write(duel));
            switch (duel.Game)
            {
                case DuelGame.Choices: return "¿Pensamos igual? Contesta mis diez decisiones de «¿Qué prefieres?» en BERNEOX.\n" + code;
                case DuelGame.Memory: return "Te reto en BERNEOX: " + What(duel) + ". Lo hice en " + Mark(duel.Game, duel.Mark) + ". ¿Me ganas?\n" + code;
                case DuelGame.Zombie: return "Te reto en BERNEOX: " + What(duel) + ". Hice " + Mark(duel.Game, duel.Mark) + (duel.Hordes == 0 ? string.Empty : duel.Hordes == 1 ? " y superé 1 horda" : " y superé " + duel.Hordes + " hordas") + ". ¿Me ganas?\n" + code;
                default: return "Te reto en BERNEOX: " + What(duel) + ". Hice " + Mark(duel.Game, duel.Mark) + ". ¿Me ganas?\n" + code;
            }
        }

        public static string InviteToRoom(string room, Challenge duel) => "Juguemos a la vez en BERNEOX: " + What(duel) + ".\nSala: " + ChallengeCode.Show(room);

        public static string Title(DuelGame game, int mine, int theirs)
        {
            switch (Judge(game, mine, theirs))
            {
                case DuelVerdict.Won: return "¡Ganaste el reto!";
                case DuelVerdict.Lost: return "Esta vez no";
                case DuelVerdict.Tied: return "¡Empate!";
                default:
                    int same = DuelAnswers.Agreed(mine, theirs, out int both);
                    return both == 0 ? "Nada que comparar" : "Coinciden en " + same + " de " + both;
            }
        }

        /// <summary>The line under the title: by how much, or what it means.</summary>
        public static string Detail(DuelGame game, int mine, int theirs)
        {
            if (game == DuelGame.Choices)
            {
                int same = DuelAnswers.Agreed(mine, theirs, out int both);
                if (both == 0) return "No hay ninguna que hayan contestado los dos.";
                float share = (float)same / both;
                return share >= 0.9f ? "Son tal para cual." : share >= 0.6f ? "Piensan muy parecido." : share >= 0.4f ? "Mitad y mitad: hay de qué hablar." : share > 0.1f ? "Casi siempre al revés. ¡A discutir!" : "Opuestos por completo.";
            }
            if (mine == theirs) return "Los dos hicieron exactamente lo mismo.";
            if (game != DuelGame.Memory)
            {
                int gap = System.Math.Abs(mine - theirs);
                return mine > theirs ? "Le sacaste " + Mark(game, gap) + "." : gap == 1 ? "Te faltó 1 punto." : "Te faltaron " + Mark(game, gap) + ".";
            }
            if (mine >= Challenge.Unfinished) return "Tu rival terminó el tablero.";
            if (theirs >= Challenge.Unfinished) return "Tu rival no terminó el tablero.";
            string time = System.Math.Abs(mine - theirs) is int tenths && tenths < 600 ? tenths / 10 + "," + tenths % 10 + " s" : Mark(game, tenths);
            return mine < theirs ? "Fuiste " + time + " más rápido." : "Te faltaron " + time + ".";
        }
    }
}
