using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;

/// <summary>
/// What the survivor has learned, at work: blows that hit where it hurts, shoves, nails on the ground, care of the
/// wounds, and hands that pick things up on the way. Everything is kept in arrays of a fixed size.
/// </summary>
public sealed class SurvivorBoons : MonoBehaviour
{
    private const int NailLimit = 14, PullLimit = 8;
    private const float NailRadius = 0.95f, NailStep = 1.1f, NailInterval = 0.8f, NailLimpSeconds = 2.5f, NailLimpPace = 0.45f;
    private const float LimpSeconds = 2.2f;
    private const float ShoveInterval = 0.45f, ShovePush = 5.5f;
    private const float LastBreathRadius = 6f;
    /// <summary>What lies under the feet is picked up without having learned anything.</summary>
    private const float StepReach = 1f;
    private const float PullInterval = 0.12f, PullSpeed = 5f, PullHurry = 24f;
    private static readonly ItemId[] Finds = { ItemId.Scrap, ItemId.Wood, ItemId.Stone, ItemId.Fiber, ItemId.Food };

    private readonly Nails[] nails = new Nails[NailLimit];
    private readonly List<Pulled> pulled = new List<Pulled>(PullLimit);
    private SurvivalSession session;
    private BoonSet boons;
    private PrototypeZombieEnemy lastHit;
    private float lastDamage;
    private bool isWorking;
    private int nextNails, blows;
    private float nextBite, nextShove, nextPull, healed;
    private Vector3 lastNails;
    private Mesh nailMesh;
    private SurvivorFox fox;

    private void Awake()
    {
        session = SurvivalSession.Current;
        boons = session.Boons;
        boons.Learned += OnLearned;
        session.Horde.ZombieFell += OnZombieFell;
        session.Horde.ZombieHit += OnZombieHit;
        session.Combat.HitConfirmed += OnBlowLanded;
        session.Player.Resisted += OnResisted;
        session.Harvested += OnHarvested;
    }

    private void Start() => SurvivalWorld.Current.Places.PlaceFound += OnPlaceFound;

    private void OnDestroy()
    {
        if (nailMesh != null) Destroy(nailMesh);
        if (session == null) return;
        boons.Learned -= OnLearned;
        session.Harvested -= OnHarvested;
        if (session.Horde != null)
        {
            session.Horde.ZombieFell -= OnZombieFell;
            session.Horde.ZombieHit -= OnZombieHit;
        }
        if (session.Combat != null) session.Combat.HitConfirmed -= OnBlowLanded;
        if (session.Player != null) session.Player.Resisted -= OnResisted;
        if (SurvivalWorld.Current != null && SurvivalWorld.Current.Places != null) SurvivalWorld.Current.Places.PlaceFound -= OnPlaceFound;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;
        float time = Time.time;
        Prick(time);
        if (!session.Player.IsAlive) return;
        LeaveNails(time);
        Rest();
        Pull(time);
    }

    // ---- Experience -----------------------------------------------------------------------------

    private void OnHarvested(Vector3 place) => boons.AddExperience(BoonSet.OfWork);
    private void OnPlaceFound(Landmark place) => boons.AddExperience(BoonSet.OfPlace);

    private void OnLearned(BoonId id)
    {
        if (id == BoonId.Endurance) session.Player.Grow(20f);
        else if (id == BoonId.LastBreath) session.Player.KeepLastBreath();
        else if (id == BoonId.Fox && fox == null) fox = new GameObject("Friendly Fox").AddComponent<SurvivorFox>();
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
        if (isWorking) return;
        if (boons.Has(BoonId.LegBlow)) zombie.Limp(boons.LimpPace, LimpSeconds);
        lastHit = zombie;
        lastDamage = damage;
    }

    private void OnBlowLanded(int hits)
    {
        if (session.Combat.IsHeavyBlow && Time.time >= nextShove && boons.Has(BoonId.Shove)) Shove();
        // Whoever has fallen already does not need it: it waits for the next one.
        if (boons.SureEvery == 0 || lastHit == null || ++blows < boons.SureEvery || lastHit.IsDefeated) return;
        blows = 0;
        Vector3 at = lastHit.transform.position;
        Harm(lastHit, lastDamage * (boons.SureShare - 1f), transform.position, 1.6f, boons.Has(BoonId.MasterBlow));
        if (SurvivalParticles.Current != null) SurvivalParticles.Current.Blow(at + Vector3.up * 0.3f, (at - transform.position).normalized, true);
        BerneoxSound.PlayAt(Sfx.Slam, at, 0.45f, 0.08f);
        PrototypeFollowCamera.Shake(0.08f);
    }

