using System;
using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;

/// <summary>
/// A chapter of the story on the land: where it begins, who is in it, which zombies wait where, when the hordes
/// come and what has just been done. The rules of the chapter itself are in <see cref="StoryRun"/>.
/// </summary>
public sealed class StoryDirector : MonoBehaviour
{
    private const float LookInterval = 0.25f, WanderInterval = 2.4f, FirstWanderers = 17f;
    // How near a place has to be to have arrived.
    private const float Arrived = 1.5f, AtPoint = 4f;
    private const float InFront = 1.5f, BesideDoor = 1.9f, Shoulder = 1.05f;
    private const int RoomToSearch = 40;

    private readonly Dictionary<PersonId, Villager> people = new Dictionary<PersonId, Villager>();
    private readonly List<PrototypeZombieEnemy> guests = new List<PrototypeZombieEnemy>();
    private readonly List<Vector3> pins = new List<Vector3>();
    private SurvivalSession session;
    private SurvivalWorld world;
    private StoryRecords records;
    private bool goesOn;
    private float nextLook, nextWanderer;

    public StoryRun Run { get; private set; }
    public StoryChapter Chapter => Run.Chapter;
    /// <summary>Where the goal is: none, one or several places.</summary>
    public IReadOnlyList<Vector3> Pins => pins;
    /// <summary>The chapter is over.</summary>
    public bool HasEnded { get; private set; }

    /// <summary>There is something else to do.</summary>
    public event Action GoalChanged;
    /// <summary>The chapter is over and everything has been said. True the first time that it is finished.</summary>
    public event Action<bool> Ended;

    /// <summary>Called before the land is raised: it decides which one it is and where the survivor stands.</summary>
    public void Begin(SurvivalSession owner, StoryRun run, StoryRecords saved, bool kept)
    {
        session = owner;
        Run = run;
        records = saved;
        goesOn = kept;
        ItemStack[] pack = records.PackFor(Chapter, kept);
        session.Backpack.Fill(BerneoxStory.HasFallen(Chapter.Number - 1) ? StoryFalls.Restock(pack) : pack);
        StartSpot(out Vector3 place, out float turn);
        CharacterController body = session.Player.GetComponent<CharacterController>();
        body.enabled = false;
        session.Player.transform.SetPositionAndRotation(ForestGround.Floor(place, Shoulder), Quaternion.Euler(0f, turn, 0f));
        body.enabled = true;
        // What belongs to the camp stays in the land that has one.
        if (Zone.Current.HasCamp) return;
        foreach (SurvivalInteractable thing in FindObjectsByType<SurvivalInteractable>()) thing.gameObject.SetActive(false);
    }

    private void StartSpot(out Vector3 place, out float turn)
    {
        Zone zone = Zone.Current;
        string from = Chapter.StartAt(Run.GoalIndex);
        if (from == null)
        {
            place = new Vector3(zone.StartX, 0f, zone.StartZ);
            turn = zone.StartTurn;
            return;
        }
        place = Outside(from, out turn);
        // Looking at what comes next.
        string next = Run.Goal.Place;
        if (next == null || !TrySpot(next, out Spot goal)) return;
        Vector3 way = new Vector3(goal.X - place.x, 0f, goal.Z - place.z);
        if (way.sqrMagnitude > 1f) turn = Quaternion.LookRotation(way).eulerAngles.y;
    }

    private static bool TrySpot(string place, out Spot spot)
    {
        if (Zone.Current.Points.TryGetValue(place, out spot)) return true;
        Landmark found = Zone.Current.Find(place);
        if (found != null) spot = found.Spot;
        return found != null;
    }

    /// <summary>In front of the door of a place.</summary>
    private static Vector3 Outside(string place, out float turn)
    {
        TrySpot(place, out Spot spot);
        turn = spot.Turn;
        Landmark found = Zone.Current.Find(place);
        Vector3 center = new Vector3(spot.X, 0f, spot.Z);
        return found == null ? center : SurvivalWorld.Clamp(center + Quaternion.Euler(0f, spot.Turn, 0f) * Vector3.forward * (found.Radius + InFront));
    }

