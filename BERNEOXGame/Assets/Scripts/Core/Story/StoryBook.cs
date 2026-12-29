using System;
using System.Collections.Generic;

namespace Berneox.Survival
{
    /// <summary>
    /// The story of Zombie Survival, in six chapters: out of the dead city, through a refuge that was not safe, to
    /// the country, its community and the cure.
    /// </summary>
    public static class StoryBook
    {
        private const int Always = int.MaxValue;

        public static readonly IReadOnlyList<StoryChapter> Chapters = new[] { Darkness(), Refuge(), Country(), Valley(), Return(), Cure() };

        public static int Count => Chapters.Count;

        public static string NameOf(PersonId who)
        {
            switch (who)
            {
                case PersonId.Nora: return "Nora";
                case PersonId.Bruno: return "Bruno";
                case PersonId.Marta: return "Marta";
                case PersonId.Tomas: return "Tomás";
                case PersonId.Lia: return "Lía";
                default: return "Dra. Salas";
            }
        }

        /// <summary>Where each one lives once the community is home, by place and thing of that place.</summary>
        public static readonly IReadOnlyList<StoryRole> Homes = new[]
        {
            new StoryRole(PersonId.Marta, "hall", "person_hall", 0, Always), new StoryRole(PersonId.Nora, "workshop", "person_workshop", 0, Always),
            new StoryRole(PersonId.Bruno, "hall", "person_kitchen", 0, Always), new StoryRole(PersonId.Tomas, "garden", null, 0, Always),
            new StoryRole(PersonId.Lia, "stall", null, 0, Always), new StoryRole(PersonId.Salas, "clinic", "person_clinic", 0, Always)
        };

        /// <summary>What somebody says when they are found and come along.</summary>
        public static StoryLine[] Found(PersonId who)
        {
            switch (who)
            {
                case PersonId.Bruno: return new[] { Says(who, "¡Por un momento pensé que eras uno de ellos! Llevo dos noches aquí, comiendo harina."), Says(who, "Vamos, te sigo. Cocino mejor de lo que corro.") };
                case PersonId.Tomas: return new[] { Says(who, "La sierra los atrajo a todos. Trabé la puerta y esperé."), Says(who, "Tomás, carpintero. Si salimos de esta, te hago una casa.") };
                case PersonId.Lia: return new[] { Says(who, "¡No dispares! Soy de Valle Claro. Bajé por mineral y me taparon la salida."), Says(who, "Conozco el camino de vuelta. Tú pega, yo aviso.") };
                default: return new[] { Says(who, "¡Por fin alguien! Voy contigo.") };
            }
        }

        private static StoryLine Says(PersonId who, string text) => new StoryLine(who, text);
        private static StoryLine Thinks(string text) => new StoryLine(null, text);
        private static ItemStack Stack(ItemId item, int amount = 1) => new ItemStack { Item = item, Amount = amount, Durability = ItemCatalog.IsWeapon(item) ? ItemCatalog.Get(item).Weapon.Durability : 0 };