    /// <summary>The weight of a strong blow, which takes everybody around off their feet.</summary>
    private void Shove()
    {
        nextShove = Time.time + ShoveInterval;
        Vector3 center = transform.position;
        bool bear = boons.Has(BoonId.BearStrength);
        if (SurvivalParticles.Current != null) SurvivalParticles.Current.Dust(center + Vector3.down * 0.9f, bear ? 12 : 6, bear ? 2.2f : 1.4f);
        if (bear) PrototypeFollowCamera.Shake(0.16f);
        IReadOnlyList<PrototypeZombieEnemy> zombies = session.Horde.ActiveZombies;
        // Backwards: a defeated zombie leaves the list while we walk it.
        for (int i = zombies.Count - 1; i >= 0; i--)
        {
            if (i >= zombies.Count) continue;
            Vector3 offset = zombies[i].transform.position - center;
            offset.y = 0f;
            if (offset.magnitude <= boons.ShoveRadius + zombies[i].BodyRadius) Harm(zombies[i], boons.ShoveDamage, center, ShovePush, bear);
        }
    }

    private void OnResisted()
    {
        session.Horde.Repel(transform.position, LastBreathRadius);
        if (SurvivalParticles.Current != null) SurvivalParticles.Current.Dust(transform.position + Vector3.down * 0.9f, 10, 2f);
        BerneoxSound.Play(Sfx.BoonTaken, 0.8f, 0f);
        SlowMotion.Play(0.3f, 0.6f);
        session.ShowMessage("Último aliento: sigues en pie");
    }

    private void OnZombieFell(PrototypeZombieEnemy zombie)
    {
        // Also after falling: whoever gets up again has not lost it.
        boons.AddExperience(BoonSet.ExperienceOf(zombie.Kind));
        if (Random.value >= boons.LootChance) return;
        Vector3 place = zombie.transform.position;
        ItemId find = Finds[Random.Range(0, Finds.Length)];
        Vector2 aside = Random.insideUnitCircle.normalized * 0.9f;
        PrototypeResourcePickup.SpawnLoot(new Vector3(place.x + aside.x, 0f, place.z + aside.y), find, find == ItemId.Food ? 1 : Random.Range(2, 5));
    }

    // ---- Wounds ---------------------------------------------------------------------------------

    private void Rest()
    {
        float pace = session.Horde.HordeActive ? boons.FightHealing : boons.RestHealing;
        if (pace <= 0f || !session.Player.IsHurt) { healed = 0f; return; }
        healed += pace * Time.deltaTime;
        if (healed < 1f) return;
        healed -= 1f;
        session.Player.Heal(1f);
    }

    // ---- Nails on the ground --------------------------------------------------------------------

