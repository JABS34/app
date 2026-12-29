using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;

/// <summary>
/// The boons at work: embers that fly to the lantern, bolts, fire, fireflies, waves, frost, seeds and a
/// magnet. Everything is kept in arrays of a fixed size and drawn with the particles of the forest.
/// </summary>
public sealed class SurvivorBoons : MonoBehaviour
{
    private const int EmberLimit = 48, FlameLimit = 24, PullLimit = 8;
    private const float EmberRest = 0.34f, EmberSpeed = 7f, EmberHurry = 26f, EmberReach = 0.55f;
    private const float JumpReach = 6f, StormHeight = 9f;
    private const float FlameRadius = 0.95f, FlameStep = 0.85f, FlameInterval = 0.4f, LickInterval = 0.07f;
    private const float FireflyRadius = 2f, FireflyTurn = 170f, FireflyReach = 0.5f, FireflyInterval = 0.55f, FireflyFlame = 0.5f;
    private const float FrostSeconds = 2.2f;
    private const float WaveInterval = 0.45f;
    private const float BarkReach = 2.4f;
    private const float SeedDelay = 0.16f;
    private const float LastBreathRadius = 6f;
    /// <summary>What lies under the feet is picked up without any boon.</summary>
    private const float StepReach = 1f;
    private const float PullInterval = 0.12f, PullSpeed = 5f, PullHurry = 24f;
    private static readonly Color Bolt = BerneoxPalette.Hex(0xA9D8FF), Frozen = BerneoxPalette.Hex(0x86C9FF);
    private static readonly ItemId[] Finds = { ItemId.Scrap, ItemId.Wood, ItemId.Stone, ItemId.Fiber, ItemId.Food };

    private readonly Ember[] embers = new Ember[EmberLimit];
    private readonly Flame[] flames = new Flame[FlameLimit];
    private readonly List<Seed> seeds = new List<Seed>(16);
    private readonly List<Pulled> pulled = new List<Pulled>(PullLimit);
    private readonly List<PrototypeZombieEnemy> struck = new List<PrototypeZombieEnemy>(8);
    private SurvivalSession session;
    private BoonSet boons;
    private PrototypeZombieEnemy lastHit;
    private bool isWorking;
    private int emberCount, nextFlame, blows, fallen;
    private float nextBite, nextLick, nextSting, nextWave, nextPull, nextFireflyFlame, turned;
    private Vector3 lastFlame;
    private SurvivorFox fox;

    private void Awake()
    {
        session = SurvivalSession.Current;
        boons = session.Boons;
        boons.Learned += OnLearned;
        session.Horde.ZombieFell += OnZombieFell;
        session.Horde.ZombieHit += OnZombieHit;
        session.Combat.HitConfirmed += OnBlowLanded;
        session.Player.Damaged += OnDamaged;
        session.Player.Resisted += OnResisted;
        session.Harvested += OnHarvested;
    }

    private void Start() => SurvivalWorld.Current.Places.PlaceFound += OnPlaceFound;

    private void OnDestroy()
    {
        if (session == null) return;
        boons.Learned -= OnLearned;
        session.Harvested -= OnHarvested;
        if (session.Horde != null)
        {
            session.Horde.ZombieFell -= OnZombieFell;
            session.Horde.ZombieHit -= OnZombieHit;
        }
        if (session.Combat != null) session.Combat.HitConfirmed -= OnBlowLanded;
        if (session.Player != null)
        {
            session.Player.Damaged -= OnDamaged;
            session.Player.Resisted -= OnResisted;
        }
        if (SurvivalWorld.Current != null && SurvivalWorld.Current.Places != null) SurvivalWorld.Current.Places.PlaceFound -= OnPlaceFound;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;
        float time = Time.time;
        SurvivalParticles air = SurvivalParticles.Current;
        MoveEmbers(air);
        BurstSeeds(air, time);
        if (!session.Player.IsAlive) return;
        LeaveTrail(time);
        Burn(air, time);
        TurnFireflies(air, time);
        ShowFrost(air);
        Pull(time);
    }

    // ---- Embers ---------------------------------------------------------------------------------