        private static StoryChapter Darkness() => new StoryChapter(1, "La ciudad apagada", "Despiertas sin nada en una ciudad a oscuras.", ZoneId.City)
        {
            Hour = 18.2f, Wanderers = 7, Strength = 1,
            Opening = new[]
            {
                Thinks("Tres días sin luz. La calle está en silencio, y eso es lo que más asusta."),
                Thinks("No puedo quedarme en casa. Primero necesito algo con que defenderme.")
            },
            Goals = new[]
            {
                new StoryGoal(GoalKind.Search, "Busca con qué defenderte", "Registra tu casa")
                {
                    Place = "home", Gives = new[] { new ItemCost(ItemId.Bat, 1), new ItemCost(ItemId.Food, 1) },
                    Said = new[] { Thinks("El bate del equipo. Nunca pensé que lo usaría para esto.") }
                },
                new StoryGoal(GoalKind.Use, "Prueba la radio", "Está en la mesa de tu casa")
                {
                    Place = "home", Mark = "use_radio", Verb = "Escuchar", IsKept = true,
                    Said = new[]
                    {
                        Says(PersonId.Salas, "Si alguien me oye: soy la doctora Salas, del hospital. El refugio San Martín sigue abierto."),
                        Says(PersonId.Salas, "Está detrás del supermercado. Lleven comida, no hagan ruido y no se acerquen a los que están quietos."),
                        Thinks("El refugio. Es lo mejor que tengo. Paso por el supermercado y sigo.")
                    }
                },
                new StoryGoal(GoalKind.Use, "Consigue comida", "Entra al supermercado")
                {
                    Place = "market", Mark = "item_food", Verb = "Tomar", Gives = new[] { new ItemCost(ItemId.Food, 3) }, IsKept = true,
                    Guests = new[] { new Guests("market", ZombieKind.Walker, 2), new Guests("market", ZombieKind.Fallen, 1) },
                    Said = new[] { Thinks("Tres latas. Con esto llego.") }
                },
                new StoryGoal(GoalKind.Reach, "Llega al refugio San Martín", "Sigue la marca del mapa")
                {
                    Place = "refuge", Guests = new[] { new Guests("refuge", ZombieKind.Runner, 1) },
                    Said = new[]
                    {
                        Thinks("La puerta está abierta y no hay nadie de guardia."),
                        Thinks("Algo no anda bien.")
                    }
                }
            }
        };

        private static StoryChapter Refuge() => new StoryChapter(2, "El refugio", "El lugar seguro ya no lo es. Hay que salir de la ciudad.", ZoneId.City)
        {
            Start = "refuge", Hour = 19.4f, Wanderers = 9, Strength = 2, RoundsBefore = 1,
            Pack = new[] { Stack(ItemId.Bat), Stack(ItemId.Food, 4) },
            Opening = new[] { Thinks("Adentro se oyen pasos, pero también alguien que golpea una tubería. Tres golpes, una pausa, tres golpes.") },
            Goals = new[]
            {
                new StoryGoal(GoalKind.Talk, "Busca a quien golpea", "Está dentro del refugio")
                {
                    Place = "refuge", People = new[] { PersonId.Nora }, IsKept = true,
                    Guests = new[] { new Guests("refuge", ZombieKind.Walker, 3), new Guests("refuge", ZombieKind.Fallen, 2), new Guests("refuge", ZombieKind.Crawler, 1) },
                    Said = new[]
                    {
                        Says(PersonId.Nora, "¡Por fin alguien! No entraron de afuera: ya estaban aquí, y nadie quiso decirlo."),
                        Says(PersonId.Nora, "Soy Nora, mecánica. En la terminal queda un bus que puedo arrancar, pero le faltan la batería y combustible."),
                        Says(PersonId.Nora, "La batería está en mi taller. Vamos juntos: yo te cubro la espalda.")
                    }
                },
                new StoryGoal(GoalKind.Use, "Consigue la batería", "En el taller mecánico")
                {
                    Place = "garage", Mark = "item_battery", Verb = "Tomar", IsKept = true,
                    Gives = new[] { new ItemCost(ItemId.Hammer, 1), new ItemCost(ItemId.Scrap, 4) },
                    Guests = new[] { new Guests("garage", ZombieKind.Armed, 1), new Guests("garage", ZombieKind.Walker, 2) },
                    Said = new[] { Says(PersonId.Nora, "Pesa, pero funciona. Llévate mi martillo, que pega más fuerte. Ahora, a la gasolinera.") }
                },
                new StoryGoal(GoalKind.Search, "Llena el bidón", "Registra la gasolinera")
                {
                    Place = "gas", IsKept = true, Gives = new[] { new ItemCost(ItemId.Fiber, 3) },
                    Guests = new[] { new Guests("gas", ZombieKind.Bloater, 1), new Guests("gas", ZombieKind.Runner, 1) },
                    Said = new[] { Says(PersonId.Nora, "Con eso alcanza para salir. La terminal queda al otro lado, pasando el hospital.") }
                },
                new StoryGoal(GoalKind.Reach, "Llega a la terminal", "El bus está junto al andén")
                {
                    Place = "station", Guests = new[] { new Guests("station", ZombieKind.Walker, 2), new Guests("station", ZombieKind.Runner, 1) },
                    Said = new[] { Says(PersonId.Nora, "Es ese. Dame un minuto para montar la batería. Va a hacer ruido y van a venir: ¡no dejes que se acerquen!") }
                },
                new StoryGoal(GoalKind.Endure, "Defiende el bus", "Aguanta mientras Nora trabaja")
                {
                    Place = "station", Delay = 6f, Said = new[] { Says(PersonId.Nora, "¡Arrancó! ¡Sube, sube!") }
                },
                new StoryGoal(GoalKind.Use, "Sube al bus", "Deja atrás la ciudad")
                {
                    Place = "station", Mark = "use_bus", Verb = "Subir",
                    Said = new[] { Thinks("Por la ventana, la ciudad se hace pequeña. Nadie habla en todo el camino.") }
                }
            },
            Roles = new[]
            {
                new StoryRole(PersonId.Nora, "refuge", "person_refuge", 0, 0), new StoryRole(PersonId.Nora, null, null, 1, 3), new StoryRole(PersonId.Nora, "station", "person_station", 4, 5)
            }
        };

