using System;
using System.Collections.Generic;

namespace Berneox.Duels
{
    /// <summary>What the phone sends to the room. It is written as it travels.</summary>
    [Serializable]
    public sealed class DuelCall
    {
        public string action = string.Empty;
        public string room = string.Empty;
        public string key = string.Empty;
        public int game, variant, seed, edition;
        public int[] editions = new int[0];
        public bool ready, done;
        public int step, mark;
        /// <summary>In a game of chess: how much of what has been said is known here, and what this player adds to it.</summary>
        public int heard;
        public string say = string.Empty;
    }

    /// <summary>What the room answers: the game, and how the other one is doing.</summary>
    [Serializable]
    public sealed class DuelAnswer
    {
        public string error = string.Empty;
        public string room = string.Empty;
        public int game, variant, seed, edition;
        public int startsIn = -1;
        public bool joined, done, gone, left;
        public int step, mark;
        /// <summary>What has been said since the place <see cref="from"/>, each thing with the seat of whoever said it.</summary>
        public int from;
        public string[] said = new string[0];
    }

    public enum DuelPhase
    {
        /// <summary>Asking for a room, or for a seat in one.</summary>
        Knocking,
        /// <summary>The room is there and nobody has come yet.</summary>
        Waiting,
        /// <summary>Both are in, and each phone opens the game.</summary>
        Meeting,
        /// <summary>Three, two, one.</summary>
        Counting,
        Playing,
        /// <summary>Both have finished, or the other one has left.</summary>
        Over,
        /// <summary>There is no room any more. <see cref="DuelRoom.Problem"/> says why.</summary>
        Lost
    }

    /// <summary>
    /// One side of a game at the same time as somebody else. It decides what is sent and when, and what each answer means;
    /// whoever has a connection carries it (see DuelLink). The game itself never waits for the network.
    /// </summary>
    public sealed class DuelRoom
    {
        /// <summary>Seconds without an answer after which the connection is given up while there is nothing to play yet, and after having played.</summary>
        public const double Patience = 20.0, LongPatience = 45.0;
        private const double WaitingPace = 2.5, MeetingPace = 1.0, PlayingPace = 3.0, MostApart = 8.0;
        /// <summary>While the other one thinks their move, and when they have been thinking it for a while.</summary>
        private const double ListeningPace = 1.5, QuietPace = 2.5, Quiet = 60.0;
        /// <summary>A phone that has been asleep, with another app in front, has not been waiting all that time.</summary>
        private const double MostAtOnce = 1.0;

        private readonly string key;
        private readonly int[] editions;
        private readonly bool isHost;
        private readonly List<string> said = new List<string>();
        private double now, nextCall, lastAnswer, lastNews, startsAt;
        private int failures;
        private bool ready, done, told, sayingNow;
        private int step, mark;

        /// <summary>Opens a room for this game.</summary>
        public static DuelRoom Open(Challenge game, string key) => new DuelRoom(key, null) { Game = game };

        /// <summary>Sits down in the room of somebody else.</summary>
        /// <param name="editions">The contents that this version has of each game.</param>
        public static DuelRoom Join(string code, string key, int[] editions) => new DuelRoom(key, editions) { Code = code };

        private DuelRoom(string key, int[] editions)
        {
            this.key = key;
            this.editions = editions ?? new int[0];
            isHost = editions == null;
        }

