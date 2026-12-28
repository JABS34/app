using System.Linq;
using Berneox.Legal;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Berneox.Playtest
{
    public static partial class Program
    {
        /// <summary>The texts that everybody can read before going in, and later from the settings, without a connection.</summary>
        private static void Documents()
        {
            const string Entry = "Al entrar aceptas las condiciones y la privacidad";
            player.Wait(0.5f); player.Tap("Ground"); player.Wait(0.8f); Shoot("leg_0_entrada");
            player.Tap(Entry); player.Wait(0.6f); Shoot("leg_1_lista");
            Expect(LegalPage.IsOpen && LegalTexts.All.All(d => Player.Shows(d.Title)), "antes de entrar se pueden leer los cuatro documentos");
            foreach (LegalDocument document in LegalTexts.All)
            {
                player.Tap(document.Title); player.Wait(0.4f); Shoot("leg_2_" + document.Id);
                Expect(Player.Shows("Volver a los documentos") && Player.Reads("Quién hace BERNEOX") == (document.Id == "terminos"), "se lee " + document.Title);
                for (int i = 0; i < 3; i++) player.Slide("Scroll", 700f); player.Wait(0.3f); Shoot("leg_3_" + document.Id + "_final");
                Fingers.PressBack(); player.Wait(0.4f);
                Expect(LegalPage.IsOpen && Player.Shows("Privacidad"), "atrás vuelve a la lista");
            }
            Fingers.PressBack(); player.Wait(0.4f);
            Expect(!LegalPage.IsOpen && Player.Shows("Entrar como invitado"), "y otra vez atrás, a la entrada");

            player.Tap("Entrar como invitado"); player.Wait(1.5f); CollectGifts();
            player.Tap("Ajustes"); player.Wait(0.3f); player.Tap("Letra grande"); player.Tap("Tema oscuro"); player.Wait(0.5f);
            player.Slide("Scroll", -900f); player.Tap("Más opciones"); player.Wait(0.3f); player.Slide("Scroll", -600f); player.Wait(0.3f); Shoot("leg_4_ajustes");
            player.Tap("Condiciones, privacidad y devoluciones"); player.Wait(0.4f); player.Tap("Privacidad"); player.Wait(0.4f); Shoot("leg_5_letra_grande");
            player.Tap("Volver a los documentos"); player.Wait(0.4f); player.Tap("Cerrar documentos"); player.Wait(0.4f);
            Expect(!LegalPage.IsOpen && Player.Shows("Menos opciones"), "los botones hacen lo mismo que el gesto de atrás");
        }
    }
}
