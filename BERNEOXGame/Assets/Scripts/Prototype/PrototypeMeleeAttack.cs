using System;
using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Uses the equipped weapon: melee arc or bow shot, with a light aim assist for touch.</summary>
public sealed class PrototypeMeleeAttack : MonoBehaviour
{
    private const float ArcThreshold = 0.35f;
    private const float AssistMargin = 0.9f;
    private const float BlowHeight = 0.4f;
    private const float LongestLeap = 2.8f;

    private static readonly ItemId[] FallbackOrder = { ItemId.Axe, ItemId.Bat, ItemId.Pickaxe, ItemId.Hammer, ItemId.Knife, ItemId.Bow };
    private static readonly RaycastHit[] Hits = new RaycastHit[12];

    private readonly StrikeCombo combo = new StrikeCombo();
    private CharacterController body;
    private PrototypePlayerController movement;
    private float nextAttackTime;
    private float lastCooldown = 1f;
    private bool counters;
    private float strikeAt = -1f;
    private bool held;
    private PrototypeZombieEnemy aimed;

    /// <summary>Weapon in hand, or null when fighting bare-handed.</summary>
    public ItemId? Equipped { get; private set; } = ItemId.Knife;
    public WeaponStats Stats => Equipped.HasValue ? ItemCatalog.Get(Equipped.Value).Weapon : ItemCatalog.Unarmed;
    /// <summary>0 right after a blow, 1 when the next one is ready.</summary>
    public float Readiness => Mathf.Clamp01(1f - (nextAttackTime - Time.time) / lastCooldown);

    /// <summary>True from the start of a blow until it lands: the body holds its aim meanwhile.</summary>
    public bool IsStriking => strikeAt >= 0f;

    /// <summary>Position of the current blow in its chain, from 1 to 3. The third one is heavy.</summary>
    public int ComboStep => combo.Step;
    public bool IsHeavyBlow => !Stats.IsRanged && (combo.IsHeavy || Style != BlowStyle.Chain);
    /// <summary>How the current blow began: standing, running or coming out of a roll.</summary>
    public BlowStyle Style { get; private set; }
    /// <summary>The current blow answers a dodge made at the last moment.</summary>
    public bool IsCounter => counters;
    /// <summary>Metres from the middle of the body to the end of the weapon.</summary>
    public float ReachNow => Stats.Reach + SurvivalSession.Current.Boons.ExtraReach + (Style == BlowStyle.Chain ? 0f : Special.ExtraReach);

    private SpecialBlow Special => SpecialBlow.Of(Style);

    public event Action Attacked;
    public event Action<int> HitConfirmed;
    public event Action EquipmentChanged;
    public event Action<Vector3, Vector3> ArrowShot;

    private void Awake()
    {
        body = GetComponent<CharacterController>();
        movement = GetComponent<PrototypePlayerController>();
        movement.Landed += OnLanded;
    }

    private void OnDestroy()
    {
        if (movement != null) movement.Landed -= OnLanded;
    }

    /// <summary>A falling blow lands with the feet.</summary>
    private void OnLanded(float weight)
    {
        if (strikeAt >= 0f && Style == BlowStyle.Drop) strikeAt = Time.time;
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
        if (session == null || Time.timeScale <= 0f || Time.time < nextAttackTime || movement.IsBusy) return;
        if (Stats.IsRanged && session.Backpack.GetAmount(ItemId.Arrow) == 0)
        {
            nextAttackTime = Time.time + 0.6f;
            lastCooldown = 0.6f;
            BerneoxSound.Play(Sfx.Denied, 0.6f);
            session.ShowMessage("Sin flechas. Fabrícalas en la mochila.", ItemId.Arrow);
            return;
        }
        lastCooldown = Stats.Cooldown * session.Boons.CooldownShare * (session.Skills.Fury.IsActive ? FuryMeter.Cooldown : 1f);
        Style = Stats.IsRanged ? BlowStyle.Chain : movement.CanDrop ? BlowStyle.Drop : movement.HasJustRolled ? BlowStyle.Spin : movement.CanCharge ? BlowStyle.Charge : BlowStyle.Chain;
        counters = session.Skills.HasCounter;
        session.Skills.SpendCounter();
        movement.SpendRoll();
        // A leap or a turn is not over sooner because the weapon is light.
        if (Style != BlowStyle.Chain) lastCooldown = Mathf.Max(lastCooldown, (Style == BlowStyle.Drop ? 0.4f : Special.WindUp) + 0.22f);
        nextAttackTime = Time.time + lastCooldown;
        strikeAt = Time.time + (Style == BlowStyle.Chain ? Stats.WindUp : Special.WindUp);
        if (Stats.IsRanged || Style != BlowStyle.Chain) combo.Break();
        else combo.Next(Time.time, lastCooldown);
        if (PrototypeFollowCamera.IsFirstPerson) AimWhereItLooks(session);
        else FaceNearestZombie(session);
        if (Style == BlowStyle.Charge) movement.Charge(LeapTo());
        else if (Style == BlowStyle.Drop) movement.Drop();
        Attacked?.Invoke();
    }