        public DuelPhase Phase { get; private set; } = DuelPhase.Knocking;
        public Challenge Game { get; private set; }
        /// <summary>The six letters that the other one needs.</summary>
        public string Code { get; private set; } = string.Empty;
        /// <summary>What happened, in words for the player.</summary>
        public string Problem { get; private set; } = string.Empty;
        public int TheirStep { get; private set; }
        public int TheirMark { get; private set; }
        public bool TheyAreDone { get; private set; }
        /// <summary>The other one has not been heard of for a while, or has left.</summary>
        public bool TheyAreGone { get; private set; }
        /// <summary>The other one has said goodbye, and will not come back.</summary>
        public bool TheyLeft { get; private set; }
        /// <summary>Whoever opened the room sits in 0, and whoever came in, in 1.</summary>
        public int Seat => isHost ? 0 : 1;
        /// <summary>All that both have said, in the order that the room gave it. Both phones have the same list.</summary>
        public IReadOnlyList<string> Said => said;
        /// <summary>What this player wants to add and the room has not taken yet, or nothing.</summary>
        public string Saying { get; private set; } = string.Empty;
        /// <summary>This player has nothing to do but wait for the other one, so it is asked more often.</summary>
        public bool IsListening { get; set; }
        public bool IsDone => done;
        /// <summary>Seconds left before the game begins.</summary>
        public double StartsIn => Phase == DuelPhase.Counting ? Math.Max(0.0, startsAt - now) : 0.0;
        /// <summary>The last calls have not arrived. The game goes on all the same.</summary>
        public bool IsShaky => failures >= 2 && Phase != DuelPhase.Lost && Phase != DuelPhase.Over;

        /// <summary>Time goes by, also during a pause.</summary>
        public void Tick(double seconds)
        {
            if (seconds > 0.0) now += Math.Min(seconds, MostAtOnce);
            if (Phase == DuelPhase.Counting && now >= startsAt) Phase = DuelPhase.Playing;
        }

        /// <summary>The game is open on this phone.</summary>
        public void GetReady()
        {
            if (ready) return;
            ready = true;
            nextCall = now;
        }

        /// <summary>How far this player is. It travels with the next call.</summary>
        public void Tell(int newStep, int newMark)
        {
            if (done) return;
            step = Math.Max(0, newStep);
            mark = Math.Max(0, newMark);
        }

        /// <summary>This player has ended, and the other one must know it soon.</summary>
        public void Finish(int newMark)
        {
            if (done) return;
            mark = Math.Max(0, newMark);
            done = true;
            nextCall = now;
        }

        /// <summary>Adds something to the list as soon as the room takes it. One thing at a time.</summary>
        public void Say(string word)
        {
            Saying = word;
            sayingNow = false;
            nextCall = now;
        }

        /// <summary>It is not worth saying any more. If it is already on its way, the room decides.</summary>
        public void Unsay() => Saying = string.Empty;

        /// <summary>What has to be sent now, or null. After each one comes <see cref="Hear"/> or <see cref="Miss"/>.</summary>
        public DuelCall Next()
        {
            if (Phase == DuelPhase.Over || Phase == DuelPhase.Lost || now < nextCall) return null;
            nextCall = double.PositiveInfinity;
            DuelCall call = new DuelCall { key = key, room = Code };
            if (Phase == DuelPhase.Knocking && isHost)
            {
                call.action = "open";
                call.game = (int)Game.Game;
                call.variant = Game.Variant;
                call.seed = Game.Seed;
                call.edition = Game.Edition;
            }
            else if (Phase == DuelPhase.Knocking)
            {
                call.action = "join";
                call.editions = editions;
            }
            else
            {
                call.action = "tell";
                call.ready = ready;
                call.step = step;
                call.mark = Math.Min(mark, Challenge.Unfinished);
                call.done = told = done;
                call.heard = said.Count;
                call.say = Saying;
                sayingNow = Saying.Length > 0;
            }
            return call;
        }

        /// <summary>What is said on leaving, or null when there is nobody to say it to.</summary>
        public DuelCall Leave()
        {
            bool sits = Code.Length > 0 && Phase != DuelPhase.Knocking && Phase != DuelPhase.Lost && Phase != DuelPhase.Over;
            if (Phase != DuelPhase.Over) Phase = DuelPhase.Lost;
            return sits ? new DuelCall { action = "leave", key = key, room = Code } : null;
        }

