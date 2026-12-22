using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;

/// <summary>Shows a skinned model from Blender and picks its clip from what the character is doing.</summary>
public sealed class CharacterModelView : MonoBehaviour
{
    private const float Fade = 0.16f;
    private const float FeetOffset = -1f;

    private readonly Dictionary<string, Animation> bodies = new Dictionary<string, Animation>();
    private CharacterController controller;
    private PrototypeZombieEnemy zombie;
    private PrototypeMeleeAttack combat;
    private Animation body;
    private Transform grip;
    private GameObject heldItem;
    private string gait;
    private bool down;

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
        GetComponent<PrototypePickupInteractor>().Interacted += OnInteracted;
        RefreshHeldItem();
    }

    private void OnActivated()
    {
        down = false;
        Show("Zombie_" + zombie.Kind);
    }

    private void Show(string model)
    {
        if (body != null) body.transform.parent.gameObject.SetActive(false);
        if (!bodies.TryGetValue(model, out body)) bodies[model] = body = Create(model);
        body.transform.parent.gameObject.SetActive(true);
        body.Stop();
        gait = null;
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
            state.layer = gaitClip ? 0 : name == "Die" ? 2 : 1;
            // Gestures use the upper body only, so the legs keep walking underneath.
            if (state.layer == 1 && spine != null) state.AddMixingTransform(spine, true);
        }
        return player;
    }

    private void Update()
    {
        if (down) return;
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

    private void PlayAttack() => PlayGesture(combat != null && combat.Stats.IsRanged ? "Shoot" : "Attack");
    private void PlayHit() => PlayGesture("Hit");
    private void OnInteracted(SurvivalInteractable target) =>
        PlayGesture(target is ResourceNode node && node.Resource != ItemId.Food && node.Resource != ItemId.Fiber ? "Attack" : "Interact");

    private void PlayGesture(string clip)
    {
        if (down || body[clip] == null) return;
        body.Rewind(clip);
        body.CrossFade(clip, 0.07f);
    }

    private void PlayFall()
    {
        down = true;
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
