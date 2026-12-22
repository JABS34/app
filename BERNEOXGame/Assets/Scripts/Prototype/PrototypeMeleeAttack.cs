using System;
using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Uses the equipped weapon: melee arc or bow shot, with a light aim assist for touch.</summary>
public sealed class PrototypeMeleeAttack : MonoBehaviour
{
    private const float StrikeDelay = 0.14f;
    private const float ArcThreshold = 0.35f;
    private const float AssistMargin = 0.9f;
    private const float BlowHeight = 0.4f;

    private static readonly ItemId[] FallbackOrder = { ItemId.Axe, ItemId.Bat, ItemId.Hammer, ItemId.Knife, ItemId.Bow };
    private static readonly RaycastHit[] Hits = new RaycastHit[12];

    private readonly StrikeCombo combo = new StrikeCombo();
    private CharacterController body;
    private PrototypePlayerController movement;
    private float nextAttackTime;
    private float strikeAt = -1f;
    private bool held;
    private PrototypeZombieEnemy aimed;

    /// <summary>Weapon in hand, or null when fighting bare-handed.</summary>
    public ItemId? Equipped { get; private set; } = ItemId.Knife;
    public WeaponStats Stats => Equipped.HasValue ? ItemCatalog.Get(Equipped.Value).Weapon : ItemCatalog.Unarmed;
    /// <summary>0 right after a blow, 1 when the next one is ready.</summary>
    public float Readiness => Mathf.Clamp01(1f - (nextAttackTime - Time.time) / Stats.Cooldown);

    /// <summary>True from the start of a blow until it lands: the body holds its aim meanwhile.</summary>
    public bool IsStriking => strikeAt >= 0f;

    /// <summary>Position of the current blow in its chain, from 1 to 3. The third one is heavy.</summary>
    public int ComboStep => combo.Step;
    public bool IsHeavyBlow => combo.IsHeavy && !Stats.IsRanged;

    public event Action Attacked;
    public event Action<int> HitConfirmed;
    public event Action EquipmentChanged;
    public event Action<Vector3, Vector3> ArrowShot;

    private void Awake()
    {
        body = GetComponent<CharacterController>();
        movement = GetComponent<PrototypePlayerController>();
    }

    public void SetHeld(bool value) => held = value;

    public bool Equip(ItemId weapon)
    {
        SurvivalSession session = SurvivalSession.Current;
        if (!ItemCatalog.IsWeapon(weapon) || session == null || session.Backpack.FindBestWeaponSlot(weapon) < 0) return false;
        if (!session.Backpack.HasUsableWeapon(weapon))
        {
            session.ShowMessage(ItemCatalog.Get(weapon).Name + ": está rota. Repárala en la mochila.", weapon);
            return false;
        }
        Equipped = weapon;
        EquipmentChanged?.Invoke();
        return true;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;
        Keyboard keyboard = Keyboard.current;
        if (held || keyboard != null && keyboard.spaceKey.isPressed) Attack();
        if (strikeAt < 0f || Time.time < strikeAt) return;
        strikeAt = -1f;
        if (Stats.IsRanged) Shoot();
        else Strike();
    }

    public void Attack()
    {
        SurvivalSession session = SurvivalSession.Current;
        if (session == null || Time.timeScale <= 0f || Time.time < nextAttackTime || movement.IsDodging) return;
        if (Stats.IsRanged && session.Backpack.GetAmount(ItemId.Arrow) == 0)
        {
            nextAttackTime = Time.time + 0.6f;
            BerneoxSound.Play(Sfx.Denied, 0.6f);
            session.ShowMessage("Sin flechas. Fabrícalas en la mochila.", ItemId.Arrow);
            return;
        }
        nextAttackTime = Time.time + Stats.Cooldown;
        strikeAt = Time.time + StrikeDelay;
        if (Stats.IsRanged) combo.Break();
        else combo.Next(Time.time, Stats.Cooldown);
        FaceNearestZombie(session);
        Attacked?.Invoke();
    }

