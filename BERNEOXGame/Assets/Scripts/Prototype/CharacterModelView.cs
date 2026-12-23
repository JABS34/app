using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;

/// <summary>Shows a skinned model from Blender and picks its clip from what the character is doing.</summary>
public sealed class CharacterModelView : MonoBehaviour
{
    private const float Fade = 0.16f;
    private const float FeetOffset = -1f;
    private const float FlashSeconds = 0.14f;
    // Moment of the clip in which the fists touch the ground.
    private const float BruteSlamContact = 0.4f, ColossusSlamContact = 0.52f;
    private const float DirtInterval = 0.16f;
    private static readonly string[] Loops = { "Idle", "Walk", "Run", "Crawl", "CrawlIdle", "Lie" };
    // Gestures of the whole body. The rest move from the waist up, so the legs keep walking underneath.
    private static readonly string[] WholeGestures = { "Rise", "Roar", "Dodge", "Swell", "Pounce", "GetUp", "LoseLeg", "CrawlAttack", "CrawlHit" };

    private static readonly int FlashId = Shader.PropertyToID("_Flash");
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
        { ZombieKind.Screamer, new[] { "Zombie_Screamer" } }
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

    private CharacterController controller;
    private PrototypeZombieEnemy zombie;
    private PrototypeMeleeAttack combat;
    private Animation body;
    private string look;
    private Transform grip;
    private GameObject heldItem;
    private string gait;
    private bool down;
    private bool secondSwing;
    private Renderer[] skins;
    private MaterialPropertyBlock paint;
    private Color flashColor;
    private float flash;
    private float nextDirt;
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
        character.AddComponent<CharacterModelView>();
        return true;
    }

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        zombie = GetComponent<PrototypeZombieEnemy>();
        combat = GetComponent<PrototypeMeleeAttack>();
        if (zombie != null)
        {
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
            return;
        }
        Show("Survivor");
        combat.Attacked += PlayAttack;
        combat.EquipmentChanged += RefreshHeldItem;
        PrototypePlayerHealth health = GetComponent<PrototypePlayerHealth>();
        health.Damaged += PlayHit;
        health.Defeated += PlayFall;
        GetComponent<PrototypePlayerController>().Dodged += PlayDodge;
        GetComponent<PrototypePickupInteractor>().Interacted += OnInteracted;
        RefreshHeldItem();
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
        body = zombie != null ? ZombieBodies.Take(model, transform) : Create(model, transform);
        grip = zombie != null ? null : FindBone(body.transform, "Grip");
        body.Stop();
        gait = null;
        skins = body.GetComponentsInChildren<Renderer>(true);
        EndFlash();
    }

    /// <summary>Leaves its body for another one to wear.</summary>
    private void Undress()
    {
        if (body == null) return;
        EndFlash();
        foreach (Transform bone in missing) bone.localScale = Vector3.one;
        missing.Clear();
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
        if (zombie != null && zombie.Swelling > 0f) ShowSwelling();
        else if (flash > 0f) UpdateFlash();
        if (down) return;
        if (zombie != null && zombie.IsRising && Time.time >= nextDirt && SurvivalParticles.Current != null)
        {
            nextDirt = Time.time + DirtInterval;
            Vector3 feet = transform.position;
            feet.y = 0f;
            SurvivalParticles.Current.Dig(feet, transform.localScale.x);
        }
        Vector3 velocity = controller.enabled ? controller.velocity : Vector3.zero;
        velocity.y = 0f;
        float speed = velocity.magnitude / transform.localScale.x;
        float runFrom = zombie != null ? 2f : 3f;
        string next = speed < 0.2f ? "Idle" : speed < runFrom ? "Walk" : "Run";
        if (zombie != null && zombie.IsLying) next = "Lie";
        else if (zombie != null && zombie.IsLow) next = next == "Idle" ? "CrawlIdle" : "Crawl";
        AnimationState state = body[next];
        if (state == null) return;
        if (next != gait)
        {
            gait = next;
            body.CrossFade(next, Fade);
        }
        float reference = next == "Crawl" ? 0.85f : zombie == null ? (next == "Run" ? 4.6f : 1.8f) : next == "Walk" ? 1.2f : zombie.Kind == ZombieKind.Runner ? 3.4f : 2.8f;
        state.speed = next == "Idle" || next == "CrawlIdle" || next == "Lie" ? 1f : Mathf.Clamp(speed / reference, 0.6f, 1.8f);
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
        flashColor = Color.white;
        flash = 1f;
    }

    private void PlayAttack()
    {
        if (combat != null)
        {
            PlayGesture(combat.Stats.IsRanged ? "Shoot" : combat.ComboStep == 2 ? "Attack2" : "Attack");
            return;
        }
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
    private void PlayDodge() => PlayGesture("Dodge");
    private void PlaySwell() => PlayGesture("Swell");
    private void PlayPounce() => PlayGesture("Pounce");
    private void PlayGetUp() => PlayGesture("GetUp");
    private void StopRoar() => body.Stop("Roar");

    /// <summary>Nothing is left after a burst but the cloud.</summary>
    private void Hide()
    {
        down = true;
        EndFlash();
        body.transform.parent.gameObject.SetActive(false);
    }

    private void PlayHit()
    {
        bool heavy = zombie != null && zombie.LastBlowHeavy;
        flashColor = zombie == null ? BerneoxPalette.Ember : heavy ? BerneoxPalette.Lantern : Color.white;
        flash = 1f;
        // Whoever is hammering or climbing out of the ground does not stop for a light blow.
        bool steady = zombie != null && (zombie.Kind == ZombieKind.Brute || zombie.Kind == ZombieKind.Colossus || zombie.Kind == ZombieKind.Armed || zombie.Swelling > 0f);
        if (zombie == null || !zombie.IsRising && (heavy || !steady)) PlayGesture(zombie != null && zombie.IsLow ? "CrawlHit" : "Hit");
    }

    /// <summary>It gets brighter without blinking until it bursts.</summary>
    private void ShowSwelling()
    {
        flash = 0f;
        Paint(BerneoxPalette.Hex(0xB9E04A), zombie.Swelling * 0.45f);
    }

    private void Paint(Color color, float amount)
    {
        if (paint == null) paint = new MaterialPropertyBlock();
        color.a = amount;
        paint.SetColor(FlashId, color);
        foreach (Renderer skin in skins) skin.SetPropertyBlock(paint);
    }

    private void UpdateFlash()
    {
        flash -= Time.deltaTime / FlashSeconds;
        if (flash <= 0f) { EndFlash(); return; }
        Paint(flashColor, flash * 0.7f);
    }

    private void EndFlash()
    {
        flash = 0f;
        // Without its own values a body is drawn together with the others again.
        foreach (Renderer skin in skins) skin.SetPropertyBlock(null);
    }

    private void OnInteracted(SurvivalInteractable target) =>
        PlayGesture(target is ResourceNode node && node.Resource != ItemId.Food && node.Resource != ItemId.Fiber ? "Attack" : "Interact");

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
        if (zombie != null) { flashColor = Color.white; flash = 1f; }
        string fall = zombie != null && zombie.IsLow ? "CrawlDie" : "Die";
        if (body[fall] != null) body.CrossFade(fall, 0.1f);
    }

    private void RefreshHeldItem()
    {
        if (heldItem != null) Destroy(heldItem);
        heldItem = null;
        if (grip == null || !combat.Equipped.HasValue) return;
        BerneoxModels.TrySpawn("Item_" + combat.Equipped.Value, grip, out heldItem);
    }

    private static Transform FindBone(Transform root, string bone)
    {
        foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
            if (item.name == bone) return item;
        return null;
    }
}
