using Berneox.Survival;
using UnityEngine;

/// <summary>
/// Somebody with a name: stands in a place, works, waves and speaks, or walks with the survivor and helps with a
/// blow now and then. Zombies do not look for them, and they never fall.
/// </summary>
public sealed class Villager : SurvivalInteractable
{
    private const float Reach = 2.6f, Fade = 0.2f;
    private const float WalkPace = 1.6f, JogPace = 4.4f, RunPace = 7f;
    // Metres from the survivor at which whoever follows stops, sets off, runs and gives up walking.
    private const float Stops = 2.2f, SetsOff = 3.6f, Runs = 9f, Lost = 24f, Behind = 11f;
    private const float Greets = 8f, LooksAt = 5.5f, Apart = 0.9f;
    private const float HitReach = 2.3f, HitEvery = 1.7f, HitLands = 0.3f, HitSeconds = 0.7f, HitDamage = 10f;
    private const float GhostAfter = 1.2f, ArrivesAt = 0.35f;
    private const float LookInterval = 0.2f;

    private PersonId who;
    private Animation player;
    private string gait;
    private bool follows, leaves, greeted;
    private int order;
    private Vector3 post;
    private float postTurn, pace, nextLook, nextHit, landsAt = -1f, gestureUntil, stuck;
    private bool moves;
    private PrototypeZombieEnemy foe;

    public PersonId Who => who;
    public bool IsFollowing => follows;
    public override string Verb => "Hablar";
    public override string Icon => "talk";
    public override string Label => StoryBook.NameOf(who);
    public override float LabelHeight => 2.05f;
    public override float InteractionRange => Reach;
    public override string GestureWith(ItemId? tool) => "Search";
    public override bool IsWanted => SurvivalSession.Current.Story != null && SurvivalSession.Current.Story.Run.Wants(who);
    public override Color? Glow => IsWanted ? BerneoxPalette.Lantern : (Color?)null;
    protected override bool CanGlow => true;

    public static string ModelOf(PersonId who) => "Survivor_" + who;

    public static Villager Bring(PersonId who, Transform parent, Vector3 place, float turn)
    {
        Villager person = new GameObject("Person " + who).AddComponent<Villager>();
        person.transform.SetParent(parent, false);
        person.who = who;
        person.transform.SetPositionAndRotation(ForestGround.Floor(place), Quaternion.Euler(0f, turn, 0f));
        person.post = person.transform.position;
        person.postTurn = turn;
        person.Dress();
        return person;
    }

    /// <summary>Those of the community are at home in a run without an end too, once the story has brought them.</summary>
    public static void Settle(Transform parent)
    {
        StoryRecords records = BerneoxStory.Load();
        foreach (StoryRole home in StoryBook.Homes)
        {
            if (!records.Knows(home.Who)) continue;
            StoryRole role = home;
            Vector3 place = StoryDirector.PostOf(role, out float turn);
            SurvivalWorld.Current.Later(place.x, place.z, () => Bring(role.Who, parent, place, turn));
        }
    }

    private void Dress()
    {
        if (!BerneoxModels.TrySpawnCharacter(ModelOf(who), transform, out _, out player)) return;
        player.cullingType = AnimationCullingType.BasedOnRenderers;
        foreach (AnimationState state in player)
        {
            bool once = state.name == "Hit" || state.name == "Wave" || state.name == "Talk";
            state.wrapMode = once ? WrapMode.Once : WrapMode.Loop;
            state.layer = once ? 1 : 0;
        }
        Play("Idle");
        // Nobody breathes at the same time as somebody else.
        if (player["Idle"] != null) player["Idle"].time = Random.value * 2f;
    }

    // ---- What they are told ---------------------------------------------------------------------------

    /// <param name="place">Between those who follow, so that they do not walk on top of each other.</param>
    public void Follow(int place)
    {
        follows = true;
        order = place;
    }

    public void Stay(Vector3 place, float turn)
    {
        follows = false;
        post = ForestGround.Floor(place);
        postTurn = turn;
    }