    /// <summary>Up to whoever is ahead, or a whole leap when there is nobody.</summary>
    private float LeapTo()
    {
        if (aimed == null) return LongestLeap;
        Vector3 offset = aimed.transform.position - transform.position;
        offset.y = 0f;
        return Mathf.Clamp(offset.magnitude - aimed.BodyRadius - body.radius - 0.3f, 0.4f, LongestLeap);
    }

    private void Strike()
    {
        SurvivalSession session = SurvivalSession.Current;
        IReadOnlyList<PrototypeZombieEnemy> zombies = session.Horde.ActiveZombies;
        bool chain = Style == BlowStyle.Chain, heavy = IsHeavyBlow;
        float arc = chain ? ArcThreshold : Special.Arc, reach = ReachNow;
        float damage = Stats.Damage * (chain ? heavy ? StrikeCombo.HeavyDamage : 1f : Special.Damage) * Strength(session);
        float push = 2.4f * (chain ? heavy ? StrikeCombo.HeavyPush : 1f : Special.Push);
        if (Style == BlowStyle.Drop) ShowRing(reach);
        else ShowSlash(session, reach, heavy);
        int hits = 0;
        if (MudBalls.Current != null) MudBalls.Current.TryReturn(transform.position, transform.forward);
        // Backwards: a defeated zombie leaves the list while we walk it.
        for (int i = zombies.Count - 1; i >= 0; i--)
        {
            PrototypeZombieEnemy zombie = zombies[i];
            if (zombie.IsUnder || !IsWithin(zombie, reach, arc)) continue;
            zombie.TakeDamage(damage, transform.position, push, heavy);
            hits++;
        }
        if (hits == 0) return;
        PrototypeFollowCamera.Shake(counters ? 0.2f : heavy ? 0.11f : 0.045f);
        HitConfirmed?.Invoke(hits);
        Wear(session);
    }

    private bool IsWithin(PrototypeZombieEnemy zombie, float reach, float arc)
    {
        Vector3 offset = zombie.transform.position - transform.position;
        offset.y = 0f;
        float distance = offset.magnitude;
        // Reach is measured between bodies, not between their centres.
        if (distance - zombie.BodyRadius - body.radius > reach) return false;
        if (distance > 0.05f && Vector3.Dot(transform.forward, offset / distance) < arc) return false;
        return !IsBehindShelter(offset, distance);
    }

    /// <summary>A plain blow, or an arrow, given now would find somebody.</summary>
    public bool WouldLand()
    {
        SurvivalSession session = SurvivalSession.Current;
        if (session == null || !enabled) return false;
        IReadOnlyList<PrototypeZombieEnemy> zombies = session.Horde.ActiveZombies;
        if (Stats.IsRanged) return session.Backpack.GetAmount(ItemId.Arrow) > 0 && FindInSight(zombies) != null;
        float reach = Stats.Reach + session.Boons.ExtraReach;
        for (int i = 0; i < zombies.Count; i++)
            if (!zombies[i].IsDefeated && IsWithin(zombies[i], reach, ArcThreshold)) return true;
        return false;
    }

    /// <summary>What boons, fury and a good answer add to any weapon.</summary>
    private float Strength(SurvivalSession session) =>
        session.Boons.Power * (session.Skills.Fury.IsActive ? FuryMeter.Damage : 1f) * (counters ? SpecialBlow.CounterDamage : 1f);

    /// <summary>The light that the weapon leaves in the air says how strong the blow is.</summary>
    private void ShowSlash(SurvivalSession session, float reach, bool heavy)
    {
        if (SurvivalParticles.Current == null) return;
        Color tone = counters ? BerneoxPalette.Breath : session.Skills.Fury.IsActive ? BerneoxPalette.Flame : heavy ? BerneoxPalette.Lantern : BerneoxPalette.Mist;
        float side = Style == BlowStyle.Spin ? 2f : Style == BlowStyle.Charge || combo.IsHeavy && Equipped.HasValue ? 0f : combo.Step == 2 ? -1f : 1f;
        SurvivalParticles.Current.Slash(transform.position + Vector3.up * (side == 0f ? -0.25f : 0.05f), transform.forward, reach + body.radius, side, tone, counters || heavy ? 1.1f : 0.5f);
    }

