using System;
using System.Collections.Generic;
using System.Linq;
using Berneox.Chess;

namespace Berneox.Progress
{
    /// <summary>A personal goal measured from the records on this device. It never grants COINS.</summary>
    public sealed class Medal
    {
        private readonly Func<PlayerRecords, int> measure;

        public readonly string Game;
        public readonly string Title;
        public readonly string Detail;
        public readonly string Icon;
        public readonly int Target;

        public Medal(string game, string icon, string title, string detail, int target, Func<PlayerRecords, int> measure)
        {
            Game = game;
            Icon = icon;
            Title = title;
            Detail = detail;
            Target = target;
            this.measure = measure;
        }

        public int Progress(PlayerRecords records) => Math.Max(0, Math.Min(Target, measure(records)));
        public bool IsWon(PlayerRecords records) => Progress(records) >= Target;
    }

    /// <summary>Five medals for each game, from the easiest to the hardest.</summary>
    public static class Medals
    {
        public const int PerGame = 5;
        // 4 x 4, so that luck on the smallest boards is not enough.
        private const int CleanSize = 2;

        public static readonly IReadOnlyList<Medal> All = new[]
        {
            new Medal("zombie", "moon", "Primera noche", "Juega una partida", 1, r => r.Survival.runsPlayed),
            new Medal("zombie", "memory_cabin", "Refugio firme", "Supera 3 hordas en una partida", 3, r => r.Survival.bestHordesCleared),
            new Medal("zombie", "attack", "Guardia nocturna", "Derrota a 100 zombis en total", 100, r => r.Survival.totalZombies),
            new Medal("zombie", "backpack", "Manos ocupadas", "Reúne 300 recursos en total", 300, r => r.Survival.totalResources),
            new Medal("zombie", "boss", "Cae el Coloso", "Supera 5 hordas en una partida", 5, r => r.Survival.bestHordesCleared),

            new Medal("piano", "piano_note", "Primeras notas", "Toca una canción", 1, r => r.Piano.gamesPlayed),
            new Medal("piano", "fire", "Oído fino", "Encadena 30 teclas perfectas", 30, r => r.Piano.bestStreak),
            new Medal("piano", "memory_star", "Bis, bis", "Consigue 3 estrellas en una canción", 1, r => r.Piano.SongsComplete),
            new Medal("piano", "game_piano", "Repertorio", "Consigue estrellas en 6 canciones", 6, r => r.Piano.SongsWithStars),
            new Medal("piano", "memory_crown", "Virtuoso", "Consigue 5 coronas en total", 5, r => r.Piano.Crowns),

            new Medal("memory", "game_memory", "Primeras parejas", "Resuelve un tablero", 1, r => r.BoardsSolved),
            new Medal("memory", "check", "Ni un fallo", "Resuelve sin fallos uno de 4 × 4 o mayor", 1, r => r.SolvedCleanly(CleanSize) ? 1 : 0),
            new Medal("memory", "clock", "Contra el reloj", "Llega al nivel 6 con límite", 6, r => r.Memory.timed.highestLevel),
            new Medal("memory", "memory_mushroom", "Cabeza llena", "Resuelve 30 tableros", 30, r => r.BoardsSolved),
            new Medal("memory", "memory_crown", "Memoria de elefante", "Llega al nivel 12 con límite", 12, r => r.Memory.timed.highestLevel),

            new Medal("chess", "chess_pawn", "Primer movimiento", "Mueve 10 veces en Ajedrez", 10, r => r.Chess.movesMade),
            new Medal("chess", "game_chess", "Jaque mate", "Gana a un rival", 1, r => r.Chess.RivalsBeaten),
            new Medal("chess", "hint", "Lo vi venir", "Resuelve 25 mates en total", 25, r => r.Chess.matesSolved),
            new Medal("chess", "chess_queen", "Sin ayuda", "Gana a 3 rivales sin pistas ni deshacer", 3, r => r.Chess.Crowns),
            new Medal("chess", "memory_crown", "Dueño del tablero", "Gana a los seis rivales", ChessRivals.Count, r => r.Chess.RivalsBeaten)
        };

        public static IEnumerable<Medal> Of(string game) => All.Where(m => m.Game == game);
        public static int Won(PlayerRecords records) => All.Count(m => m.IsWon(records));
        public static int Won(PlayerRecords records, string game) => Of(game).Count(m => m.IsWon(records));
    }
}
