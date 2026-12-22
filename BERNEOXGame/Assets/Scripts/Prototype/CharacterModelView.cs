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

    private static readonly int FlashId = Shader.PropertyToID("_Flash");
    // Every kind has several bodies, so a horde is not a crowd of twins.
    private static readonly Dictionary<ZombieKind, string[]> Looks = new Dictionary<ZombieKind, string[]>
    {
        { ZombieKind.Walker, new[] { "Zombie_Walker", "Zombie_Walker_B", "Zombie_Walker_C", "Zombie_Walker_D" } },
        { ZombieKind.Runner, new[] { "Zombie_Runner", "Zombie_Runner_B" } },
        { ZombieKind.Brute, new[] { "Zombie_Brute", "Zombie_Brute_B" } },
        { ZombieKind.Colossus, new[] { "Zombie_Colossus" } }
    };
    private static int nextLook;

    private readonly Dictionary<string, Animation> bodies = new Dictionary<string, Animation>();
    private CharacterController controller;
    private PrototypeZombieEnemy zombie;
    private PrototypeMeleeAttack combat;
    private Animation body;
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
            Show("Zombie_Walker");
            zombie.Activated += OnActivated;
            zombie.AttackStarted += PlayAttack;
            zombie.SlamStarted += PlaySlam;
            zombie.Roared += PlayRoar;
            zombie.Hurt += PlayHit;
            zombie.Fell += PlayFall;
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
        Show(looks[nextLook++ % looks.Length]);
        if (zombie.IsRising) PlayGesture("Rise");
    }

    private void Show(string model)
    {
        if (body != null) body.transform.parent.gameObject.SetActive(false);
        if (!bodies.TryGetValue(model, out body)) bodies[model] = body = Create(model);
        body.transform.parent.gameObject.SetActive(true);
        body.Stop();
        gait = null;
        skins = body.GetComponentsInChildren<Renderer>(true);
        EndFlash();
    }

    private Animation Create(string model)
    {
        if (!BerneoxModels.TrySpawnCharacter(model, transform, out Transform pivot, out Animation player))
            BerneoxModels.TrySpawnCharacter("Zombie_Walker", transform, out pivot, out player);
        pivot.localPosition = Vector3.up * FeetOffset;
        player.cullingType = AnimationCullingType.BasedOnRenderers;

        Transform spine = FindBone(pivot, "Spine");
        grip = FindBone(pivot, "Grip");
        foreach (AnimationState state in player)
        {
            string name = state.name;
            bool gaitClip = name == "Idle" || name == "Walk" || name == "Run";
            state.wrapMode = gaitClip ? WrapMode.Loop : name == "Die" ? WrapMode.ClampForever : WrapMode.Once;
            // The hammering of the heavy ones, the roll, the roar and the climb need the whole body.
            bool whole = name == "Rise" || name == "Roar" || name == "Dodge" || name == "Attack2" && (model.Contains("Brute") || model.Contains("Colossus"));
            state.layer = gaitClip ? 0 : name == "Die" ? 3 : whole ? 2 : 1;
            // Other gestures use the upper body only, so the legs keep walking underneath.
            if (state.layer == 1 && spine != null) state.AddMixingTransform(spine, true);
        }
        return player;
    }

    private void Update()
    {
        if (flash > 0f) UpdateFlash();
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
        AnimationState state = body[next];
        if (state == null) return;
        if (next != gait)
        {
            gait = next;
            body.CrossFade(next, Fade);
        }
        float reference = zombie != null ? (next == "Run" ? 2.8f : 1.2f) : (next == "Run" ? 4.6f : 1.8f);
        state.speed = next == "Idle" ? 1f : Mathf.Clamp(speed / reference, 0.6f, 1.7f);
    }

    private void PlayAttack()
    {
        if (combat != null)
        {
            PlayGesture(combat.Stats.IsRanged ? "Shoot" : combat.ComboStep == 2 ? "Attack2" : "Attack");
            return;
        }
        // The second gesture of the heavy ones is their slam, which has its own warning.
        secondSwing = !secondSwing && zombie.Kind != ZombieKind.Brute && zombie.Kind != ZombieKind.Colossus;
        PlayGesture(secondSwing ? "Attack2" : "Attack");
    }

    private void PlaySlam() => PlayGesture("Attack2", (zombie.Kind == ZombieKind.Colossus ? ColossusSlamContact : BruteSlamContact) / ZombieStats.SlamWarning);
    private void PlayRoar() => PlayGesture("Roar");
    private void PlayDodge() => PlayGesture("Dodge");

    private void PlayHit()
    {
        bool heavy = zombie != null && zombie.LastBlowHeavy;
        flashColor = zombie == null ? BerneoxPalette.Ember : heavy ? BerneoxPalette.Lantern : Color.white;
        flash = 1f;
        // Whoever is hammering or climbing out of the ground does not stop for a light blow.
        if (zombie == null || !zombie.IsRising && (heavy || zombie.Kind == ZombieKind.Walker || zombie.Kind == ZombieKind.Runner)) PlayGesture("Hit");
    }

    private void UpdateFlash()
    {
        flash -= Time.deltaTime / FlashSeconds;
        if (flash <= 0f) { EndFlash(); return; }
        if (paint == null) paint = new MaterialPropertyBlock();
        flashColor.a = flash * 0.7f;
        paint.SetColor(FlashId, flashColor);
        foreach (Renderer skin in skins) skin.SetPropertyBlock(paint);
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
        if (body["Die"] != null) body.CrossFade("Die", 0.1f);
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