        public void Hear(DuelAnswer answer)
        {
            if (Phase == DuelPhase.Over || Phase == DuelPhase.Lost) return;
            if (answer == null)
            {
                Miss();
                return;
            }
            if (!string.IsNullOrEmpty(answer.error))
            {
                // Too many calls or a server with a cold: it is asked again. Anything else will not change by insisting.
                if (answer.error == "slow-down" || answer.error == "unavailable") Miss();
                else Lose(answer.error);
                return;
            }
            Challenge game = new Challenge((DuelGame)answer.game, answer.variant, answer.seed, answer.edition);
            if (!game.IsSane || !ChallengeCode.IsRoom(answer.room) || Phase != DuelPhase.Knocking && !game.IsSameGame(Game))
            {
                Lose("room");
                return;
            }
            lastAnswer = now;
            failures = 0;
            Game = game;
            Code = answer.room;
            TheirStep = Math.Max(0, answer.step);
            TheirMark = Math.Max(0, Math.Min(answer.mark, Challenge.Unfinished));
            TheyAreDone = answer.done;
            TheyAreGone = answer.gone;
            TheyLeft = answer.left;
            Listen(answer);
            if (Phase == DuelPhase.Knocking) Phase = DuelPhase.Waiting;
            if (Phase == DuelPhase.Waiting && (answer.joined || !isHost)) Phase = DuelPhase.Meeting;
            // Whoever is only silent is still in the app from which the code was sent, and is waited for.
            if (Phase == DuelPhase.Meeting && TheyLeft)
            {
                Lose("gone");
                return;
            }
            if (Phase == DuelPhase.Meeting && answer.startsIn >= 0)
            {
                startsAt = now + answer.startsIn / 1000.0;
                Phase = DuelPhase.Counting;
            }
            // The other one may still come back from a tunnel, but nobody is left waiting for that after having finished.
            if (done && told && (TheyAreDone || TheyAreGone)) Phase = DuelPhase.Over;
            nextCall = now + (Phase == DuelPhase.Waiting ? WaitingPace : Phase == DuelPhase.Meeting ? MeetingPace
                : !IsListening ? PlayingPace : now - lastNews < Quiet ? ListeningPace : QuietPace);
            if (done && !told || Saying.Length > 0 && !sayingNow) nextCall = now;
            // The room had something to tell first. Now that it is known, it is said again.
            else if (Saying.Length > 0) nextCall = now + 0.2;
        }

        private void Listen(DuelAnswer answer)
        {
            if (answer.said == null || answer.said.Length == 0 || answer.from != said.Count) return;
            lastNews = now;
            foreach (string each in answer.said)
            {
                if (string.IsNullOrEmpty(each)) continue;
                said.Add(each);
                // Only one thing is said at a time, so whatever comes from this seat is that one.
                if (each[0] - '0' == Seat) Saying = string.Empty;
            }
        }

        /// <summary>There was no answer. It is asked again, each time a little later.</summary>
        public void Miss()
        {
            if (Phase == DuelPhase.Over || Phase == DuelPhase.Lost) return;
            failures++;
            // Once it is being played the connection can fail for as long as it wants: it only matters at the end.
            double patience = Phase == DuelPhase.Playing || Phase == DuelPhase.Counting ? done ? LongPatience : double.PositiveInfinity : Patience;
            if (now - lastAnswer > patience)
            {
                Lose("connection");
                return;
            }
            nextCall = now + Math.Min(MostApart, Math.Pow(1.7, failures));
        }

        private void Lose(string why)
        {
            Phase = DuelPhase.Lost;
            Problem = why switch
            {
                "room" => isHost ? "La sala se ha cerrado. Crea otra." : "No hay ninguna sala con ese código. Pide otro.",
                "full" => "En esa sala ya hay dos personas.",
                "version" => "Tienen versiones distintas de BERNEOX. Actualicen los dos la aplicación.",
                "gone" => "Tu rival se ha ido antes de empezar.",
                "long" => "Esta sala ya no puede con más. Crea otra para seguir jugando.",
                _ => "No hay conexión con el servidor. Prueba otra vez en un momento."
            };
        }
    }
}
