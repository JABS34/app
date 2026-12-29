using System;
using System.Collections.Generic;

namespace Berneox.Survival
{
    public enum GoalKind
    {
        /// <summary>To arrive at a place.</summary>
        Reach,
        /// <summary>To search the corner of a place that hides something.</summary>
        Search,
        /// <summary>To use or to take something that stands in a place.</summary>
        Use,
        /// <summary>To speak with somebody.</summary>
        Talk,
        /// <summary>To speak with several people, in any order. They come along.</summary>
        Rescue,
        /// <summary>To have an amount of something in the backpack.</summary>
        Gather,
        /// <summary>To raise pieces of the shelter.</summary>
        Build,
        /// <summary>To get through hordes, one after another.</summary>
        Endure,
        /// <summary>To defeat zombies of the strange kinds.</summary>
        Samples
    }

    /// <summary>Everybody with a name.</summary>
    public enum PersonId { Nora, Bruno, Marta, Tomas, Lia, Salas }

    /// <summary>What somebody says. Without a person it is what the survivor sees or thinks.</summary>
    public readonly struct StoryLine
    {
        public readonly PersonId? Who;
        public readonly string Text;

        public StoryLine(PersonId? who, string text)
        {
            Who = who;
            Text = text;
        }
    }

    /// <summary>Zombies that are waiting in a place when a goal begins.</summary>
    public readonly struct Guests
    {
        public readonly string Place;
        public readonly ZombieKind Kind;
        public readonly int Amount;

        public Guests(string place, ZombieKind kind, int amount)
        {
            Place = place;
            Kind = kind;
            Amount = amount;
        }
    }

    /// <summary>One thing to do. A chapter is a list of them, one at a time.</summary>
    public sealed class StoryGoal
    {
        public readonly GoalKind Kind;
        /// <summary>What to do, and how or where, as they are read during the run.</summary>
        public readonly string Title, Detail;
        /// <summary>Where, by the key of the place. Null when it can be done anywhere.</summary>
        public string Place;
        /// <summary>The thing of that place that is used.</summary>
        public string Mark;
        /// <summary>The word on the button for it.</summary>
        public string Verb = "Usar";
        public PersonId[] People = Array.Empty<PersonId>();
        public ItemId Item;
        public int Amount = 1;
        /// <summary>What goes to the backpack when it is done.</summary>
        public ItemCost[] Gives = Array.Empty<ItemCost>();
        /// <summary>What is read when it is done.</summary>
        public StoryLine[] Said = Array.Empty<StoryLine>();
        public Guests[] Guests = Array.Empty<Guests>();
        /// <summary>Seconds until the first horde of an <see cref="GoalKind.Endure"/>.</summary>
        public float Delay = 8f;
        /// <summary>Whoever falls later comes back to the end of this goal.</summary>
        public bool IsKept;

        public StoryGoal(GoalKind kind, string title, string detail)
        {
            Kind = kind;
            Title = title;
            Detail = detail;
        }
    }

    /// <summary>Where somebody is while the goals from one to another last, both included.</summary>
    public sealed class StoryRole
    {
        public readonly PersonId Who;
        /// <summary>Null for whoever walks with the survivor.</summary>
        public readonly string Place, Mark;
        public readonly int From, To;
        public bool Follows => Place == null;

        public StoryRole(PersonId who, string place, string mark, int from, int to)
        {
            Who = who;
            Place = place;
            Mark = mark;
            From = from;
            To = to;
        }
    }

    public sealed class StoryChapter
    {
        public readonly int Number;
        public readonly string Title, Summary;
        public readonly ZoneId Zone;
        /// <summary>The place where it begins. Null for the start of the land.</summary>
        public string Start;
        /// <summary>The hour of the day when it begins.</summary>
        public float Hour = 17f;
        /// <summary>Zombies that wander around meanwhile, and how strong they are, as a round.</summary>
        public int Wanderers = 6, Strength = 1;
        /// <summary>The round before the first horde of the chapter.</summary>
        public int RoundsBefore;
        /// <summary>The hordes never stop from the goal with this index on. Otherwise they only come when a goal calls them.</summary>
        public int HordesFrom = int.MaxValue;
        public StoryLine[] Opening = Array.Empty<StoryLine>();
        public StoryGoal[] Goals = Array.Empty<StoryGoal>();
        public StoryRole[] Roles = Array.Empty<StoryRole>();
        /// <summary>What whoever comes from the list of chapters, without a backpack of their own, begins with.</summary>
        public ItemStack[] Pack = Array.Empty<ItemStack>();

        public StoryChapter(int number, string title, string summary, ZoneId zone)
        {
            Number = number;
            Title = title;
            Summary = summary;
            Zone = zone;
        }

        /// <summary>The place where whoever begins with that goal stands: where the one before ended.</summary>
        public string StartAt(int goal)
        {
            for (int i = goal - 1; i >= 0; i--) if (Goals[i].Place != null) return Goals[i].Place;
            return Start;
        }

        /// <summary>The hour when that goal begins: time goes on between one and the next.</summary>
        public float HourAt(int goal) => Hour + goal * 0.5f;

        /// <summary>Who takes part while that goal lasts.</summary>
        public IEnumerable<StoryRole> RolesAt(int goal)
        {
            foreach (StoryRole role in Roles) if (goal >= role.From && goal <= role.To) yield return role;
        }
    }
}
