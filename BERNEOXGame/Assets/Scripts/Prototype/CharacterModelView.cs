using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;

/// <summary>Shows the skinned model of a zombie and picks its clip from what it is doing. The survivor has its own view.</summary>
public sealed class CharacterModelView : MonoBehaviour
{
    private const float Fade = 0.16f;
    private const float FeetOffset = -1f;
    // Moment of the clip in which the fists touch the ground.
    private const float BruteSlamContact = 0.4f, ColossusSlamContact = 0.52f;
    private const float DirtInterval = 0.16f;
    private static readonly string[] Loops = { "Idle", "Walk", "Run", "Crawl", "CrawlIdle", "Lie", "Dizzy" };
    // Gestures of the whole body. The rest move from the waist up, so the legs keep walking underneath.
    private static readonly string[] WholeGestures = { "Rise", "Roar", "Swell", "Pounce", "GetUp", "LoseLeg", "CrawlAttack", "CrawlHit", "Emerge", "Dive" };

    // Every kind has several bodies, so a horde is not a crowd of twins.
    private static readonly Dictionary<ZombieKind, string[]> Looks = new Dictionary<ZombieKind, string[]>
    {
        { ZombieKind.Walker, new[] { "Zombie_Walker", "Zombie_Walker_B", "Zombie_Walker_C", "Zombie_Walker_D" } },
        { ZombieKind.Runner, new[] { "Zombie_Runner", "Zombie_Runner_B" } },
        { ZombieKind.Brute, new[] { "Zombie_Brute", "Zombie_Brute_B" } },
        { ZombieKind.Colossus, new[] { "Zombie_Colossus" } },
        { ZombieKind.Crawler, new[] { "Zombie_Walker_B", "Zombie_Walker", "Zombie_Walker_D" } },
        { ZombieKind.Bloater, new[] { "Zombie_Bloater" } },
        { ZombieKind.Armed, new[] { "Zombie_Armed", "Zombie_Armed_B" } },
        { ZombieKind.Fallen, new[] { "Zombie_Walker_D", "Zombie_Walker_C", "Zombie_Walker_B", "Zombie_Walker" } },
        { ZombieKind.Screamer, new[] { "Zombie_Screamer" } },
        { ZombieKind.Leaper, new[] { "Zombie_Leaper" } },
        { ZombieKind.Spitter, new[] { "Zombie_Spitter" } },
        { ZombieKind.Shielded, new[] { "Zombie_Shielded" } },
        { ZombieKind.Burrower, new[] { "Zombie_Burrower" } },
        { ZombieKind.Shade, new[] { "Zombie_Shade" } }
    };
    private static int nextLook;

    /// <summary>Every body that can come apart, so that the pieces are ready before the first round.</summary>
    public static IEnumerable<string> ZombieLooks
    {
        get
        {
            foreach (KeyValuePair<ZombieKind, string[]> kind in Looks)
            {
                if (!LostLimb.ComesApart(kind.Key) || kind.Key == ZombieKind.Crawler || kind.Key == ZombieKind.Fallen) continue;
                foreach (string body in kind.Value) yield return body;
            }
        }
    }

    private PrototypeZombieEnemy zombie;
    private Animation body;
    private string look;
    private string gait;
    private AnimationState motion;
    private bool down;
    private bool secondSwing;
    private readonly BodyFlash flash = new BodyFlash();
    private float nextDirt;
    private bool buried;
    private Transform mound;
    // It glides, so its head is always in the same place of the body, and by the time it strikes it is in the light.
    private const float EyeHeight = 0.75f, EyeDepth = 0.31f, EyeGap = 0.062f;
    private static readonly Color DarkTone = BerneoxPalette.Hex(0x0B0A10);
    // Bones of what has come off, folded into the joint after the clips have posed the body.
    private readonly List<Transform> missing = new List<Transform>();
    private static readonly string[] LimbBones = { null, "Head", "UpperArmL", "UpperArmR", "ShinR" };