    /// <summary>Goes away as soon as nobody is looking.</summary>
    public void Leave()
    {
        leaves = true;
        follows = false;
        post = transform.position;
    }

    public override bool IsAvailable(SurvivalSession session)
    {
        if (leaves) return false;
        if (IsWanted) return true;
        return !follows && !session.Horde.HordeActive && (session.Story == null || session.Story.IsAtHome(who));
    }

    public override void Interact(SurvivalSession session)
    {
        Gesture("Talk", 2f);
        FaceTo(session.Player.transform.position - transform.position, 1f);
        if (session.Story != null && session.Story.Talk(who)) return;
        Favour favour = Favours.Of(who);
        if (favour == null) session.Say(new[] { new StoryLine(who, Favours.Greeting(who)) });
        else session.Ask(new FavourOffer(who.ToString(), StoryBook.NameOf(who), who, Favours.Greeting(who), favour));
    }

    // ---- What they do ---------------------------------------------------------------------------------

    private void Update()
    {
        SurvivalSession session = SurvivalSession.Current;
        if (Time.timeScale <= 0f || session == null || SurvivalWorld.Current == null) return;
        Vector3 toSurvivor = session.Player.transform.position - transform.position;
        toSurvivor.y = 0f;
        float distance = toSurvivor.magnitude;
        if (Time.time >= nextLook)
        {
            nextLook = Time.time + LookInterval;
            Decide(session, toSurvivor, distance);
        }
        if (landsAt >= 0f && Time.time >= landsAt) LandHit();
        bool still = Time.time < gestureUntil;
        if (moves && !still) Walk(session, toSurvivor, distance);
        else
        {
            pace = Mathf.MoveTowards(pace, 0f, 14f * Time.deltaTime);
            if (foe != null && still) FaceTo(foe.transform.position - transform.position, 12f);
            else if (distance < LooksAt) FaceTo(toSurvivor, 5f);
            else if (!follows) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, postTurn, 0f), 4f * Time.deltaTime);
        }
        Animate(distance);
    }

    private void Decide(SurvivalSession session, Vector3 toSurvivor, float distance)
    {
        bool seen = SceneryView.Sees(transform.position, 2f);
        if (leaves)
        {
            if (!seen || distance > 40f) Destroy(gameObject);
            return;
        }
        if (follows)
        {
            if (distance > Lost && !seen) ComeBack(session);
            moves = distance > SetsOff + order * 0.6f || moves && distance > Stops + order * 0.6f;
            if (Time.time >= nextHit) LookForFoe(session);
        }
        else
        {
            Vector3 home = post - transform.position;
            home.y = 0f;
            moves = home.magnitude > (moves ? ArrivesAt : 1.2f);
            // Nobody sees how they got there when there is no straight way.
            if (moves && !seen && !SceneryView.Sees(post, 2f)) { transform.position = post; moves = false; }
        }
        if (greeted || distance > Greets || follows || moves || !seen) return;
        greeted = true;
        Gesture("Wave", 1.25f);
    }

    /// <summary>Whoever was left behind appears again behind the survivor, where nobody is looking.</summary>
    private void ComeBack(SurvivalSession session)
    {
        Transform survivor = session.Player.transform;
        for (int i = 0; i < 8; i++)
        {
            Vector3 place = StoryDirector.Nearest(survivor.position - Quaternion.Euler(0f, Random.Range(-60f, 60f), 0f) * survivor.forward * Behind);
            if (SceneryView.Sees(place, 1.5f)) continue;
            transform.position = place;
            stuck = 0f;
            return;
        }
    }

    private void Walk(SurvivalSession session, Vector3 toSurvivor, float distance)
    {
        Vector3 at = transform.position, goal = follows ? toSurvivor : post - at;
        goal.y = 0f;
        WayMap ways = SurvivalWorld.Current.Ways;
        Vector3 way = goal.normalized;
        Vector3 to = at + goal;
        if (follows && !ways.IsOpen(at.x, at.z, to.x, to.z) && ways.TryDirection(at.x, at.z, out float x, out float z)) way = new Vector3(x, 0f, z);
        way = Spread(way);
        float wanted = !follows ? WalkPace : distance > Runs ? RunPace : session.Movement.MovementBlend < 0.1f && distance < SetsOff + 1.5f ? WalkPace : JogPace;
        pace = Mathf.MoveTowards(pace, wanted, 9f * Time.deltaTime);
        Vector3 next = at + way * pace * Time.deltaTime;
        // Along the wall when it cannot go through, and through it when it has been stuck for a while.
        bool ghost = stuck > GhostAfter || !ways.IsFree(at.x, at.z);
        if (!ghost && !ways.IsFree(next.x, next.z))
        {
            if (ways.IsFree(next.x, at.z)) next.z = at.z;
            else if (ways.IsFree(at.x, next.z)) next.x = at.x;
            else next = at;
        }
        float moved = new Vector2(next.x - at.x, next.z - at.z).magnitude;
        stuck = moved < pace * Time.deltaTime * 0.3f ? stuck + Time.deltaTime : Mathf.Max(0f, stuck - Time.deltaTime * (ghost ? 0.5f : 4f));
        float height = ForestGround.HeightAt(next.x, next.z);
        transform.position = new Vector3(next.x, Mathf.MoveTowards(at.y, height, (2f + pace) * Time.deltaTime), next.z);
        FaceTo(way, 9f);
    }

    /// <summary>Not on top of anybody else.</summary>
    private Vector3 Spread(Vector3 way)
    {
        for (int i = 0; i < All.Count; i++)
        {
            if (!(All[i] is Villager other) || other == this) continue;
            Vector3 away = transform.position - other.transform.position;
            away.y = 0f;
            float distance = away.magnitude;
            if (distance < Apart && distance > 0.01f) way += away / distance * (Apart - distance) * 1.6f;
        }
        return way.normalized;
    }

    private void LookForFoe(SurvivalSession session)
    {
        foe = null;
        float best = HitReach;
        foreach (PrototypeZombieEnemy zombie in session.Horde.ActiveZombies)
        {
            if (zombie.IsCalm || zombie.IsHidden || zombie.IsRising) continue;
            Vector3 offset = zombie.transform.position - transform.position;
            offset.y = 0f;
            float gap = offset.magnitude - zombie.BodyRadius;
            if (gap >= best) continue;
            best = gap;
            foe = zombie;
        }
        if (foe == null) return;
        nextHit = Time.time + HitEvery;
        landsAt = Time.time + HitLands;
        Gesture("Hit", HitSeconds);
    }

    private void LandHit()
    {
        landsAt = -1f;
        if (foe == null || foe.IsDefeated || (foe.transform.position - transform.position).magnitude > HitReach + 1.4f) return;
        foe.TakeDamage(HitDamage * RoundStrength.For(SurvivalSession.Current.Story != null ? SurvivalSession.Current.Story.Chapter.Strength : 1).Health, transform.position, 1.8f);
    }

    // ---- How it looks -----------------------------------------------------------------------------------

    private void FaceTo(Vector3 way, float speed)
    {
        way.y = 0f;
        if (way.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(way), Mathf.Clamp01(speed * Time.deltaTime));
    }

    private void Gesture(string clip, float seconds)
    {
        gestureUntil = Time.time + seconds;
        if (player == null || player[clip] == null) return;
        player[clip].time = 0f;
        player.CrossFade(clip, 0.12f);
    }

    private void Animate(float distance)
    {
        // At their post they are busy until somebody comes near.
        string next = pace > 2.6f ? "Jog" : pace > 0.25f ? "Walk" : !follows && !leaves && distance > LooksAt + 1f ? "Work" : "Idle";
        Play(next);
        if (player != null && player[next] != null) player[next].speed = next == "Jog" ? pace / JogPace : next == "Walk" ? Mathf.Clamp(pace / WalkPace, 0.6f, 1.6f) : 1f;
    }

    private void Play(string clip)
    {
        if (gait == clip || player == null || player[clip] == null) return;
        gait = clip;
        player.CrossFade(clip, Fade);
    }
}