        private static StoryChapter Country() => new StoryChapter(3, "El campo", "Sin combustible, en un campo donde también llegan de noche.", ZoneId.Countryside)
        {
            Start = "checkpoint", Hour = 7.5f, Wanderers = 5, Strength = 3, RoundsBefore = 1, HordesFrom = 3,
            Pack = new[] { Stack(ItemId.Bat), Stack(ItemId.Hammer), Stack(ItemId.Food, 4), Stack(ItemId.Scrap, 4), Stack(ItemId.Fiber, 3) },
            Opening = new[]
            {
                Says(PersonId.Nora, "Hasta aquí llegó el combustible. Mira: humo, detrás de esa loma. Puede ser una hoguera."),
                Thinks("Árboles, aire limpio y ningún zombi a la vista. Casi parece otro mundo.")
            },
            Goals = new[]
            {
                new StoryGoal(GoalKind.Reach, "Llega al humo", "Sigue el sendero hacia el norte")
                {
                    Place = "fire", IsKept = true,
                    Said = new[]
                    {
                        Says(PersonId.Nora, "Un campamento vacío, pero la brasa está caliente. Quien estaba aquí se fue con prisa."),
                        Says(PersonId.Nora, "Esta noche van a venir. Si reunimos madera, levantamos unas paredes. Toma, encontré un hacha.")
                    },
                    Gives = new[] { new ItemCost(ItemId.Axe, 1) }
                },
                new StoryGoal(GoalKind.Gather, "Reúne madera", "Tala árboles con el hacha") { Item = ItemId.Wood, Amount = 12 },
                new StoryGoal(GoalKind.Build, "Levanta un refugio", "Entra en Construir y coloca 3 piezas en el claro")
                {
                    Amount = 3, Said = new[] { Says(PersonId.Nora, "No es un palacio, pero aguanta. Ya se oyen. Quédate cerca del fuego, que cura.") }
                },
                new StoryGoal(GoalKind.Endure, "Aguanta la noche", "Supera 2 hordas") { Amount = 2, Delay = 20f, IsKept = true, Place = "fire", Said = new[] { Says(PersonId.Nora, "¿Oyes eso? Es la radio del bus. Hay una señal, pero muy débil. Desde la antena del norte se escucharía bien.") } },
                new StoryGoal(GoalKind.Use, "Responde a la señal", "Usa la radio de la antena, en la loma del norte")
                {
                    Place = "antenna", Mark = "use_radio", Verb = "Hablar", Guests = new[] { new Guests("antenna", ZombieKind.Walker, 2), new Guests("antenna", ZombieKind.Armed, 1) },
                    Said = new[]
                    {
                        Says(PersonId.Marta, "Aquí Marta, desde Valle Claro. Somos una comunidad: tenemos muros, huerta y agua."),
                        Says(PersonId.Marta, "Sigan el camino del lago hacia el noreste. Las puertas estarán abiertas. Eso sí: aquí todos ayudan."),
                        Says(PersonId.Nora, "Una comunidad. Gente de verdad. ¡Vamos!")
                    }
                }
            },
            Roles = new[] { new StoryRole(PersonId.Nora, null, null, 0, 0), new StoryRole(PersonId.Nora, "fire", null, 1, 3), new StoryRole(PersonId.Nora, null, null, 4, 4) }
        };

