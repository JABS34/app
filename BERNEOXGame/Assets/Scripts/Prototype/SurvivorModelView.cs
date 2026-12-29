using Berneox.Survival;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Moves the body of the survivor: steps for each speed and load, blows for each weapon, and work.
/// A gesture is played twice at the same time: from the waist up, always, and with the whole body,
/// which gives way to the steps as soon as the survivor moves.
/// </summary>
public sealed class SurvivorModelView : MonoBehaviour
{
    private const string Legs = "_Legs";
    private const float FeetOffset = -1f;
    private const float StepFade = 0.18f, GestureIn = 0.06f, GestureOut = 0.14f;
    // Metres to somebody at which the weapon is held ready, and seconds that it stays so after a blow.
    private const float ThreatDistance = 7f, ThreatInterval = 0.25f, GuardSeconds = 2.5f;
    private const float TiredShare = 0.22f, RestedShare = 0.6f;
    // Degrees that the body leans into a turn and into a start.
    private const float MostBank = 11f, MostPitch = 7f, LeanSharpness = 9f;
    // The hand stops for an instant when a blow lands.
    private const float StopSeconds = 0.045f, HeavyStopSeconds = 0.09f;
    private const float CheerDelay = 0.5f;
    private static readonly string[] Loops = { "Idle", "Guard", "Tired", "Walk", "Jog", "Run", "Struggle", "Climb", "Hang" };
    // With the whole body: the steps never show under them.
    private static readonly string[] Whole = { "Dodge", "Jump", "Land", "Vault", "Slide", "Drop", "Slam" };

    private CharacterController controller;
    private PrototypeMeleeAttack combat;
    private PrototypePlayerController movement;
    private SurvivalSession session;
    private SurvivorSkills skills;
    private readonly BodyFlash flash = new BodyFlash();
    private Animation body;
    private Transform pivot;
    private Transform rightGrip, leftGrip;
    private GameObject heldItem;
    private string gait;
    private bool stepping;
    private string gesture;
    private float gestureSince, gestureEnds;
    private bool legsFree;
    private float stoppedUntil;
    private bool down;
    private float upAt = -1f;
    private bool otherHit;
    private bool tired;
    private bool threatened;
    private float nextThreat, guardUntil;
    private float lastYaw, lastSpeed, bank, pitch;
    private float cheerAt;
    // A whole turn is made by the body and not by the clip, so that the boots never cross.
    private const float SpinSeconds = 0.34f;
    private float spunSince = -10f;
    // The tool goes back to its place a moment after the last stroke.
    private const float ToolSeconds = 1.3f;
    private ItemId? tool;
    private float toolUntil;

    /// <summary>A movement begins, with its name. The hands of the first person follow it.</summary>
    public event System.Action<string> Gestured;
    /// <summary>What is in the hand has changed, for a while or for good.</summary>
    public event System.Action HandChanged;
    /// <summary>The weapon, or the tool while there is something to fell, to mine or to take apart.</summary>
    public ItemId? InHand => tool ?? combat.Equipped;
    /// <summary>Somebody is near, or there has just been a blow: the weapon is held in front.</summary>
    public bool IsOnGuard => threatened || Time.time < guardUntil;

    // What casts the shadow of the survivor, and how it was drawn before leaving the screen.
    private Renderer[] skins = System.Array.Empty<Renderer>(), heldSkins = System.Array.Empty<Renderer>();
    private ShadowCastingMode[] skinModes = System.Array.Empty<ShadowCastingMode>(), heldModes = System.Array.Empty<ShadowCastingMode>();
    private bool seen = true;

    /// <summary>In first person the body is not on the screen, but its shadow still walks beside the player.</summary>
    public void SetSeen(bool value)
    {
        if (seen == value) return;
        seen = value;
        Cast(skins, skinModes);
        Cast(heldSkins, heldModes);
    }

    private void Cast(Renderer[] items, ShadowCastingMode[] modes)
    {
        for (int i = 0; i < items.Length; i++)
            if (items[i] != null) items[i].shadowCastingMode = seen ? modes[i] : ShadowCastingMode.ShadowsOnly;
    }

    private static Renderer[] Remember(Component of, out ShadowCastingMode[] modes)
    {
        Renderer[] items = of.GetComponentsInChildren<Renderer>(true);
        modes = new ShadowCastingMode[items.Length];
        for (int i = 0; i < items.Length; i++) modes[i] = items[i].shadowCastingMode;
        return items;
    }

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        combat = GetComponent<PrototypeMeleeAttack>();
        movement = GetComponent<PrototypePlayerController>();
        session = SurvivalSession.Current;
        BerneoxModels.TrySpawnCharacter("Survivor", transform, out pivot, out body);
        pivot.localPosition = Vector3.up * FeetOffset;
        body.cullingType = AnimationCullingType.BasedOnRenderers;
        rightGrip = CharacterModelView.FindBone(pivot, "Grip");
        leftGrip = CharacterModelView.FindBone(pivot, "GripL");
        SortClips();
        BerneoxPass.DressSurvivor(body);
        flash.Wear(body);
        skins = Remember(body, out skinModes);
        lastYaw = transform.eulerAngles.y;