    private void Strike()
    {
        SurvivalSession session = SurvivalSession.Current;
        IReadOnlyList<PrototypeZombieEnemy> zombies = session.Horde.ActiveZombies;
        int hits = 0;
        // Backwards: a defeated zombie leaves the list while we walk it.
        for (int i = zombies.Count - 1; i >= 0; i--)
        {
            PrototypeZombieEnemy zombie = zombies[i];
            Vector3 offset = zombie.transform.position - transform.position;
            offset.y = 0f;
            float distance = offset.magnitude;
            // Reach is measured between bodies, not between their centres.
            if (distance - zombie.BodyRadius - body.radius > Stats.Reach) continue;
            if (distance > 0.05f && Vector3.Dot(transform.forward, offset / distance) < ArcThreshold) continue;
            if (IsBehindShelter(offset, distance)) continue;
            zombie.TakeDamage(Stats.Damage * (IsHeavyBlow ? StrikeCombo.HeavyDamage : 1f), transform.position,
                2.4f * (IsHeavyBlow ? StrikeCombo.HeavyPush : 1f), IsHeavyBlow);
            hits++;
        }
        if (hits == 0) return;
        PrototypeFollowCamera.Shake(IsHeavyBlow ? 0.11f : 0.045f);
        HitConfirmed?.Invoke(hits);
        Wear(session);
    }

    /// <summary>Walls and closed doors stop a blow. The ray passes over barricades and through doorways.</summary>
    private bool IsBehindShelter(Vector3 offset, float distance)
    {
        int count = Physics.RaycastNonAlloc(transform.position + Vector3.up * BlowHeight, offset, Hits, distance,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
            if (Hits[i].collider.GetComponentInParent<PrototypeShelterPiece>() != null) return true;
        return false;
    }

    private void Shoot()
    {
        SurvivalSession session = SurvivalSession.Current;
        if (!session.Backpack.TrySpend(ItemId.Arrow, 1)) return;
        BerneoxSound.Play(Sfx.Arrow, 0.8f);
        Vector3 origin = transform.position + Vector3.up * 0.35f;
        // Whoever crawls is under a level shot, so the arrow goes down to it.
        Vector3 direction = aimed != null && !aimed.IsDefeated ? (aimed.AimPoint - origin).normalized : transform.forward;
        int count = Physics.SphereCastNonAlloc(origin, 0.18f, direction, Hits, Stats.Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float nearest = Stats.Reach;
        PrototypeZombieEnemy target = null;
        for (int i = 0; i < count; i++)
        {
            if (Hits[i].collider == body || Hits[i].distance > nearest) continue;
            nearest = Hits[i].distance;
            target = Hits[i].collider.GetComponent<PrototypeZombieEnemy>();
        }
        ArrowShot?.Invoke(origin, origin + direction * nearest);
        if (target != null)
        {
            target.TakeDamage(Stats.Damage, transform.position, 1.6f);
            HitConfirmed?.Invoke(1);
        }
        Wear(session);
    }

    private void Wear(SurvivalSession session)
    {
        if (!Equipped.HasValue || !session.Backpack.WearWeapon(Equipped.Value)) return;
        ItemId broken = Equipped.Value;
        if (!RefreshEquipped()) return;
        session.ShowMessage("Se rompió: " + ItemCatalog.Get(broken).Name.ToLowerInvariant() + ". Repárala en la mochila.", broken);
    }

    /// <summary>Takes the next usable weapon when the one in hand broke or left the backpack.</summary>
    public bool RefreshEquipped()
    {
        SurvivalSession session = SurvivalSession.Current;
        if (!Equipped.HasValue || session.Backpack.HasUsableWeapon(Equipped.Value)) return false;
        Equipped = null;
        foreach (ItemId candidate in FallbackOrder)
        {
            if (!session.Backpack.HasUsableWeapon(candidate)) continue;
            Equipped = candidate;
            break;
        }
        EquipmentChanged?.Invoke();
        return true;
    }

    private void FaceNearestZombie(SurvivalSession session)
    {
        IReadOnlyList<PrototypeZombieEnemy> zombies = session.Horde.ActiveZombies;
        // A bow only corrects small errors; a blow turns towards whoever is close enough to hurt.
        float minimumFacing = Stats.IsRanged ? 0.8f : -0.35f;
        float best = Stats.Reach + (Stats.IsRanged ? 0f : AssistMargin);
        Vector3 facing = Vector3.zero;
        aimed = null;
        for (int i = 0; i < zombies.Count; i++)
        {
            Vector3 offset = zombies[i].transform.position - transform.position;
            offset.y = 0f;
            float distance = offset.magnitude;
            float gap = distance - zombies[i].BodyRadius - body.radius;
            if (distance < 0.05f || gap > best || Vector3.Dot(transform.forward, offset / distance) < minimumFacing) continue;
            best = gap;
            facing = offset;
            aimed = zombies[i];
        }
        if (facing.sqrMagnitude > 0f) transform.rotation = Quaternion.LookRotation(facing, Vector3.up);
    }

    private void OnDisable()
    {
        held = false;
        strikeAt = -1f;
        combo.Break();
    }
}