    private void Start()
    {
        world = SurvivalWorld.Current;
        Transform survivor = session.Player.transform;
        Vector3 free = Nearest(survivor.position);
        free.y = survivor.position.y;
        if ((free - survivor.position).sqrMagnitude > 0.05f) session.Movement.Teleport(ForestGround.Floor(free, Shoulder));
        session.Combat.RefreshEquipped();
        if (goesOn) session.Boons.Recall(records.boons);
        Run.GoalDone += OnGoalDone;
        session.Player.Defeated += OnDefeated;
        session.Horde.HordeCleared += OnHordeCleared;
        session.Horde.HordeStarted += OnHordeStarted;
        session.Horde.ZombieFell += OnZombieFell;
        // The bodies are read while the land is still covered.
        foreach (StoryRole role in Chapter.Roles)
        {
            string body = Villager.ModelOf(role.Who);
            world.Later(RoomToSearch, () => BerneoxModels.Has(body));
        }
        Arrange();
        for (int i = 0; i < Chapter.Wanderers; i++) session.Horde.Wander(Chapter.Strength, FirstWanderers);
        if (Run.GoalIndex == 0) session.Say(Chapter.Opening);
    }

    private void OnDestroy()
    {
        if (Run != null) Run.GoalDone -= OnGoalDone;
        if (session == null || session.Horde == null) return;
        session.Horde.HordeCleared -= OnHordeCleared;
        session.Horde.HordeStarted -= OnHordeStarted;
        session.Horde.ZombieFell -= OnZombieFell;
        if (session.Player != null) session.Player.Defeated -= OnDefeated;
    }

    private void OnDefeated() => BerneoxStory.Fell(Chapter.Number - 1);

    private void Update()
    {
        if (Time.timeScale <= 0f || HasEnded || Time.time < nextLook || !session.Player.IsAlive) return;
        nextLook = Time.time + LookInterval;
        StoryGoal goal = Run.Goal;
        if (goal.Kind == GoalKind.Reach && IsAt(goal.Place)) Run.Reached(goal.Place);
        else if (goal.Kind == GoalKind.Gather) Run.Holds(session.Backpack.GetAmount(goal.Item));
        else if (goal.Kind == GoalKind.Build) Run.Built(session.Shelter.PieceCount);
        if (HasEnded) return;
        RefreshPins();
        if (Time.time < nextWanderer) return;
        nextWanderer = Time.time + WanderInterval;
        bool horde = session.Horde.HordeActive;
        session.Horde.ForgetWanderers(horde);
        if (!horde && session.Horde.Wandering < Chapter.Wanderers) session.Horde.Wander(Chapter.Strength, Calm.Nearest);
    }

    private bool IsAt(string place)
    {
        if (!TrySpot(place, out Spot spot)) return false;
        Landmark found = Zone.Current.Find(place);
        Vector3 survivor = session.Player.transform.position;
        return spot.DistanceTo(survivor.x, survivor.z) < (found != null ? found.Radius + Arrived : AtPoint);
    }

    // ---- What the land tells ----------------------------------------------------------------------

    public bool WantsSearch(Landmark place) => !Run.IsFinished && Run.Goal.Kind == GoalKind.Search && Run.Goal.Place == place.Key;
    public void Search(Landmark place) => Run.Searched(place.Key);
    public bool Wants(Landmark place, string mark) => Run.Wants(place.Key, mark);
    public void Use(Landmark place, string mark) => Run.Used(place.Key, mark);

    /// <summary>Speaks with somebody when that is the goal.</summary>
    /// <returns>False when there is nothing of the story to say.</returns>
    public bool Talk(PersonId who)
    {
        if (!Run.Wants(who)) return false;
        bool found = Run.Goal.Kind == GoalKind.Rescue;
        if (found) session.Say(StoryBook.Found(who));
        if (!Run.Talked(who) && found) people[who].Follow(people.Count);
        return true;
    }