        combat.Attacked += OnAttacked;
        combat.HitConfirmed += OnHitConfirmed;
        combat.EquipmentChanged += OnEquipmentChanged;
        PrototypePlayerHealth health = GetComponent<PrototypePlayerHealth>();
        health.Damaged += OnDamaged;
        health.Defeated += OnDefeated;
        health.Revived += OnRevived;
        movement.Dodged += OnDodged;
        movement.Slid += OnSlid;
        movement.Jumped += OnJumped;
        movement.Landed += OnLanded;
        movement.Vaulted += OnVaulted;
        movement.RideStarted += OnRideStarted;
        movement.RideEnded += OnRideEnded;
        skills = GetComponent<SurvivorSkills>();
        if (skills != null)
        {
            skills.FuryStarted += OnFuryStarted;
            skills.FuryEnded += flash.End;
        }
        GetComponent<PrototypePickupInteractor>().Interacted += OnInteracted;
        if (session != null)
        {
            session.Ate += OnAte;
            session.Shelter.PiecePlaced += OnPiecePlaced;
            session.Horde.HordeCleared += OnHordeCleared;
        }
        Hold();
    }

    /// <summary>Steps below, then whole gestures, then the same gestures from the waist up.</summary>
    private void SortClips()
    {
        Transform spine = CharacterModelView.FindBone(pivot, "Spine");
        foreach ((AnimationClip clip, string title) in BerneoxModels.GetClips("Survivor"))
        {
            AnimationState state = body[title];
            if (IsAny(title, Loops)) { state.wrapMode = WrapMode.Loop; continue; }
            // They wait in their last pose until the steps take over again.
            state.wrapMode = WrapMode.ClampForever;
            state.layer = title == "Die" ? 4 : IsAny(title, Whole) ? 3 : 2;
            if (state.layer != 2) continue;
            if (spine != null) state.AddMixingTransform(spine, true);
            body.AddClip(clip, title + Legs);
            body[title + Legs].wrapMode = WrapMode.ClampForever;
            body[title + Legs].layer = 1;
        }
    }

    private static bool IsAny(string clip, string[] families)
    {
        foreach (string family in families)
            if (clip.StartsWith(family, System.StringComparison.Ordinal)) return true;
        return false;
    }

    private void OnDestroy()
    {
        if (combat != null)
        {
            combat.Attacked -= OnAttacked;
            combat.HitConfirmed -= OnHitConfirmed;
            combat.EquipmentChanged -= OnEquipmentChanged;
        }
        if (movement != null)
        {
            movement.Dodged -= OnDodged;
            movement.Slid -= OnSlid;
            movement.Jumped -= OnJumped;
            movement.Landed -= OnLanded;
            movement.Vaulted -= OnVaulted;
            movement.RideStarted -= OnRideStarted;
            movement.RideEnded -= OnRideEnded;
        }
        if (skills != null)
        {
            skills.FuryStarted -= OnFuryStarted;
            skills.FuryEnded -= flash.End;
        }
        if (session == null) return;
        session.Ate -= OnAte;
        if (session.Shelter != null) session.Shelter.PiecePlaced -= OnPiecePlaced;
        if (session.Horde != null) session.Horde.HordeCleared -= OnHordeCleared;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;
        flash.Tick();
        if (tool.HasValue && Time.time >= toolUntil) PutToolAway(true);
        if (upAt >= 0f && Time.time >= upAt)
        {
            upAt = -1f;
            down = false;
            if (body["Die"] != null) body.Blend("Die", 0f, StepFade);
        }
        if (down) return;
        Vector3 velocity = controller.enabled ? controller.velocity : Vector3.zero;
        velocity.y = 0f;
        float speed = velocity.magnitude;
        UpdateGesture(speed);
        UpdateSteps(speed);
        Lean(speed);
    }

    // ---- Steps ------------------------------------------------------------------------------
    private void UpdateSteps(float speed)
    {
        ItemId? weapon = InHand;
        bool guards = IsThreatened();
        float rate = 1f;
        bool moves = speed >= SurvivorMoves.Still;
        string next = movement.IsRiding ? movement.IsClimbing ? "Climb" : "Hang"
            : movement.IsGrabbed ? "Struggle"
            : moves ? SurvivorMoves.Step(speed, weapon, out rate)
            : guards ? SurvivorMoves.Guard(weapon)
            : IsTired() ? "Tired"
            : SurvivorMoves.Rest(weapon);
        moves &= !movement.IsGrabbed && !movement.IsRiding;
        AnimationState state = body[next];
        if (state == null) return;
        if (next != gait)
        {
            // From one step to another the same boot stays in front.
            if (moves && stepping) state.normalizedTime = body[gait].normalizedTime;
            else if (moves) state.time = 0f;
            gait = next;
            stepping = moves;
            body.CrossFade(next, StepFade);
        }
        state.speed = moves ? Mathf.Clamp(rate, 0.55f, 1.75f) : 1f;
    }

    private bool IsThreatened()
    {
        if (Time.time < guardUntil) return true;
        if (Time.time < nextThreat || session == null) return threatened;
        nextThreat = Time.time + ThreatInterval;
        threatened = false;
        foreach (PrototypeZombieEnemy zombie in session.Horde.ActiveZombies)
            threatened |= !zombie.IsHidden && (zombie.transform.position - transform.position).sqrMagnitude < ThreatDistance * ThreatDistance;
        return threatened;
    }

    private bool IsTired()
    {
        float share = movement.CurrentStamina / movement.MaximumStamina;
        return tired = share < (tired ? RestedShare : TiredShare);
    }

    /// <summary>The whole body goes into the turn, as on a bicycle, and forward when it starts.</summary>
    private void Lean(float speed)
    {
        float yaw = transform.eulerAngles.y, time = Mathf.Max(Time.deltaTime, 0.001f);
        float turn = Mathf.DeltaAngle(lastYaw, yaw) / time;
        float push = (speed - lastSpeed) / time;
        lastYaw = yaw;
        lastSpeed = speed;
        bool free = !movement.IsBusy && !combat.IsStriking;
        float ease = 1f - Mathf.Exp(-LeanSharpness * Time.deltaTime);
        bank = Mathf.Lerp(bank, free ? Mathf.Clamp(turn * speed * 0.006f, -MostBank, MostBank) : 0f, ease);
        pitch = Mathf.Lerp(pitch, free ? Mathf.Clamp(push * 0.35f, -MostPitch, MostPitch) : 0f, ease);
        float spun = (Time.time - spunSince) / SpinSeconds;
        pivot.localRotation = Quaternion.Euler(pitch, spun < 1f ? 360f * (1f - (1f - spun) * (1f - spun)) : 0f, -bank);
    }

    // ---- Gestures -----------------------------------------------------------------------------
    private void Play(string clip)
    {
        if (down || body[clip] == null) return;
        // The same movement asked for again before its middle goes on instead of starting over.
        if (gesture == clip && Time.time - gestureSince < body[clip].length * 0.45f) return;
        Gestured?.Invoke(clip);
        if (gesture != clip) Release(GestureIn);
        gesture = clip;
        gestureSince = Time.time;
        gestureEnds = Time.time + body[clip].length;
        stoppedUntil = 0f;
        Restart(clip, GestureIn);
        legsFree = body[clip + Legs] == null;
        if (!legsFree) Restart(clip + Legs, GestureIn);
    }

    private void Restart(string clip, float fade)
    {
        body[clip].time = 0f;
        body[clip].speed = 1f;
        body.CrossFade(clip, fade);
    }

    private void UpdateGesture(float speed)
    {
        if (cheerAt > 0f && gesture == null && Time.time >= cheerAt)
        {
            cheerAt = 0f;
            Play("Cheer");
        }
        if (gesture == null) return;
        if (stoppedUntil > 0f && Time.time >= stoppedUntil)
        {
            stoppedUntil = 0f;
            SetGestureSpeed(1f);
        }
        if (!legsFree && speed > SurvivorMoves.Still * 3f)
        {
            legsFree = true;
            body.Blend(gesture + Legs, 0f, 0.1f);
        }
        if (Time.time >= gestureEnds - GestureOut) Release(GestureOut);
    }

    /// <summary>Gives the body back to the steps.</summary>
    private void Release(float fade)
    {
        if (gesture == null) return;
        body.Blend(gesture, 0f, fade);
        if (body[gesture + Legs] != null) body.Blend(gesture + Legs, 0f, fade);
        gesture = null;
    }

    private void SetGestureSpeed(float value)
    {
        body[gesture].speed = value;
        if (body[gesture + Legs] != null) body[gesture + Legs].speed = value;
    }

    private void OnAttacked()
    {
        guardUntil = Time.time + GuardSeconds;
        PutToolAway(false);
        if (combat.Style == BlowStyle.Chain)
        {
            Play(SurvivorMoves.Blow(combat.Equipped, combat.ComboStep));
            return;
        }
        if (combat.Style == BlowStyle.Spin) spunSince = Time.time;
        Play(SurvivorMoves.Special(combat.Style, combat.Equipped));
    }

    private void OnFuryStarted()
    {
        flash.Hold(BerneoxPalette.Flame, 0.28f);
        guardUntil = Time.time + GuardSeconds;
        Play("Fury");
    }

    /// <summary>The weapon meets something: it holds still for a moment and then goes through.</summary>
    private void OnHitConfirmed(int hits)
    {
        if (gesture == null || combat.Stats.IsRanged) return;
        float stop = combat.IsHeavyBlow ? HeavyStopSeconds : StopSeconds;
        stoppedUntil = Time.time + stop;
        gestureEnds += stop;
        SetGestureSpeed(0.05f);
    }

    private void OnInteracted(SurvivalInteractable target)
    {
        ItemId? needed = target.Tool;
        if (needed.HasValue)
        {
            toolUntil = Time.time + ToolSeconds;
            if (needed != InHand)
            {
                tool = needed;
                Hold();
                HandChanged?.Invoke();
            }
            else if (tool == null) tool = needed;
        }
        else PutToolAway(false);
        Play(target.GestureWith(InHand));
    }

    /// <param name="calmly">With the movement of changing what is in the hand.</param>
    private void PutToolAway(bool calmly)
    {
        if (!tool.HasValue) return;
        bool same = tool == combat.Equipped;
        tool = null;
        if (same) return;
        Hold();
        HandChanged?.Invoke();
        if (calmly && !movement.IsBusy) Play("Draw");
    }
    private void OnDodged() => Play("Dodge");
    private void OnSlid() => Play("Slide");
    private void OnJumped() => Play("Jump");
    private void OnVaulted() => Play("Vault");

    private void OnLanded(float weight)
    {
        if (combat.IsStriking && combat.Style == BlowStyle.Drop) Play(SurvivorMoves.Slam(combat.Equipped));
        // Whoever jumped comes back with the end of that same movement.
        else if (weight > 0f && gesture != "Jump" && !combat.IsStriking) Play("Land");
    }

    /// <summary>Both hands are needed: the weapon waits at the back.</summary>
    private void OnRideStarted()
    {
        Release(GestureIn);
        PutToolAway(false);
        if (heldItem != null) heldItem.SetActive(false);
    }

    private void OnRideEnded()
    {
        if (heldItem != null) heldItem.SetActive(true);
        Play("Jump");
        // It is already in the air: only the way down is left.
        if (gesture == "Jump") Skip(0.42f);
    }

    private void Skip(float seconds)
    {
        body[gesture].time = seconds;
        gestureEnds -= seconds;
        gestureSince -= seconds;
    }
    private void OnAte() => Play("Eat");
    private void OnPiecePlaced() => Play("Repair");

    private void OnHordeCleared(int round)
    {
        guardUntil = 0f;
        // The blow that finished it has to end first.
        cheerAt = Time.time + CheerDelay;
    }

    private void OnEquipmentChanged()
    {
        tool = null;
        Hold();
        HandChanged?.Invoke();
        if (!movement.IsBusy) Play("Draw");
    }

    private void OnDamaged()
    {
        // The glow of the fury comes back by itself after a blow.
        if (skills == null || !skills.Fury.IsActive) flash.Begin(BerneoxPalette.Ember);
        guardUntil = Time.time + GuardSeconds;
        // A blow that is on its way, or a roll, goes on.
        if (combat.IsStriking || movement.IsBusy || movement.IsAirborne) return;
        otherHit = !otherHit;
        Play(otherHit ? "Hit_2" : "Hit");
    }

    private void OnDefeated()
    {
        Release(0.1f);
        down = true;
        pivot.localRotation = Quaternion.identity;
        if (body["Die"] == null) return;
        body["Die"].time = 0f;
        body["Die"].speed = 1f;
        body.CrossFade("Die", 0.1f);
    }

    /// <summary>The same fall seen backwards.</summary>
    private void OnRevived()
    {
        upAt = Time.time + PrototypePlayerHealth.GettingUpSeconds;
        cheerAt = 0f;
        guardUntil = Time.time + GuardSeconds;
        if (body["Die"] == null) return;
        body["Die"].time = body["Die"].length;
        body["Die"].speed = -body["Die"].length / PrototypePlayerHealth.GettingUpSeconds;
    }

    /// <summary>Puts the weapon in its hand.</summary>
    private void Hold()
    {
        if (heldItem != null) Destroy(heldItem);
        heldItem = null;
        heldSkins = System.Array.Empty<Renderer>();
        if (!InHand.HasValue) return;
        ItemId weapon = InHand.Value;
        Transform grip = SurvivorMoves.IsLeftHanded(weapon) && leftGrip != null ? leftGrip : rightGrip;
        if (grip == null || !BerneoxModels.TrySpawn("Item_" + weapon, grip, out heldItem)) return;
        heldSkins = Remember(heldItem.transform, out heldModes);
        Cast(heldSkins, heldModes);
    }
}
