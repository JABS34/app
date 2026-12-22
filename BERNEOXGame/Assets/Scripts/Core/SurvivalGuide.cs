namespace Berneox.Survival
{
    public readonly struct GuideStep
    {
        public readonly string Title;
        public readonly string Detail;

        public GuideStep(string title, string detail)
        {
            Title = title;
            Detail = detail;
        }
    }

    /// <summary>Chooses the one thing worth telling the player right now.</summary>
    public static class SurvivalGuide
    {
        public static GuideStep Next(SurvivalInventory backpack, HordeCycle cycle, int shelterPieces, bool isHurt)
        {
            if (cycle.Phase == HordePhase.Horde)
                return new GuideStep("Defiéndete de la horda", cycle.Remaining == 1 ? "Queda 1 zombi" : "Quedan " + cycle.Remaining + " zombis");

            if (isHurt && backpack.GetAmount(ItemId.Food) > 0)
                return new GuideStep("Recupera vida", "Toca la comida en la barra rápida");

            if (cycle.Round > 0)
                return shelterPieces == 0
                    ? new GuideStep("Levanta un refugio", "Entra en Construir y coloca paredes en el claro")
                    : new GuideStep("Prepárate para la ronda " + (cycle.Round + 1), "Repara, recolecta y mejora tu equipo");

            bool hasWeapon = backpack.HasUsableWeapon(ItemId.Bat) || backpack.HasUsableWeapon(ItemId.Axe)
                || backpack.HasUsableWeapon(ItemId.Hammer) || backpack.HasUsableWeapon(ItemId.Bow);
            if (hasWeapon)
                return shelterPieces == 0
                    ? new GuideStep("Levanta un refugio", "Entra en Construir y coloca paredes en el claro")
                    : new GuideStep("Todo listo", "Sigue recolectando hasta que llegue la horda");

            Recipe bat = RecipeBook.For(ItemId.Bat);
            if (backpack.Has(bat.Costs)) return new GuideStep("Fabrica un bate", "Abre la mochila y toca Fabricar");

            int wood = backpack.GetAmount(ItemId.Wood);
            int fiber = backpack.GetAmount(ItemId.Fiber);
            return wood < 6
                ? new GuideStep("Reúne madera: " + wood + " de 6", "Acércate a un árbol y mantén Talar")
                : new GuideStep("Reúne fibra: " + fiber + " de 2", "Búscala en los arbustos secos");
        }
    }
}