    /// <summary>That person lives here and has time for whoever comes.</summary>
    public bool IsAtHome(PersonId who)
    {
        foreach (StoryRole role in Chapter.RolesAt(Run.GoalIndex)) if (role.Who == who && !role.Follows && role.To == int.MaxValue) return true;
        return false;
    }

    private void OnHordeCleared(int round) => Run.Cleared();
    private void OnHordeStarted(int round) => session.Horde.ForgetWanderers(true);

    private void OnZombieFell(PrototypeZombieEnemy zombie)
    {
        guests.Remove(zombie);
        Run.Fell(zombie.Kind);
    }

    // ---- From one goal to the next ------------------------------------------------------------------

    private void OnGoalDone(StoryGoal done)
    {
        foreach (ItemCost gift in done.Gives) Give(gift);
        BerneoxSound.Play(Sfx.Discover, 0.8f);
        int index = Chapter.Number - 1;
        if (Run.IsFinished)
        {
            // Kept before anything is said: whoever closes the app now does not lose it.
            HasEnded = true;
            bool first = records.Finish(index, session.Backpack, session.Boons);
            BerneoxStory.Keep(records);
            session.Horde.Cycle.Hold();
            pins.Clear();
            GoalChanged?.Invoke();
            session.Say(done.Said, () => Ended?.Invoke(first));
            return;
        }
        if (done.IsKept)
        {
            records.Keep(index, Run.GoalIndex, session.Backpack, session.Boons);
            BerneoxStory.Keep(records);
        }
        session.Say(done.Said);
        Arrange();
    }

    /// <summary>What does not fit in the backpack stays at their feet: nothing of the story is lost.</summary>
    private void Give(ItemCost gift)
    {
        ItemDefinition item = ItemCatalog.Get(gift.Item);
        if (!session.Backpack.TryAdd(gift.Item, gift.Amount))
            session.LeaveOnGround(new ItemStack { Item = gift.Item, Amount = gift.Amount, Durability = item.IsWeapon ? item.Weapon.Durability : 0 });
        else session.ShowMessage("+" + gift.Amount + " " + item.Name.ToLowerInvariant(), gift.Item);
        if (item.IsWeapon && !item.Weapon.IsRanged && (!session.Combat.Equipped.HasValue || session.Combat.Stats.Damage < item.Weapon.Damage)) session.Combat.Equip(gift.Item);
    }

    private void Arrange()
    {
        StoryGoal goal = Run.Goal;
        HordeCycle clock = session.Horde.Cycle;
        if (!Run.HasHordes) clock.Hold();
        else if (clock.IsHeld) clock.LetGo(goal.Delay);
        PlacePeople();
        foreach (SearchSpot spot in world.Places.Searches) if (WantsSearch(spot.Place)) spot.Refill();
        foreach (Guests group in goal.Guests)
            for (int i = 0; i < group.Amount; i++) guests.Add(session.Horde.Station(group.Kind, Around(group.Place, guests.Count), Chapter.Strength));
        RefreshPins();
        GoalChanged?.Invoke();
    }

    private void PlacePeople()
    {
        var absent = new List<PersonId>(people.Keys);
        int followers = 0;
        foreach (StoryRole role in Chapter.RolesAt(Run.GoalIndex))
        {
            absent.Remove(role.Who);
            Vector3 place = role.Follows ? Nearest(session.Player.transform.position - session.Player.transform.forward * 1.8f + session.Player.transform.right * (followers - 0.5f)) : PostOf(role, out _);
            float turn = session.Player.transform.eulerAngles.y;
            if (!role.Follows) PostOf(role, out turn);
            if (!people.TryGetValue(role.Who, out Villager person) || person == null) people[role.Who] = person = Villager.Bring(role.Who, transform, place, turn);
            if (role.Follows) person.Follow(followers++);
            else person.Stay(place, turn);
        }
        foreach (PersonId who in absent)
        {
            if (people[who] != null) people[who].Leave();
            people.Remove(who);
        }
    }