        private static StoryChapter Valley() => new StoryChapter(4, "Valle Claro", "Una comunidad que resiste y tres personas que no han vuelto.", ZoneId.Countryside)
        {
            Start = "antenna", Hour = 9f, Wanderers = 7, Strength = 4, RoundsBefore = 2,
            Pack = new[] { Stack(ItemId.Axe), Stack(ItemId.Hammer), Stack(ItemId.Food, 5), Stack(ItemId.Wood, 8), Stack(ItemId.Fiber, 4), Stack(ItemId.Scrap, 5) },
            Opening = new[] { Says(PersonId.Nora, "Desde aquí se ven los muros. Bajemos por el camino del lago.") },
            Goals = new[]
            {
                new StoryGoal(GoalKind.Talk, "Preséntate a Marta", "Está frente a la casa comunal")
                {
                    Place = "hall", People = new[] { PersonId.Marta }, IsKept = true,
                    Said = new[]
                    {
                        Says(PersonId.Marta, "Bienvenidos a Valle Claro. Hay sopa caliente y camas, pero antes tengo que pedirte algo."),
                        Says(PersonId.Marta, "Tres de los nuestros salieron por provisiones y no han vuelto: Bruno fue al molino, Tomás al aserradero y Lía a la mina."),
                        Says(PersonId.Marta, "Toma este arco. Tráelos a casa y esta también será la tuya.")
                    },
                    Gives = new[] { new ItemCost(ItemId.Bow, 1), new ItemCost(ItemId.Arrow, 12) }
                },
                new StoryGoal(GoalKind.Rescue, "Encuentra a los tres", "Molino, aserradero y mina, en el orden que quieras")
                {
                    People = new[] { PersonId.Bruno, PersonId.Tomas, PersonId.Lia }, Amount = 3, IsKept = true,
                    Guests = new[]
                    {
                        new Guests("windmill", ZombieKind.Walker, 2), new Guests("windmill", ZombieKind.Screamer, 1), new Guests("sawmill", ZombieKind.Armed, 2), new Guests("sawmill", ZombieKind.Runner, 1),
                        new Guests("mine", ZombieKind.Fallen, 2), new Guests("mine", ZombieKind.Leaper, 1)
                    }
                },
                new StoryGoal(GoalKind.Reach, "Llévalos a casa", "Vuelve con los tres a Valle Claro")
                {
                    Place = "hall", Said = new[]
                    {
                        Says(PersonId.Marta, "¡Los tres! No sé cómo agradecerte."),
                        Says(PersonId.Bruno, "Nos siguieron por el camino. ¡Son muchos! ¡Cierren las puertas!")
                    }
                },
                new StoryGoal(GoalKind.Endure, "Defiende Valle Claro", "No dejes que pasen de los muros") { Place = "hall", Delay = 15f, IsKept = true, Amount = 1 },
                new StoryGoal(GoalKind.Talk, "Habla con Marta", "Frente a la casa comunal")
                {
                    Place = "hall", People = new[] { PersonId.Marta }, Gives = new[] { new ItemCost(ItemId.Food, 4), new ItemCost(ItemId.Arrow, 10) },
                    Said = new[]
                    {
                        Says(PersonId.Marta, "Hoy nadie se quedó afuera, y fue gracias a ti."),
                        Says(PersonId.Marta, "Hay algo más. La doctora Salas estaba cerca de una cura cuando cayó la ciudad. Sigue en el hospital, sola."),
                        Says(PersonId.Nora, "El bus ya tiene combustible. Si vas por la doctora, yo conduzco.")
                    }
                }
            },
            Roles = new[]
            {
                new StoryRole(PersonId.Nora, null, null, 0, 0), new StoryRole(PersonId.Nora, "workshop", "person_workshop", 1, Always), new StoryRole(PersonId.Marta, "hall", "person_hall", 0, Always),
                new StoryRole(PersonId.Bruno, "windmill", null, 0, 1), new StoryRole(PersonId.Tomas, "sawmill", "person_sawmill", 0, 1), new StoryRole(PersonId.Lia, "mine", null, 0, 1),
                new StoryRole(PersonId.Bruno, null, null, 2, 2), new StoryRole(PersonId.Tomas, null, null, 2, 2), new StoryRole(PersonId.Lia, null, null, 2, 2),
                new StoryRole(PersonId.Bruno, "hall", "person_kitchen", 3, Always), new StoryRole(PersonId.Tomas, "garden", null, 3, Always), new StoryRole(PersonId.Lia, "stall", null, 3, Always)
            }
        };