    private void OnHarvested(Vector3 place) => Release(place + Vector3.up * 0.6f, BoonSet.EmbersOfWork);
    private void OnPlaceFound(Landmark place) => Release(transform.position + transform.forward * 1.5f, BoonSet.EmbersOfPlace);

    private void Release(Vector3 from, int amount)
    {
        for (int i = 0; i < amount; i++)
        {
            // With the air full of them, the rest go straight to the lantern.
            if (emberCount >= EmberLimit) { boons.AddEmbers(amount - i); return; }
            Vector2 way = Random.insideUnitCircle * 2.6f;
            embers[emberCount++] = new Ember { Place = from + Random.insideUnitSphere * 0.2f, Speed = new Vector3(way.x, Random.Range(2.4f, 4.2f), way.y), Age = -Random.value * 0.12f };
        }
    }

    private void MoveEmbers(SurvivalParticles air)
    {
        float step = Time.deltaTime;
        Vector3 lantern = transform.position + Vector3.up * 0.1f;
        int arrived = 0;
        for (int i = emberCount - 1; i >= 0; i--)
        {
            ref Ember ember = ref embers[i];
            ember.Age += step;
            if (ember.Age < EmberRest)
            {
                ember.Speed += Vector3.down * (9f * step);
                ember.Place += ember.Speed * step;
                ember.Place.y = Mathf.Max(ember.Place.y, ForestGround.HeightAt(ember.Place.x, ember.Place.z) + 0.12f);
            }
            else
            {
                Vector3 way = lantern - ember.Place;
                float reach = (EmberSpeed + (ember.Age - EmberRest) * EmberHurry) * step;
                if (way.magnitude <= reach + EmberReach)
                {
                    embers[i] = embers[--emberCount];
                    arrived++;
                    continue;
                }
                ember.Place += way.normalized * reach;
            }
            if (air == null) continue;
            air.Halo(ember.Place, 0.09f, BerneoxPalette.Mist, 1.6f);
            air.Halo(ember.Place, 0.27f, BerneoxPalette.Flame, 0.9f);
        }
        if (arrived == 0) return;
        // Also after falling: whoever gets up again has not lost them.
        boons.AddEmbers(arrived);
        if (session.Player.IsAlive) BerneoxSound.Play(Sfx.Ember, 0.35f, 0.1f);
    }

    // ---- Learned --------------------------------------------------------------------------------

    private void OnLearned(BoonId id)
    {
        if (id == BoonId.Endurance) session.Player.Grow(20f);
        else if (id == BoonId.LastBreath) session.Player.KeepLastBreath();
        else if (id == BoonId.Fox && fox == null) fox = new GameObject("Friendly Fox").AddComponent<SurvivorFox>();
        if (SurvivalParticles.Current != null) SurvivalParticles.Current.Wave(transform.position, 2.4f, BerneoxPalette.Lantern);
    }

    // ---- With each blow -------------------------------------------------------------------------

    /// <summary>Damage from here, which must not begin another chain of itself.</summary>
    private void Harm(PrototypeZombieEnemy zombie, float damage, Vector3 from, float push, bool heavy = false)
    {
        bool before = isWorking;
        isWorking = true;
        zombie.TakeDamage(damage, from, push, heavy);
        isWorking = before;
    }

    private void OnZombieHit(PrototypeZombieEnemy zombie, float damage, bool heavy)
    {
        if (boons.Has(BoonId.Frost)) zombie.Chill(boons.FrostPace, FrostSeconds);
        if (!isWorking) lastHit = zombie;
    }

    private void OnBlowLanded(int hits)
    {
        if (session.Combat.IsHeavyBlow && Time.time >= nextWave && boons.Has(BoonId.Shockwave)) ThrowWave();
        if (boons.BoltEvery == 0 || lastHit == null || ++blows < boons.BoltEvery) return;
        blows = 0;
        ThrowBolt();
    }