    /// <summary>Where somebody stands: at a thing of the place, or beside its door.</summary>
    public static Vector3 PostOf(StoryRole role, out float turn)
    {
        ForestPlaces places = SurvivalWorld.Current.Places;
        if (role.Mark != null && places.TryFind(role.Place, role.Mark, out Vector3 post, out turn)) return post;
        TrySpot(role.Place, out Spot spot);
        turn = spot.Turn;
        if (Zone.Current.Find(role.Place) == null) return ForestGround.At(spot.X, spot.Z);
        Vector3 door = places.TryFind(role.Place, "search", out Vector3 corner, out _) ? corner : Outside(role.Place, out _);
        return Nearest(door + Quaternion.Euler(0f, spot.Turn, 0f) * new Vector3(BesideDoor, 0f, 0.8f));
    }

    /// <summary>A free place for one of those that wait: inside when there is an inside, and otherwise around.</summary>
    private Vector3 Around(string place, int turn)
    {
        TrySpot(place, out Spot spot);
        Landmark found = Zone.Current.Find(place);
        float radius = found != null ? found.Radius : AtPoint;
        Vector3 center = new Vector3(spot.X, 0f, spot.Z), survivor = session.Player.transform.position;
        Vector3 best = center + Quaternion.Euler(0f, spot.Turn, 0f) * Vector3.forward * radius;
        for (int attempt = 0; attempt < RoomToSearch; attempt++)
        {
            Vector3 point = center + Quaternion.Euler(0f, turn * 137f + attempt * 61f, 0f) * Vector3.forward * radius * Mathf.Lerp(0.2f, 1.1f, UnityEngine.Random.value);
            if (!SurvivalWorld.IsInside(point) || !world.Ways.IsFree(point.x, point.z) || (point - survivor).magnitude < 6f) continue;
            bool taken = false;
            foreach (PrototypeZombieEnemy guest in guests) taken |= (guest.transform.position - ForestGround.Floor(point, 1f)).sqrMagnitude < 1.4f;
            if (!taken) return point;
        }
        return Nearest(best);
    }

    /// <summary>The nearest place where somebody can stand.</summary>
    public static Vector3 Nearest(Vector3 point)
    {
        WayMap ways = SurvivalWorld.Current.Ways;
        for (float far = 0f; far < 9f; far += 0.5f)
            for (int angle = 0; angle < (far <= 0f ? 1 : 12); angle++)
            {
                Vector3 other = point + Quaternion.Euler(0f, angle * 30f, 0f) * Vector3.forward * far;
                if (SurvivalWorld.IsInside(other) && ways.IsFree(other.x, other.z)) return ForestGround.Floor(other);
            }
        return ForestGround.Floor(point);
    }

    // ---- Where to go ----------------------------------------------------------------------------------

    private void RefreshPins()
    {
        pins.Clear();
        StoryGoal goal = Run.Goal;
        if (goal == null) return;
        if (goal.Kind == GoalKind.Talk || goal.Kind == GoalKind.Rescue)
        {
            foreach (PersonId who in goal.People)
                if (Run.Wants(who) && people.TryGetValue(who, out Villager person) && person != null) pins.Add(person.transform.position);
            return;
        }
        if (goal.Kind == GoalKind.Samples)
        {
            foreach (PrototypeZombieEnemy guest in guests) if (StoryRun.IsStrange(guest.Kind)) pins.Add(ForestGround.Floor(guest.transform.position));
            return;
        }
        if (goal.Kind == GoalKind.Build) pins.Add(SurvivalWorld.YardCenter);
        if (goal.Place == null) return;
        string mark = goal.Kind == GoalKind.Use ? goal.Mark : goal.Kind == GoalKind.Search ? "search" : null;
        if (mark != null && world.Places.TryFind(goal.Place, mark, out Vector3 thing, out _)) pins.Add(thing);
        else if (TrySpot(goal.Place, out Spot spot)) pins.Add(ForestGround.At(spot.X, spot.Z));
    }
}
