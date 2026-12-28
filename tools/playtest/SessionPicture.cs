using System.Linq;
using Berneox.Device;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Berneox.Playtest
{
    /// <summary>The three levels of detail: what each phone gets, how one that cannot keep up goes down, and the choice of the player.</summary>
    public static partial class Program
    {
        private static Vector4 Fine => Shader.Globals["_BerneoxFine"];

        private static bool Glows => Camera.main.TryGetComponent(out UniversalAdditionalCameraData extra) && extra.renderPostProcessing;

        private static void SwapPhone(int memory)
        {
            SystemInfo.systemMemorySize = memory;
            BerneoxPreferences.Picture = BerneoxPreferences.PictureLearned = null;
            FramePace.Refit();
            player.Wait(0.2f);
        }

        private static void Pictures()
        {
            Arrive();
            player.Tap("Ajustes"); player.Tap("Más opciones"); player.Wait(0.3f); Shoot("imagen_ajustes");
            Expect(Player.Reads("La mejor que va fluida aquí: " + PictureLevel.NameOf(PictureLook.Detail)), "los ajustes dicen qué imagen se está usando");
            player.Tap("Completa"); player.Wait(0.3f);
            Expect(PictureLook.Detail == PictureDetail.Full && QualitySettings.names[QualitySettings.GetQualityLevel()] == "Mobile Fine", "quien la quiere completa la tiene completa");
            FrameTimingManager.Drawing = 30;
            // A page that nobody touches is drawn half of the times, and then it is not measured.
            for (int i = 0; i < 6; i++) { player.Tap("Completa"); player.Wait(3f); }
            Expect(PictureLook.Detail == PictureDetail.Full && ScalableBufferManager.widthScaleFactor < 0.75f, "si no puede con ella, lo que cede es el tamaño y no lo que eligió");
            FrameTimingManager.Drawing = 6;
            player.Tap("Ligera"); player.Wait(0.3f); Shoot("imagen_ajustes_ligera");
            Expect(PictureLook.Detail == PictureDetail.Light && Fine.x == 0f && Fine.y == 0f && !Glows, "la ligera no gasta nada en detalles");
            player.Tap("Automática"); player.Wait(0.3f);
            Expect(!BerneoxPreferences.Picture.HasValue && ScalableBufferManager.widthScaleFactor == 1f, "y se puede volver a dejar que decida el teléfono");
            player.Tap("Juegos"); player.Wait(0.5f);
            Begin();
            SurvivalSession s = SurvivalSession.Current;
            HoldHorde(s, 900f);
            Vector3 pond = new Vector3(ForestPlan.PondX, 1.05f, ForestPlan.PondZ), shore = pond + new Vector3(-9.5f, 0f, -10f);
            void Stand(Vector3 at, float turn)
            {
                s.Movement.Teleport(at);
                s.Player.transform.rotation = Quaternion.Euler(0f, turn, 0f);
                Camera.main.GetComponent<PrototypeFollowCamera>().SetTarget(s.Player.transform);
                s.Player.Heal(100f);
                HoldHorde(s, 900f);
                player.Wait(1.4f);
            }
            foreach ((int memory, string name, PictureDetail detail) in new[] { (1900, "ligera", PictureDetail.Light), (3700, "media", PictureDetail.Medium), (7400, "completa", PictureDetail.Full) })
            {
                SwapPhone(memory);
                GoToHour(17.6f);
                Stand(shore, 45f); Shoot("imagen_laguna_" + name);
                bool full = detail == PictureDetail.Full;
                Expect(PictureLook.Detail == detail && Fine.x == (detail == PictureDetail.Light ? 0f : 1f) && Glows == full, "un teléfono de " + memory + " MB recibe la imagen " + name);
                Expect(Fine.z == (full ? 1f : 0f) && Object.FindObjectsByType<Camera>().Count(c => c.enabled) == (full ? 2 : 1), "la laguna solo refleja el bosque donde sobra fuerza");
                Stand(SurvivalWorld.YardCenter + new Vector3(3f, 1.05f, 9f), 200f); Shoot("imagen_campamento_" + name);
                Expect(Fine.z == 0f && Object.FindObjectsByType<Camera>().Count(c => c.enabled) == 1, "lejos del agua no se dibuja nada dos veces");
                GoToHour(22.5f);
                Stand(shore, 45f); Shoot("imagen_noche_" + name);
            }

            // The same phone, a day that it cannot keep up.
            FrameTimingManager.Drawing = 30;
            player.Wait(1.7f);
            Expect(PictureLook.Detail == PictureDetail.Full && ScalableBufferManager.widthScaleFactor < 1f, "un momento lento solo encoge un poco la imagen");
            player.Wait(1.6f);
            Expect(PictureLook.Detail == PictureDetail.Medium && ScalableBufferManager.widthScaleFactor == 1f && !Glows, "si sigue, se va lo que solo adorna y la imagen vuelve a estar entera");
            player.Wait(4f);
            Expect(PictureLook.Detail == PictureDetail.Light && Fine.x == 0f, "y si aún no basta, se queda con la ligera");
            FrameTimingManager.Drawing = 6;
            FramePace.Refit();
            Expect(PictureLook.Detail == PictureDetail.Light && BerneoxPreferences.PictureLearned == PictureDetail.Light, "la próxima vez empieza ya por la que puede");
        }
    }
}