    private void ThrowBolt()
    {
        SurvivalParticles air = SurvivalParticles.Current;
        Vector3 from = lastHit.transform.position + Vector3.up * 0.3f;
        if (air != null)
        {
            // From the sky: that is how everybody understands where it comes from.
            air.Bolt(from + new Vector3(Random.Range(-1.5f, 1.5f), StormHeight, Random.Range(-1.5f, 1.5f)), from, Bolt);
            if (boons.Has(BoonId.Storm)) air.Bolt(from + new Vector3(Random.Range(-3f, 3f), StormHeight, Random.Range(-3f, 3f)), from, BerneoxPalette.Lantern);
        }
        struck.Clear();
        float damage = boons.BoltDamage;
        PrototypeZombieEnemy next = lastHit.IsDefeated ? Nearest(from, JumpReach) : lastHit;
        for (int jump = 0; next != null && jump < boons.BoltJumps; jump++)
        {
            Vector3 to = next.transform.position + Vector3.up * 0.3f;
            if (air != null && jump > 0) air.Bolt(from, to, Bolt);
            struck.Add(next);
            Harm(next, damage, from, 0.6f, boons.Has(BoonId.Storm));
            from = to;
            next = Nearest(from, JumpReach);
        }
        BerneoxSound.Play(Sfx.Zap, 0.7f, 0.08f);
        PrototypeFollowCamera.Shake(0.07f);
    }

    /// <summary>The nearest one that the bolt has not touched yet.</summary>
    private PrototypeZombieEnemy Nearest(Vector3 from, float reach)
    {
        PrototypeZombieEnemy best = null;
        float nearest = reach * reach;
        IReadOnlyList<PrototypeZombieEnemy> zombies = session.Horde.ActiveZombies;
        for (int i = 0; i < zombies.Count; i++)
        {
            float away = (zombies[i].transform.position - from).sqrMagnitude;
            if (away >= nearest || zombies[i].IsHidden || struck.Contains(zombies[i])) continue;
            nearest = away;
            best = zombies[i];
        }
        return best;
    }

    private void ThrowWave()
    {
        nextWave = Time.time + WaveInterval;
        Vector3 center = transform.position;
        bool avalanche = boons.Has(BoonId.Avalanche);
        if (SurvivalParticles.Current != null)
        {
            SurvivalParticles.Current.Wave(center, boons.WaveRadius, avalanche ? BerneoxPalette.Lantern : BerneoxPalette.Mist);
            if (avalanche) SurvivalParticles.Current.Shock(center, boons.WaveRadius * 0.8f);
        }
        if (avalanche) PrototypeFollowCamera.Shake(0.16f);
        HarmAround(center, boons.WaveRadius, boons.WaveDamage, 2.6f, avalanche);
    }

    private void HarmAround(Vector3 center, float radius, float damage, float push, bool heavy)
    {
        IReadOnlyList<PrototypeZombieEnemy> zombies = session.Horde.ActiveZombies;
        // Backwards: a defeated zombie leaves the list while we walk it.
        for (int i = zombies.Count - 1; i >= 0; i--)
        {
            if (i >= zombies.Count) continue;
            Vector3 offset = zombies[i].transform.position - center;
            offset.y = 0f;
            if (offset.magnitude <= radius + zombies[i].BodyRadius) Harm(zombies[i], damage, center, push, heavy);
        }
    }

    private void OnDamaged()
    {
        if (!boons.Has(BoonId.Bark)) return;
        if (SurvivalParticles.Current != null) SurvivalParticles.Current.Outline(transform.position, BarkReach, BerneoxPalette.Moss, 1.2f);
        HarmAround(transform.position, BarkReach, boons.DamageReturned, 1.8f, false);
    }

    private void OnResisted()
    {
        session.Horde.Repel(transform.position, LastBreathRadius);
        if (SurvivalParticles.Current != null) SurvivalParticles.Current.Wave(transform.position, LastBreathRadius, BerneoxPalette.Lantern);
        BerneoxSound.Play(Sfx.BoonTaken, 0.8f, 0f);
        SlowMotion.Play(0.3f, 0.6f);
        session.ShowMessage("Último aliento: sigues en pie");
    }

    private void ShowFrost(SurvivalParticles air)
    {
        if (air == null || !boons.Has(BoonId.Frost)) return;
        IReadOnlyList<PrototypeZombieEnemy> zombies = session.Horde.ActiveZombies;
        for (int i = 0; i < zombies.Count; i++)
        {
            if (!zombies[i].IsChilled) continue;
            Vector3 feet = zombies[i].transform.position;
            feet = ForestGround.Floor(feet, 0.05f);
            air.Glow(feet, zombies[i].BodyRadius * 2.4f, Frozen, 0.55f);
        }
    }