    private void LeaveNails(float time)
    {
        if (!session.Movement.IsDodging || !boons.Has(BoonId.Caltrops) || (transform.position - lastNails).sqrMagnitude < NailStep * NailStep) return;
        lastNails = transform.position;
        ref Nails handful = ref nails[nextNails];
        nextNails = (nextNails + 1) % NailLimit;
        if (handful.Body == null) handful.Body = Scatter();
        handful.Place = ForestGround.Floor(transform.position, 0.02f);
        handful.Until = time + boons.NailSeconds;
        handful.Body.SetPositionAndRotation(handful.Place, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        handful.Body.gameObject.SetActive(true);
        BerneoxSound.PlayAt(Sfx.Metal, handful.Place, 0.25f, 0.2f);
    }

    private void Prick(float time)
    {
        bool any = false;
        for (int i = 0; i < NailLimit; i++)
        {
            if (nails[i].Until > time) any = true;
            else if (nails[i].Body != null && nails[i].Body.gameObject.activeSelf) nails[i].Body.gameObject.SetActive(false);
        }
        if (!any || time < nextBite) return;
        nextBite = time + NailInterval;
        IReadOnlyList<PrototypeZombieEnemy> zombies = session.Horde.ActiveZombies;
        for (int z = zombies.Count - 1; z >= 0; z--)
        {
            if (z >= zombies.Count || zombies[z].IsHidden) continue;
            Vector3 place = zombies[z].transform.position;
            float reach = NailRadius + zombies[z].BodyRadius;
            for (int i = 0; i < NailLimit; i++)
            {
                if (nails[i].Until <= time) continue;
                float x = nails[i].Place.x - place.x, y = nails[i].Place.z - place.z;
                if (x * x + y * y > reach * reach) continue;
                // However many there are under its feet, they hurt as one.
                if (boons.Has(BoonId.TrapMaster)) zombies[z].Limp(NailLimpPace, NailLimpSeconds);
                Harm(zombies[z], boons.NailDamage, nails[i].Place, 0.2f);
                break;
            }
        }
    }

    private Transform Scatter()
    {
        if (nailMesh == null) nailMesh = CaltropMesh();
        GameObject handful = new GameObject("Caltrops");
        handful.AddComponent<MeshFilter>().sharedMesh = nailMesh;
        MeshRenderer skin = handful.AddComponent<MeshRenderer>();
        skin.sharedMaterial = BerneoxModels.GetMaterial("Props");
        skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return handful.transform;
    }

    /// <summary>A handful of iron stars: whichever way they fall, one of the four points looks up.</summary>
    private static Mesh CaltropMesh()
    {
        const int stars = 11, points = 4, sides = 3, corners = stars * points * sides * 3;
        const float length = 0.17f, width = 0.03f;
        // The tile of light metal of the shared picture.
        Vector2 metal = new Vector2(0.65625f, 0.5625f);
        var random = new System.Random(5);
        float Next(float least, float most) => least + (most - least) * (float)random.NextDouble();
        var places = new Vector3[corners];
        var normals = new Vector3[corners];
        var tones = new Color[corners];
        var marks = new Vector2[corners];
        var triangles = new int[corners];
        int at = 0;
        for (int s = 0; s < stars; s++)
        {
            float far = NailRadius * Mathf.Sqrt(Next(0.02f, 0.9f)), angle = Next(0f, Mathf.PI * 2f), turn = Next(0f, 360f);
            Vector3 middle = new Vector3(Mathf.Cos(angle) * far, length * 0.34f, Mathf.Sin(angle) * far);
            for (int p = 0; p < points; p++)
            {
                Vector3 way = p == 0 ? Vector3.up : Quaternion.Euler(0f, turn + p * 120f, 0f) * new Vector3(0f, -0.334f, 0.943f);
                Vector3 across = Vector3.Cross(way, Mathf.Abs(way.y) > 0.9f ? Vector3.right : Vector3.up).normalized, other = Vector3.Cross(way, across);
                for (int k = 0; k < sides; k++)
                {
                    float a = k * Mathf.PI * 2f / sides, b = (k + 1) * Mathf.PI * 2f / sides;
                    Vector3 one = middle + (across * Mathf.Cos(a) + other * Mathf.Sin(a)) * width, two = middle + (across * Mathf.Cos(b) + other * Mathf.Sin(b)) * width;
                    Vector3 tip = middle + way * length, out1 = (across * Mathf.Cos((a + b) * 0.5f) + other * Mathf.Sin((a + b) * 0.5f)).normalized;
                    places[at] = one; places[at + 1] = two; places[at + 2] = tip;
                    bool faces = Vector3.Dot(Vector3.Cross(two - one, tip - one), out1) > 0f;
                    triangles[at] = at; triangles[at + 1] = faces ? at + 1 : at + 2; triangles[at + 2] = faces ? at + 2 : at + 1;
                    for (int c = 0; c < 3; c++) { normals[at + c] = out1; tones[at + c] = new Color(0f, 1f, 0f, 1f); marks[at + c] = metal; }
                    at += 3;
                }
            }
        }
        var mesh = new Mesh { name = "Caltrops", vertices = places, normals = normals, colors = tones, uv = marks, triangles = triangles };
        mesh.RecalculateBounds();
        return mesh;
    }

    // ---- What lies on the ground ----------------------------------------------------------------

    private void Pull(float time)
    {
        if (time >= nextPull)
        {
            nextPull = time + PullInterval;
            float reach = Mathf.Max(StepReach, boons.PickUpRadius);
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

    private struct Nails
    {
        public Vector3 Place;
        public float Until;
        public Transform Body;
    }

    private struct Pulled
    {
        public PrototypeResourcePickup Find;
        public float Since;
    }
}
