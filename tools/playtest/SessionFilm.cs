using System;
using System.Collections.Generic;
using System.Diagnostics;
using Berneox.Duels;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Networking;

namespace Berneox.Playtest
{
    /// <summary>The script of the film, tried without Unity: whether every part gets to its end, and how long it lasts.</summary>
    public static partial class Program
    {
        private sealed class FilmStage : BerneoxFilmStage
        {
            public int Notes;
            private string part;
            private float rolled;
            public float Total;
            public int Frames;
            private int shot;

            public override Vector2 Size => new Vector2(Screen.width, Screen.height);
            public override string Press(int finger, Vector2 at) => Fingers.Press(finger, at);
            public override void Move(int finger, Vector2 at) => Fingers.Move(finger, at);
            public override void Lift(int finger) => Fingers.Lift(finger);
            public override bool IsDown(int finger) => Fingers.IsDown(finger);
            public override Vector2 Middle(RectTransform control) => control.OnScreen.center;

            public override void Roll(string title, string line)
            {
                Cut();
                part = title + ": " + line;
                rolled = Time.unscaledTime;
                Frames = 0;
            }
            public override void Cut()
            {
                if (part == null) return;
                float lasted = Time.unscaledTime - rolled;
                Total += lasted;
                Log($"{lasted,5:0.0} s  {part}");
                part = null;
            }
            private bool isLying;
            /// <summary>A picture every two seconds of what is filmed. The scenes turn the phone too, some frames after they arrive.</summary>
            public void Look()
            {
                if (Screen.width > Screen.height != isLying) Turn(isLying);
                if (part != null && Frames++ % 60 == 20) Shoot($"video_{shot++:000}");
            }

            public override void Turn(bool lying)
            {
                isLying = lying;
                if (lying) Screen.Resize(2400, 1080, 100f); else Screen.Resize(1080, 2340, 90f);
            }
            public override void Send(DuelCall call, Action<DuelAnswer> answer)
            {
                (int _, string body) = UnityWebRequest.Post(JsonUtility.ToJson(call));
                answer(JsonUtility.FromJson<DuelAnswer>(body));
            }
            public override void Note(string text)
            {
                Log(text);
                if (text.StartsWith("parte") || text == "sala abierta" || text == "los dos tableros son iguales") return;
                Notes++;
                Shoot($"video_{shot++:000}_nota");
            }
        }

        private static void Film(int seed)
        {
            string parts = Environment.GetEnvironmentVariable("PARTES") ?? BerneoxFilmScript.Everything;
            using (Process rooms = OpenServer())
            {
                try
                {
                    FilmStage stage = new FilmStage();
                    BerneoxFilmScript script = new BerneoxFilmScript(stage);
                    BerneoxFilmPlayer player = new BerneoxFilmPlayer(script.Play(parts));
                    while (player.Step())
                    {
                        script.Beat(BerneoxFilmScript.Frame);
                        World.Tick(BerneoxFilmScript.Frame);
                        stage.Look();
                    }
                    Log($"en total, {stage.Total:0} segundos de video");
                    Expect(stage.Notes == 0, "el guion llega al final sin tropezar");
                }
                finally { rooms.StandardInput.Close(); }
            }
        }
    }
}