    // ---- When they fall -------------------------------------------------------------------------

    private void OnZombieFell(PrototypeZombieEnemy zombie)
    {
        Vector3 place = zombie.transform.position;
        if (session.Player.IsAlive) Release(place + Vector3.up * 0.4f, BoonSet.EmbersOf(zombie.Kind));
        if (boons.Has(BoonId.Seeds)) seeds.Add(new Seed { Place = place, At = Time.time + SeedDelay });
        if (Random.value < boons.LootChance)
        {
            ItemId find = Finds[Random.Range(0, Finds.Length)];
            Vector2 aside = Random.insideUnitCircle.normalized * 0.9f;
            PrototypeResourcePickup.SpawnLoot(new Vector3(place.x + aside.x, 0f, place.z + aside.y), find, find == ItemId.Food ? 1 : Random.Range(2, 5));
        }
        if (boons.SapEvery == 0 || ++fallen < boons.SapEvery) return;
        fallen = 0;
        if (session.Player.Heal(boons.SapHealing) && SurvivalParticles.Current != null) SurvivalParticles.Current.Sparkle(transform.position, BerneoxPalette.Moss);
    }

    private void BurstSeeds(SurvivalParticles air, float time)
    {
        // What falls because of a burst is added at the end and waits for its own turn.
        for (int i = seeds.Count - 1; i >= 0; i--)
        {
            if (time < seeds[i].At) continue;
            Vector3 place = seeds[i].Place;
            seeds.RemoveAt(i);
            if (air != null) air.Seeds(place, boons.SeedRadius);
            BerneoxSound.PlayAt(Sfx.Pop, place, 0.6f, 0.15f);
            HarmAround(place, boons.SeedRadius, boons.SeedDamage, 1.6f, false);
        }
    }

    // ---- Fire -----------------------------------------------------------------------------------

    private void LeaveTrail(float time)
    {
        if (!session.Movement.IsDodging || !boons.Has(BoonId.FireTrail) || (transform.position - lastFlame).sqrMagnitude < FlameStep * FlameStep) return;
        lastFlame = transform.position;
        Light(transform.position, time);
    }

    private void Light(Vector3 place, float time)
    {
        place = ForestGround.Floor(place, 0.05f);
        flames[nextFlame] = new Flame { Place = place, Until = time + boons.TrailSeconds };
        nextFlame = (nextFlame + 1) % FlameLimit;
    }

    private void Burn(SurvivalParticles air, float time)
    {
        bool licks = time >= nextLick, bites = time >= nextBite, burning = false;
        for (int i = 0; i < FlameLimit; i++)
        {
            float left = flames[i].Until - time;
            if (left <= 0f) continue;
            burning = true;
            if (air == null) continue;
            air.Glow(flames[i].Place, FlameRadius * 1.25f, BerneoxPalette.Flame, 0.75f * Mathf.Min(1f, left * 3f));
            if (licks && (i + Time.frameCount) % 3 == 0) air.Lick(flames[i].Place);
        }
        if (licks) nextLick = time + LickInterval;
        if (!burning || !bites) return;
        nextBite = time + FlameInterval;
        IReadOnlyList<PrototypeZombieEnemy> zombies = session.Horde.ActiveZombies;
        for (int z = zombies.Count - 1; z >= 0; z--)
        {
            if (z >= zombies.Count) continue;
            Vector3 place = zombies[z].transform.position;
            float reach = FlameRadius + zombies[z].BodyRadius;
            for (int i = 0; i < FlameLimit; i++)
            {
                if (flames[i].Until <= time) continue;
                float x = flames[i].Place.x - place.x, y = flames[i].Place.z - place.z;
                if (x * x + y * y > reach * reach) continue;
                // However many flames there are under it, they burn as one.
                Harm(zombies[z], boons.TrailDamage, flames[i].Place, 0.2f);
                break;
            }
        }
    }

    // ---- Fireflies ------------------------------------------------------------------------------