    /// <summary>Replaces the primitive rig of a character. Returns false when the model is not in the project.</summary>
    public static bool TryAttach(GameObject character)
    {
        bool isZombie = character.GetComponent<PrototypeZombieEnemy>() != null;
        if (!BerneoxModels.Has(isZombie ? "Zombie_Walker" : "Survivor")) return false;
        // Only what is drawn is replaced: lights and helpers stay.
        foreach (Transform child in character.transform)
            if (child.GetComponentInChildren<Renderer>(true) != null) child.gameObject.SetActive(false);
        if (character.TryGetComponent(out MeshRenderer primitive)) primitive.enabled = false;
        if (isZombie) character.AddComponent<CharacterModelView>();
        else character.AddComponent<SurvivorModelView>();
        return true;
    }

    private void Awake()
    {
        zombie = GetComponent<PrototypeZombieEnemy>();
        zombie.Retired += Undress;
        zombie.Activated += OnActivated;
        zombie.AttackStarted += PlayAttack;
        zombie.SlamStarted += PlaySlam;
        zombie.Roared += PlayRoar;
        zombie.Hurt += PlayHit;
        zombie.Fell += PlayFall;
        zombie.SwellStarted += PlaySwell;
        zombie.Exploded += Hide;
        zombie.ScreamStopped += StopRoar;
        zombie.Woke += PlayGetUp;
        zombie.LimbLost += OnLimbLost;
        zombie.Lunged += PlayPounce;
        zombie.Crouched += PlayPounce;
        zombie.SpitStarted += PlaySpit;
        zombie.DoorBroken += DropDoor;
        zombie.Dived += PlayDive;
        zombie.Emerged += PlayEmerge;
    }

    private void OnActivated()
    {
        down = false;
        string[] looks = Looks[zombie.Kind];
        int pick = nextLook++;
        // Each one in its turn, but a body that is ready goes before one that would have to be made now.
        for (int i = 0; i < looks.Length; i++)
            if (ZombieBodies.HasSpare(looks[(pick + i) % looks.Length])) { pick += i; break; }
        Show(looks[pick % looks.Length]);
        if (zombie.IsLow) Hide(Limb.Leg);
        if (zombie.IsRising) PlayGesture("Rise");
    }

    private void Show(string model)
    {
        Undress();
        look = model;
        body = ZombieBodies.Take(model, transform);
        body.Stop();
        gait = null;
        buried = false;
        if (mound != null) mound.gameObject.SetActive(false);
        flash.Wear(body);
    }

    /// <summary>Leaves its body for another one to wear.</summary>
    private void Undress()
    {
        if (body == null) return;
        flash.End();
        foreach (Transform bone in missing) bone.localScale = Vector3.one;
        missing.Clear();
        // Somebody else may need it above the ground.
        body.transform.parent.gameObject.SetActive(true);
        ZombieBodies.Return(look, body);
        body = null;
    }

    /// <summary>Puts a body together: the model, its clips and which of them move only the upper half.</summary>
    public static Animation Create(string model, Transform wearer)
    {
        if (!BerneoxModels.TrySpawnCharacter(model, wearer, out Transform pivot, out Animation player))
            BerneoxModels.TrySpawnCharacter("Zombie_Walker", wearer, out pivot, out player);
        pivot.localPosition = Vector3.up * FeetOffset;
        player.cullingType = AnimationCullingType.BasedOnRenderers;

        Transform spine = FindBone(pivot, "Spine");
        foreach (AnimationState state in player)
        {
            string name = state.name;
            bool loops = System.Array.IndexOf(Loops, name) >= 0, last = name == "Die" || name == "CrawlDie";
            state.wrapMode = loops ? WrapMode.Loop : last ? WrapMode.ClampForever : WrapMode.Once;
            // The heavy ones hammer the ground with the whole body, and runners stand up to strike.
            bool whole = System.Array.IndexOf(WholeGestures, name) >= 0 || model.Contains("Runner") || name == "Attack2" && (model.Contains("Brute") || model.Contains("Colossus"));
            state.layer = loops ? 0 : last ? 3 : whole ? 2 : 1;
            if (state.layer == 1 && spine != null) state.AddMixingTransform(spine, true);
        }
        return player;
    }

