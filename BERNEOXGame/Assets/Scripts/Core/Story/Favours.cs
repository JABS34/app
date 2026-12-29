using System.Collections.Generic;

namespace Berneox.Survival
{
    /// <summary>What somebody of the community, or something in a house, does for the survivor. Never for money.</summary>
    public sealed class Favour
    {
        public readonly string Verb, Detail;
        public readonly ItemCost[] Costs;
        public readonly ItemCost[] Gives;
        public readonly float Heals;
        /// <summary>It also leaves the weapon in the hand as new.</summary>
        public readonly bool Repairs;
        /// <summary>It can be asked for again after the next horde. Otherwise, as often as it can be paid for.</summary>
        public readonly bool OncePerHorde;

        public Favour(string verb, string detail, ItemCost[] costs, ItemCost[] gives, float heals = 0f, bool repairs = false, bool oncePerHorde = true)
        {
            Verb = verb;
            Detail = detail;
            Costs = costs;
            Gives = gives;
            Heals = heals;
            Repairs = repairs;
            OncePerHorde = oncePerHorde;
        }
    }

    public static class Favours
    {
        private static readonly ItemCost[] Nothing = new ItemCost[0];
        private static ItemCost[] Of(ItemId item, int amount) => new[] { new ItemCost(item, amount) };

        private static readonly Dictionary<PersonId, Favour> People = new Dictionary<PersonId, Favour>
        {
            { PersonId.Nora, new Favour("Reparar", "Deja como nueva el arma que llevas en la mano.", Of(ItemId.Scrap, 3), Nothing, repairs: true, oncePerHorde: false) },
            { PersonId.Bruno, new Favour("Pedir comida", "Guardó 3 raciones para ti.", Nothing, Of(ItemId.Food, 3)) },
            { PersonId.Tomas, new Favour("Pedir madera", "Cortó 8 tablas para tu refugio.", Nothing, Of(ItemId.Wood, 8)) },
            { PersonId.Lia, new Favour("Cambiar", "Da 10 flechas por 4 de piedra.", Of(ItemId.Stone, 4), Of(ItemId.Arrow, 10), oncePerHorde: false) },
            { PersonId.Salas, new Favour("Curar", "Te cura todas las heridas.", Nothing, Nothing, heals: 1000f) }
        };

        private static readonly Dictionary<string, Favour> Things = new Dictionary<string, Favour>
        {
            { "use_bed", new Favour("Descansar", "Recuperas la mitad de la vida.", Nothing, Nothing, heals: 50f) },
            { "use_stove", new Favour("Cocinar", "Un guiso caliente: 1 comida y 1 madera.", new[] { new ItemCost(ItemId.Food, 1), new ItemCost(ItemId.Wood, 1) }, Nothing, heals: 60f, oncePerHorde: false) },
            { "use_medicine", new Favour("Curarte", "Vendas limpias y desinfectante.", Nothing, Nothing, heals: 40f) },
            { "use_saw", new Favour("Aserrar", "Sacas 6 tablas de los troncos.", Nothing, Of(ItemId.Wood, 6)) }
        };

        /// <summary>What a person does for the survivor, or null for whoever only talks.</summary>
        public static Favour Of(PersonId who) => People.TryGetValue(who, out Favour favour) ? favour : null;

        /// <summary>What a thing of a house is good for, or null when it is only good for the story.</summary>
        public static Favour Of(string mark) => Things.TryGetValue(mark, out Favour favour) ? favour : null;

        /// <summary>How a thing that is used is called.</summary>
        public static string NameOf(string mark)
        {
            switch (mark)
            {
                case "use_bed": return "Cama";
                case "use_stove": return "Cocina";
                case "use_medicine": return "Botiquín";
                case "use_saw": return "Sierra";
                case "use_bench": return "Banco de trabajo";
                case "use_radio": return "Radio";
                case "use_generator": return "Generador";
                case "use_cure": return "La cura";
                case "use_bus": return "Bus";
                case "item_battery": return "Batería";
                case "item_food": return "Latas";
                case "item_medicine": return "Medicinas";
                default: return string.Empty;
            }
        }

        /// <summary>What they say when there is nothing else to talk about.</summary>
        public static string Greeting(PersonId who)
        {
            switch (who)
            {
                case PersonId.Nora: return "Si algo se rompe, tráemelo. Con chatarra lo dejo como nuevo.";
                case PersonId.Bruno: return "Hoy la huerta dio de sobra. Come, que así no se puede pelear.";
                case PersonId.Marta: return "Cada noche que pasa, esto se parece más a un hogar.";
                case PersonId.Tomas: return "Los muros aguantan si uno los cuida. ¿Necesitas madera?";
                case PersonId.Lia: return "Con buena piedra hago buenas flechas. ¿Cambiamos?";
                default: return "Déjame ver esas heridas. No te muevas.";
            }
        }
    }
}