    /// <summary>The ground takes what is left of a falling blow, and passes it on.</summary>
    private void ShowRing(float reach)
    {
        Vector3 feet = transform.position + Vector3.down * 0.95f;
        if (SurvivalParticles.Current != null)
        {
            SurvivalParticles.Current.Wave(transform.position, reach + body.radius, counters ? BerneoxPalette.Breath : BerneoxPalette.Lantern);
            SurvivalParticles.Current.Dust(feet, 7, 1.3f);
        }
        BerneoxSound.Play(Sfx.Slam, 0.55f, 0.08f);
        PrototypeFollowCamera.Shake(0.12f);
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
        Vector3 direction = aimed != null && !aimed.IsDefeated ? (aimed.AimPoint - origin).normalized
            : PrototypeFollowCamera.IsFirstPerson ? (Eyes + PrototypeFollowCamera.Current.Look * Stats.Reach - origin).normalized : transform.forward;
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
            target.TakeDamage(Stats.Damage * Strength(session), transform.position, 1.6f);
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
        float minimumFacing = Stats.IsRanged ? 0.8f : Style == BlowStyle.Charge ? 0.5f : Style == BlowStyle.Spin || Style == BlowStyle.Drop ? -1f : -0.35f;
        float best = Stats.IsRanged ? Stats.Reach : ReachNow + (Style == BlowStyle.Charge ? LongestLeap : AssistMargin);
        Vector3 facing = Vector3.zero;
        aimed = null;
        for (int i = 0; i < zombies.Count; i++)
        {
            Vector3 offset = zombies[i].transform.position - transform.position;
            offset.y = 0f;
            float distance = offset.magnitude;
            float gap = distance - zombies[i].BodyRadius - body.radius;
            if (zombies[i].IsUnder || distance < 0.05f || gap > best || Vector3.Dot(transform.forward, offset / distance) < minimumFacing) continue;
            best = gap;
            facing = offset;
            aimed = zombies[i];
        }
        if (facing.sqrMagnitude > 0f) transform.rotation = Quaternion.LookRotation(facing, Vector3.up);
    }

    // ---- Through its eyes -----------------------------------------------------------------------

    private Vector3 Eyes => transform.position + Vector3.up * FirstPerson.EyeHeight;

    /// <summary>
    /// The look is already the aim, so nothing turns the survivor. It only finds out who is in the middle of the
    /// screen, for a leap to stop in front of them and an arrow to correct a small error.
    /// </summary>
    private void AimWhereItLooks(SurvivalSession session)
    {
        IReadOnlyList<PrototypeZombieEnemy> zombies = session.Horde.ActiveZombies;
        if (Stats.IsRanged)
        {
            aimed = FindInSight(zombies);
            return;
        }
        aimed = null;
        float best = float.MaxValue, most = ReachNow + (Style == BlowStyle.Charge ? LongestLeap : 0f);
        for (int i = 0; i < zombies.Count; i++)
        {
            Vector3 offset = zombies[i].transform.position - transform.position;
            offset.y = 0f;
            float distance = Mathf.Max(0.05f, offset.magnitude), gap = distance - zombies[i].BodyRadius - body.radius;
            float facing = Vector3.Dot(transform.forward, offset / distance), score = FirstPerson.AimScore(facing, gap);
            if (zombies[i].IsUnder || gap > most || facing < 0.5f || score >= best) continue;
            best = score;
            aimed = zombies[i];
        }
    }

    /// <summary>Whoever is nearest the middle of the screen, within the reach of an arrow.</summary>
    private PrototypeZombieEnemy FindInSight(IReadOnlyList<PrototypeZombieEnemy> zombies)
    {
        if (!PrototypeFollowCamera.IsFirstPerson) return null;
        Vector3 look = PrototypeFollowCamera.Current.Look, eyes = Eyes;
        float best = float.MaxValue;
        PrototypeZombieEnemy found = null;
        for (int i = 0; i < zombies.Count; i++)
        {
            if (zombies[i].IsDefeated) continue;
            Vector3 offset = zombies[i].AimPoint - eyes;
            float distance = Mathf.Max(0.05f, offset.magnitude), facing = Vector3.Dot(look, offset / distance);
            // Somebody very near is wide: what counts is that the middle of the screen touches them.
            float cone = Mathf.Min(FirstPerson.BowCone, distance / Mathf.Sqrt(distance * distance + 0.36f));
            float score = FirstPerson.AimScore(facing, distance * 0.1f);
            if (distance > Stats.Reach || facing < cone || score >= best) continue;
            best = score;
            found = zombies[i];
        }
        return found;
    }

    private void OnDisable()
    {
        held = false;
        strikeAt = -1f;
        combo.Break();
    }
}