    /// <summary>The bodies of a horde, as they would come in their turn.</summary>
    public static IEnumerable<string> LooksOf(HordePlan plan, int most)
    {
        int[] seen = new int[ZombieCatalog.Kinds];
        for (int i = 0; i < plan.Total; i++)
        {
            ZombieKind kind = plan.KindAt(i);
            if (i < most || kind == ZombieKind.Colossus) yield return Looks[kind][seen[(int)kind]++ % Looks[kind].Length];
        }
    }

    private void Update()
    {
        if (body == null) return;
        if (zombie.IsUnder != buried) Bury(zombie.IsUnder);
        if (buried)
        {
            MoveMound();
            return;
        }
        // It gets brighter without blinking until it bursts.
        if (zombie.Darkness > 0f && zombie.IsInSight) Darken(zombie.Darkness);
        else if (zombie.Swelling > 0f) flash.Hold(BerneoxPalette.Hex(0xB9E04A), zombie.Swelling * 0.45f);
        else flash.Tick();
        // Nobody poses for an empty room: the clip is chosen again as soon as it is looked at.
        if (down || !zombie.IsInSight) return;
        if (zombie.IsRising && Time.time >= nextDirt && SurvivalParticles.Current != null)
        {
            nextDirt = Time.time + DirtInterval;
            Vector3 feet = ForestGround.Floor(transform.position);
            SurvivalParticles.Current.Dig(feet, transform.localScale.x);
        }
        float speed = zombie.Pace / transform.localScale.x;
        string next = speed < 0.2f ? "Idle" : speed < 2f ? "Walk" : "Run";
        if (zombie.IsLying) next = "Lie";
        else if (zombie.IsDizzy && body["Dizzy"] != null) next = "Dizzy";
        else if (zombie.IsLow) next = next == "Idle" ? "CrawlIdle" : "Crawl";
        if (next != gait)
        {
            AnimationState clip = body[next];
            if (clip == null) return;
            gait = next;
            motion = clip;
            body.CrossFade(next, Fade);
        }
        float reference = next == "Crawl" ? 0.85f : next == "Walk" ? 1.2f : zombie.Kind == ZombieKind.Runner ? 3.4f : 2.8f;
        motion.speed = next == "Idle" || next == "CrawlIdle" || next == "Lie" || next == "Dizzy" ? 1f : Mathf.Clamp(speed / reference, 0.6f, 1.8f);
    }

    /// <summary>After the clips have posed the skeleton: the trousers end where the leg does.</summary>
    private void LateUpdate()
    {
        foreach (Transform bone in missing) bone.localScale = Vector3.one * 0.001f;
    }

    private Transform Hide(Limb limb)
    {
        Transform bone = FindBone(body.transform, LimbBones[(int)limb]);
        if (bone != null && !missing.Contains(bone)) missing.Add(bone);
        return bone;
    }

    private void OnLimbLost(Limb limb)
    {
        Transform joint = Hide(limb);
        if (joint != null && LooseLimbs.Current != null)
            LooseLimbs.Current.Throw(look, limb, joint.position, transform.rotation, transform.localScale.x, zombie.LastBlowWay, zombie.LastBlowHeavy);
        // Whoever loses a leg and is still in the fight goes on along the ground.
        if (limb == Limb.Leg && !zombie.IsDefeated) PlayGesture("LoseLeg");
        flash.Begin(Color.white);
    }

    private void PlayAttack()
    {
        if (zombie.IsLow)
        {
            PlayGesture("CrawlAttack");
            return;
        }
        // The second gesture of the heavy ones is their slam, which has its own warning.
        secondSwing = !secondSwing && zombie.Kind != ZombieKind.Brute && zombie.Kind != ZombieKind.Colossus;
        PlayGesture(secondSwing ? "Attack2" : "Attack");
    }