        private static StoryChapter Return() => new StoryChapter(5, "Volver a la ciudad", "La doctora Salas sigue en el hospital, y no está sola.", ZoneId.City)
        {
            Start = "station", Hour = 20.5f, Wanderers = 11, Strength = 5, RoundsBefore = 3,
            Pack = new[] { Stack(ItemId.Hammer), Stack(ItemId.Axe), Stack(ItemId.Bow), Stack(ItemId.Arrow, 22), Stack(ItemId.Food, 6), Stack(ItemId.Fiber, 5), Stack(ItemId.Scrap, 6) },
            Opening = new[]
            {
                Says(PersonId.Nora, "Dejo el motor en marcha, pero no por mucho tiempo. El hospital está bajando por esta calle."),
                Thinks("Hay más que antes. Muchos más.")
            },
            Goals = new[]
            {
                new StoryGoal(GoalKind.Use, "Recoge las medicinas", "En el depósito del hospital")
                {
                    Place = "hospital", Mark = "item_medicine", Verb = "Tomar", IsKept = true,
                    Guests = new[] { new Guests("hospital", ZombieKind.Walker, 3), new Guests("hospital", ZombieKind.Fallen, 2), new Guests("hospital", ZombieKind.Screamer, 1) },
                    Said = new[] { Thinks("Antibióticos, vendas, jeringas. Alguien las dejó listas en una caja. La doctora tiene que estar cerca.") }
                },
                new StoryGoal(GoalKind.Talk, "Encuentra a la Dra. Salas", "Está dentro del hospital")
                {
                    Place = "hospital", People = new[] { PersonId.Salas }, IsKept = true,
                    Said = new[]
                    {
                        Says(PersonId.Salas, "Llevo días hablándole a una radio sin saber si alguien me oía. Gracias por contestar."),
                        Says(PersonId.Salas, "La cura existe, pero necesito el laboratorio de campaña del oeste, y muestras de los que han cambiado más."),
                        Says(PersonId.Salas, "Han oído las voces. Hay que correr. ¡Voy detrás de ti!")
                    }
                },
                new StoryGoal(GoalKind.Endure, "Abre paso", "Supera la horda y protege a la doctora") { Place = "hospital", Delay = 5f, Amount = 1, IsKept = true, Said = new[] { Says(PersonId.Salas, "Ahora, antes de que lleguen más. ¡Al bus!") } },
                new StoryGoal(GoalKind.Use, "Vuelve al bus", "Nora espera en la terminal")
                {
                    Place = "station", Mark = "use_bus", Verb = "Subir", Guests = new[] { new Guests("station", ZombieKind.Leaper, 1), new Guests("station", ZombieKind.Runner, 2) },
                    Said = new[]
                    {
                        Says(PersonId.Nora, "¡Agárrense!"),
                        Says(PersonId.Salas, "Mira la ciudad. Algún día vamos a volver a encender esas luces.")
                    }
                }
            },
            Roles = new[] { new StoryRole(PersonId.Nora, "station", "person_station", 0, Always), new StoryRole(PersonId.Salas, "hospital", "person_hospital", 0, 1), new StoryRole(PersonId.Salas, null, null, 2, 3) }
        };