    private void TurnFireflies(SurvivalParticles air, float time)
    {
        int count = boons.FireflyCount;
        if (count == 0) return;
        turned = Mathf.Repeat(turned + FireflyTurn * Time.deltaTime, 360f);
        bool wisps = boons.Has(BoonId.Wisps), stings = time >= nextSting, lights = wisps && time >= nextFireflyFlame;
        if (stings) nextSting = time + 0.08f;
        if (lights) nextFireflyFlame = time + FireflyFlame;
        Color tone = wisps ? BerneoxPalette.Flame : BerneoxPalette.Hex(0xD8FF8A);
        IReadOnlyList<PrototypeZombieEnemy> zombies = session.Horde.ActiveZombies;
        for (int i = 0; i < count; i++)
        {
            float angle = (turned + i * 360f / count) * Mathf.Deg2Rad;
            Vector3 place = transform.position + new Vector3(Mathf.Cos(angle) * FireflyRadius, Mathf.Sin(angle * 2f) * 0.18f, Mathf.Sin(angle) * FireflyRadius);
            if (air != null)
            {
                air.Halo(place, 0.12f, BerneoxPalette.Mist, 2f);
                air.Halo(place, wisps ? 0.5f : 0.36f, tone, 1f);
                if (Time.frameCount % 3 == i % 3) air.Fling(place, Vector3.up * 0.15f, tone);
            }
            if (lights && i % 3 == 0) Light(place, time);
            if (!stings) continue;
            for (int z = zombies.Count - 1; z >= 0; z--)
            {
                if (z >= zombies.Count) continue;
                PrototypeZombieEnemy zombie = zombies[z];
                if (time < zombie.StungUntil || zombie.IsHidden) continue;
                Vector3 offset = zombie.transform.position - place;
                offset.y = 0f;
                if (offset.magnitude > FireflyReach + zombie.BodyRadius) continue;
                zombie.StungUntil = time + FireflyInterval;
                Harm(zombie, boons.FireflyDamage, transform.position, 0.9f);
            }
        }
    }

    // ---- What lies on the ground ----------------------------------------------------------------

    private void Pull(float time)
    {
        if (time >= nextPull)
        {
            nextPull = time + PullInterval;
            float reach = Mathf.Max(StepReach, boons.MagnetRadius);
            IReadOnlyList<SurvivalInteractable> shining = SurvivalInteractable.Glowing;
            for (int i = 0; i < shining.Count && pulled.Count < PullLimit; i++)
            {
                if (!(shining[i] is PrototypeResourcePickup find) || !find.IsLoose || find.IsPulled) continue;
                // Nothing fills the backpack by itself: more than one place of anything is only taken on purpose.
                if (session.Backpack.GetAmount(find.Item) + find.Amount > ItemCatalog.Get(find.Item).StackLimit) continue;
                Vector3 offset = find.transform.position - transform.position;
                offset.y = 0f;
                // What does not fit stays where it is, without saying it again and again.
                if (offset.sqrMagnitude > reach * reach || !session.Backpack.CanAdd(find.Item, find.Amount)) continue;
                find.IsPulled = true;
                pulled.Add(new Pulled { Find = find, Since = time });
            }
        }
        for (int i = pulled.Count - 1; i >= 0; i--)
        {
            PrototypeResourcePickup find = pulled[i].Find;
            if (find == null) { pulled.RemoveAt(i); continue; }
            Vector3 way = transform.position + Vector3.down * 0.4f - find.transform.position;
            float step = (PullSpeed + (time - pulled[i].Since) * PullHurry) * Time.deltaTime;
            if (way.magnitude > step + 0.5f)
            {
                find.transform.position += way.normalized * step;
                continue;
            }
            pulled.RemoveAt(i);
            find.IsPulled = false;
            if (session.Backpack.CanAdd(find.Item, find.Amount)) find.Interact(session);
            // Something else has taken its place on the way.
            else find.Rest();
        }
    }

    private struct Ember
    {
        public Vector3 Place, Speed;
        public float Age;
    }

    private struct Flame
    {
        public Vector3 Place;
        public float Until;
    }

    private struct Seed
    {
        public Vector3 Place;
        public float At;
    }

    private struct Pulled
    {
        public PrototypeResourcePickup Find;
        public float Since;
    }
}