    private void PlaySlam() => PlayGesture("Attack2", (zombie.Kind == ZombieKind.Colossus ? ColossusSlamContact : BruteSlamContact) / ZombieStats.SlamWarning);
    private void PlayRoar() => PlayGesture("Roar");
    private void PlaySwell() => PlayGesture("Swell");
    private void PlayPounce() => PlayGesture("Pounce");
    private void PlaySpit() => PlayGesture("Spit");
    private void PlayDive() => PlayGesture("Dive");

    private void PlayEmerge()
    {
        Bury(false);
        PlayGesture("Emerge");
    }

    /// <summary>Under the ground there is nothing to draw but the earth that moves.</summary>
    private void Bury(bool under)
    {
        buried = under;
        body.transform.parent.gameObject.SetActive(!under);
        if (under && mound == null && BerneoxModels.TrySpawn("Dirt_Mound", transform, out GameObject heap)) mound = heap.transform;
        if (mound != null) mound.gameObject.SetActive(under);
        if (under) MoveMound();
        // A body that comes back to the light begins its clips again.
        gait = null;
    }

    /// <summary>The heap of earth that gives it away: it heaves while it comes and swells before it opens.</summary>
    private void MoveMound()
    {
        if (mound == null) return;
        Vector3 place = transform.position;
        // It is never over a pond, because there is no earth to move.
        place = ForestGround.Floor(place, ForestPlan.IsWater(place.x, place.z) ? -2f : 0f);
        float shake = Mathf.Sin(Time.time * (zombie.Pace > 0.1f ? 11f : 34f)), size = 1f + zombie.Rise * 0.35f;
        mound.SetPositionAndRotation(place, ForestGround.Tilt(place.x, place.z) * transform.rotation * Quaternion.Euler(0f, 0f, shake * 4f));
        mound.localScale = new Vector3(size, size * (1f + shake * 0.12f), size);
    }

    private void DropDoor()
    {
        Transform cover = FindBone(body.transform, "Shield");
        if (cover != null && !missing.Contains(cover)) missing.Add(cover);
        flash.Begin(Color.white);
    }

    /// <summary>Everything but the eyes goes into the dark.</summary>
    private void Darken(float amount)
    {
        flash.Hold(DarkTone, amount);
        if (SurvivalParticles.Current == null) return;
        Vector3 at = transform.position + transform.up * EyeHeight + transform.forward * EyeDepth, side = transform.right * EyeGap;
        SurvivalParticles.Current.Eye(at - side, 0.055f, BerneoxPalette.Flame, amount);
        SurvivalParticles.Current.Eye(at + side, 0.055f, BerneoxPalette.Flame, amount);
    }
    private void PlayGetUp() => PlayGesture("GetUp");
    private void StopRoar() => body.Stop("Roar");

    /// <summary>Nothing is left after a burst but the cloud.</summary>
    private void Hide()
    {
        down = true;
        flash.End();
        body.transform.parent.gameObject.SetActive(false);
    }

    private void PlayHit()
    {
        bool heavy = zombie.LastBlowHeavy;
        flash.Begin(heavy ? BerneoxPalette.Lantern : Color.white);
        // Whoever is hammering or climbing out of the ground does not stop for a light blow.
        bool steady = zombie.Kind == ZombieKind.Brute || zombie.Kind == ZombieKind.Colossus || zombie.Kind == ZombieKind.Armed || zombie.Swelling > 0f;
        if (!zombie.IsRising && (heavy || !steady)) PlayGesture(zombie.IsLow ? "CrawlHit" : "Hit");
    }

    private void PlayGesture(string clip, float speed = 1f)
    {
        if (down || body[clip] == null) return;
        body[clip].speed = speed;
        body.Rewind(clip);
        body.CrossFade(clip, 0.07f);
    }

    private void PlayFall()
    {
        down = true;
        flash.Begin(Color.white);
        string fall = zombie.IsLow ? "CrawlDie" : "Die";
        if (body[fall] != null) body.CrossFade(fall, 0.1f);
    }

    /// <summary>A bone of a character, or null.</summary>
    public static Transform FindBone(Transform root, string bone)
    {
        foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
            if (item.name == bone) return item;
        return null;
    }
}