        private static StoryChapter Cure() => new StoryChapter(6, "La cura", "Tres muestras, un laboratorio y una última noche.", ZoneId.Countryside)
        {
            Start = "hall", Hour = 15f, Wanderers = 9, Strength = 6, RoundsBefore = 3,
            Pack = new[] { Stack(ItemId.Hammer), Stack(ItemId.Axe), Stack(ItemId.Bow), Stack(ItemId.Arrow, 26), Stack(ItemId.Food, 8), Stack(ItemId.Wood, 12), Stack(ItemId.Fiber, 6), Stack(ItemId.Scrap, 8) },
            Opening = new[] { Says(PersonId.Marta, "La doctora ya está en el laboratorio, en el oeste. Todo Valle Claro está contigo. Ve.") },
            Goals = new[]
            {
                new StoryGoal(GoalKind.Talk, "Ve al laboratorio", "La Dra. Salas te espera en el oeste")
                {
                    Place = "lab", People = new[] { PersonId.Salas }, IsKept = true,
                    Said = new[]
                    {
                        Says(PersonId.Salas, "Todo está aquí, menos lo más difícil: tres muestras de los que han cambiado más."),
                        Says(PersonId.Salas, "Hay uno en el cementerio, otro en el campamento perdido y otro en la cantera. No los subestimes.")
                    }
                },
                new StoryGoal(GoalKind.Samples, "Consigue 3 muestras", "Derrota a los zombis extraños del oeste")
                {
                    Amount = 3, IsKept = true,
                    Guests = new[]
                    {
                        new Guests("graveyard", ZombieKind.Burrower, 1), new Guests("graveyard", ZombieKind.Fallen, 2), new Guests("camp", ZombieKind.Leaper, 1), new Guests("camp", ZombieKind.Runner, 2),
                        new Guests("quarry", ZombieKind.Spitter, 1), new Guests("quarry", ZombieKind.Shielded, 1)
                    },
                    Said = new[] { Thinks("Tres muestras. Hay que volver con la doctora antes de que oscurezca.") }
                },
                new StoryGoal(GoalKind.Use, "Enciende el generador", "Está junto al laboratorio")
                {
                    Place = "lab", Mark = "use_generator", Verb = "Encender", IsKept = true,
                    Said = new[]
                    {
                        Says(PersonId.Salas, "¡Hay luz! La mezcla necesita tiempo, y ese motor se oye en todo el valle."),
                        Says(PersonId.Salas, "Vienen todos. Hasta el guardián del bosque. Solo te pido que aguantes.")
                    }
                },
                new StoryGoal(GoalKind.Endure, "Protege el laboratorio", "Supera la horda mientras la doctora trabaja")
                {
                    Place = "lab", Delay = 12f, Amount = 1, IsKept = true,
                    Said = new[] { Says(PersonId.Salas, "¡Falta poco! Lo que viene ahora es enorme: pega cuando se canse y sal de su círculo.") }
                },
                new StoryGoal(GoalKind.Endure, "Derrota al Coloso", "Viene con la última horda") { Place = "lab", Delay = 20f, Amount = 1, IsKept = true },
                new StoryGoal(GoalKind.Use, "Toma la cura", "Sobre la mesa del laboratorio")
                {
                    Place = "lab", Mark = "use_cure", Verb = "Tomar",
                    Said = new[]
                    {
                        Says(PersonId.Salas, "Funciona. Míralo: el color cambia. Funciona de verdad."),
                        Says(PersonId.Salas, "Habrá que hacer miles, y llevarlas a cada ciudad. Va a tomar años. Pero hoy, por primera vez, vamos ganando."),
                        Says(PersonId.Marta, "Aquí Valle Claro. Los oímos por la radio. Hoy encendemos todas las luces. Vuelvan a casa."),
                        Thinks("Salí de casa sin nada. Y mira todo lo que hay ahora.")
                    }
                }
            },
            Roles = new[]
            {
                new StoryRole(PersonId.Salas, "lab", "person_lab", 0, Always), new StoryRole(PersonId.Marta, "hall", "person_hall", 0, Always), new StoryRole(PersonId.Nora, "workshop", "person_workshop", 0, Always),
                new StoryRole(PersonId.Bruno, "hall", "person_kitchen", 0, Always), new StoryRole(PersonId.Tomas, "garden", null, 0, Always), new StoryRole(PersonId.Lia, "stall", null, 0, Always)
            }
        };
    }
}
