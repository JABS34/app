using System.Collections.Generic;
using System;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// The hands of the survivor in front of the camera. They are drawn small and very near, so they never go through
/// a wall, and they follow the poses of HandMoves: what is here is only when each one begins and how the hands breathe,
/// go with the steps and stay a little behind the look.
/// </summary>
public sealed class FirstPersonHands : MonoBehaviour
{
    /// <summary>Everything is a quarter of its size at a quarter of its distance: on the screen it is the same.</summary>
    public const float Size = 0.25f;

    // The same instants as the whole body in SurvivorModelView.
    private const float StopSeconds = 0.045f, HeavyStopSeconds = 0.09f;
    private const float StepUp = 0.013f, StepSide = 0.011f, BreathUp = 0.0035f, BreathSeconds = 3.6f;
    // Degrees that the hands stay behind for each degree per second of the look, and how many at most.
    private const float SwayShare = 0.014f, MostSway = 3.2f, SwaySharpness = 11f;
    private const float KnockSeconds = 0.28f, RiseMetres = 0.34f;

    private readonly HandMotion motion = new HandMotion();
    private readonly BodyFlash flash = new BodyFlash();
    private static readonly int ShadowedId = Shader.PropertyToID("_Shadowed");
    // Each material of the game with its copy for the hands, that leaves out the shadow of the sun.
    private readonly Dictionary<Material, Material> lit = new Dictionary<Material, Material>();
    private readonly GameObject[] weapons = new GameObject[(int)HandGrip.Pickaxe + 1];
    private PrototypeFollowCamera view;
    private PrototypeMeleeAttack combat;
    private PrototypePlayerController movement;
    private PrototypePlayerHealth health;
    private SurvivorModelView body;
    private SurvivorSkills skills;
    private Transform root, arms;
    private Side right, left;
    private Transform stringUp, stringDown, arrow;
    private HandGrip grip, wanted;
    private float swapsAt = -1f, knockedAt = -10f, knockSide, lastGaze, lastYaw, swayX, swayY, shotUntil;

    /// <summary>What the hands hold now on the screen, and in which pose.</summary>
    public HandGrip Grip => grip;
    public HandMotion Motion => motion;
    public bool IsShown => root != null && root.gameObject.activeSelf;

    /// <summary>The pieces of one arm. Only one of its three hands is on at a time.</summary>
    private struct Side
    {
        public Transform Fist, Bare, Open, Sleeve;

        public void Put(in HandPart hand, in HandPart sleeve, bool open, bool bare)
        {
            Transform shown = open ? Open : bare ? Bare : Fist;
            Turn(Open, shown);
            Turn(Bare, shown);
            Turn(Fist, shown);
            Set(shown, hand);
            Set(Sleeve, sleeve);
        }

        private static void Turn(Transform item, Transform shown)
        {
            if (item.gameObject.activeSelf != (item == shown)) item.gameObject.SetActive(item == shown);
        }
    }

    private void Start()
    {
        view = GetComponent<PrototypeFollowCamera>();
        SurvivalSession session = SurvivalSession.Current;
        if (session == null) { enabled = false; return; }
        GameObject player = session.Player.gameObject;
        health = session.Player;
        combat = player.GetComponent<PrototypeMeleeAttack>();
        movement = player.GetComponent<PrototypePlayerController>();
        body = player.GetComponent<SurvivorModelView>();
        skills = player.GetComponent<SurvivorSkills>();
        combat.Attacked += OnAttacked;
        combat.HitConfirmed += OnHitConfirmed;
        body.HandChanged += OnHandChanged;
        health.Damaged += OnDamaged;
        body.Gestured += OnGestured;
        movement.RideStarted += OnRideChanged;
        movement.RideEnded += OnRideChanged;
        BerneoxPass.Dressed += Dress;
        if (skills == null) return;
        skills.FuryStarted += OnFuryStarted;
        skills.FuryEnded += OnFuryEnded;
    }

    private void OnDestroy()
    {
        foreach (Material copy in lit.Values) Destroy(copy);
        BerneoxPass.Dressed -= Dress;
        if (combat != null)
        {
            combat.Attacked -= OnAttacked;
            combat.HitConfirmed -= OnHitConfirmed;
        }
        if (health != null) health.Damaged -= OnDamaged;
        if (body != null)
        {
            body.Gestured -= OnGestured;
            body.HandChanged -= OnHandChanged;
        }
        if (movement != null)
        {
            movement.RideStarted -= OnRideChanged;
            movement.RideEnded -= OnRideChanged;
        }
        if (skills == null) return;
        skills.FuryStarted -= OnFuryStarted;
        skills.FuryEnded -= OnFuryEnded;
    }

    // ---- Building ---------------------------------------------------------------------------------

    /// <summary>Whoever only plays from behind never has them in memory.</summary>
    private void Build()
    {
        root = new GameObject("Hands").transform;
        root.SetParent(transform, false);
        root.localScale = Vector3.one * Size;
        arms = new GameObject("Arms").transform;
        arms.SetParent(root, false);
        right = Arm("R");
        left = Arm("L");
        Dress();
        flash.Wear(arms);
        grip = wanted = HandMoves.GripOf(body.InHand);
        ShowWeapon();
        motion.Place(Rest());
        lastGaze = view.Gaze;
        lastYaw = transform.eulerAngles.y;
        if (skills != null && skills.Fury.IsActive) OnFuryStarted();
    }

    private Side Arm(string side) => new Side
    {
        Fist = Piece("Hands_Fist" + side, arms), Bare = Piece("Hands_Bare" + side, arms),
        Open = Piece("Hands_Open" + side, arms), Sleeve = Piece("Hands_Sleeve" + side, arms)
    };

    private Transform Piece(string model, Transform parent, string material = "Body")
    {
        if (!BerneoxModels.TrySpawn(model, parent, out GameObject item, material)) item = new GameObject(model);
        item.transform.SetParent(parent, false);
        Light(item.transform);
        // The shadow on the ground is the one of the whole body.
        foreach (Renderer part in item.GetComponentsInChildren<Renderer>(true)) part.shadowCastingMode = ShadowCastingMode.Off;
        return item.transform;
    }

    private void Dress()
    {
        if (arms == null) return;
        BerneoxPass.DressSurvivor(arms);
        Light(arms);
    }

    /// <summary>
    /// The body is not on the screen but it casts its shadow, and the hands are inside it: without this they would be black
    /// at noon. The light itself goes down at night, and with it the hands.
    /// </summary>
    private void Light(Component item)
    {
        foreach (Renderer part in item.GetComponentsInChildren<Renderer>(true))
        {
            Material own = part.sharedMaterial;
            if (own == null || !own.HasProperty(ShadowedId) || lit.ContainsValue(own)) continue;
            if (!lit.TryGetValue(own, out Material copy))
            {
                copy = lit[own] = new Material(own);
                copy.SetFloat(ShadowedId, 0f);
            }
            part.sharedMaterial = copy;
        }
    }

    private void ShowWeapon()
    {
        for (int i = 0; i < weapons.Length; i++)
            if (weapons[i] != null) weapons[i].SetActive(i == (int)grip);
        bool bow = grip == HandGrip.Bow;
        if (grip != HandGrip.Fists && weapons[(int)grip] == null)
        {
            weapons[(int)grip] = Piece(bow ? "Hands_Bow" : "Item_" + grip, root, "Props").gameObject;
            if (bow)
            {
                stringUp = Piece("Hands_String", root, "Props");
                stringDown = Piece("Hands_String", root, "Props");
                arrow = Piece("Hands_Arrow", root, "Props");
            }
        }
        if (stringUp == null) return;
        stringUp.gameObject.SetActive(bow);
        stringDown.gameObject.SetActive(bow);
        arrow.gameObject.SetActive(false);
    }

    // ---- What happens -------------------------------------------------------------------------------

    private void OnAttacked()
    {
        if (root == null) return;
        if (swapsAt >= 0f) Swap();
        HandTrack blow = HandMoves.Blow(grip, combat.Style, combat.ComboStep);
        shotUntil = Time.time + blow.Contact;
        motion.Play(blow, Time.time);
    }

    /// <summary>The weapon meets something: it holds still for a moment and then goes through.</summary>
    private void OnHitConfirmed(int hits)
    {
        if (root != null && !combat.Stats.IsRanged) motion.Stop(Time.time, combat.IsHeavyBlow ? HeavyStopSeconds : StopSeconds);
    }

    private void OnGestured(string clip)
    {
        // Blows have their own way in, and another weapon too.
        if (root == null || combat.IsStriking && !clip.StartsWith("Slam", StringComparison.Ordinal) || clip == "Draw") return;
        if (clip.StartsWith("Slam", StringComparison.Ordinal)) clip = "Slam";
        // The first stroke begins with the tool already in the hands.
        if (swapsAt >= 0f && (clip == "Chop" || clip == "Mine")) Swap();
        motion.Play(HandMoves.Work(grip, clip), Time.time);
    }

    private void OnHandChanged()
    {
        if (root == null) return;
        // Under a cable both hands are busy, and what is chosen meanwhile waits.
        wanted = movement.IsRiding ? HandGrip.Fists : HandMoves.GripOf(body.InHand);
        if (wanted == grip) { swapsAt = -1f; return; }
        // The old one goes down, and the new one comes up from the same place.
        HandTrack draw = HandMoves.Work(grip, "Draw");
        motion.Play(draw, Time.time);
        swapsAt = Time.time + draw.Contact;
    }

    private void OnRideChanged() => OnHandChanged();

    private void Swap()
    {
        swapsAt = -1f;
        grip = wanted;
        ShowWeapon();
        HandPose rest = HandMoves.Rest(grip, HandMood.Calm);
        HandTrack draw = HandMoves.Work(grip, "Draw");
        motion.Place(draw.Sample(rest, rest, draw.Contact));
    }

    private void OnDamaged()
    {
        if (root == null) return;
        if (skills == null || !skills.Fury.IsActive) flash.Begin(BerneoxPalette.Ember);
        knockedAt = Time.time;
        knockSide = -knockSide;
        if (knockSide == 0f) knockSide = 1f;
    }

    private void OnFuryStarted()
    {
        if (root != null) flash.Hold(BerneoxPalette.Flame, 0.28f);
    }

    private void OnFuryEnded()
    {
        if (root != null) flash.End();
    }

    // ---- Every frame ----------------------------------------------------------------------------------

    private HandPose Rest()
    {
        if (movement.IsRiding)
        {
            HandPose pose = HandMoves.Rest(grip, HandMood.Hanging);
            if (!movement.IsClimbing) return pose;
            // One hand after the other up the ladder.
            float reach = Mathf.Sin(Time.time * Mathf.PI * 4f) * 0.09f;
            pose.Right += new System.Numerics.Vector3(0f, reach - 0.06f, 0f);
            pose.Left += new System.Numerics.Vector3(0f, -reach - 0.06f, 0f);
            return pose;
        }
        HandMood mood = movement.IsGrabbed ? HandMood.Struggling : movement.IsDodging ? HandMood.Rolling : movement.IsSprinting ? HandMood.Running
            : body.IsOnGuard ? HandMood.Ready : HandMood.Calm;
        return HandMoves.Rest(grip, mood, grip != HandGrip.Bow || HasArrows());
    }

    private static bool HasArrows() => SurvivalSession.Current.Backpack.GetAmount(ItemId.Arrow) > 0;

    private void LateUpdate()
    {
        if (Time.timeScale <= 0f) return;
        bool shown = PrototypeFollowCamera.ShowsHands;
        if (root == null)
        {
            if (!shown) return;
            Build();
        }
        if (root.gameObject.activeSelf != shown) root.gameObject.SetActive(shown);
        if (!shown) return;
        flash.Tick();
        if (swapsAt >= 0f && Time.time >= swapsAt) Swap();
        motion.Advance(Time.time, Time.deltaTime, Rest());
        HandPose pose = motion.Pose;
        HandLayout layout = HandLayout.Of(grip, pose);
        right.Put(layout.RightHand, layout.RightSleeve, pose.RightOpen, grip == HandGrip.Fists);
        left.Put(layout.LeftHand, layout.LeftSleeve, pose.LeftOpen, grip != HandGrip.Bow && pose.LeftFree >= 0.5f);
        if (grip != HandGrip.Fists) Set(weapons[(int)grip].transform, layout.Item);
        if (grip == HandGrip.Bow) Bend(layout, pose.Arrow);
        Sway();
    }

    /// <summary>The string goes from each end of the bow to the fingers.</summary>
    private void Bend(in HandLayout layout, HandArrow state)
    {
        Stretch(stringUp, layout.Notch, layout.Item.Point(0f, HandMoves.BowHalf, -HandMoves.StringBack));
        Stretch(stringDown, layout.Notch, layout.Item.Point(0f, -HandMoves.BowHalf, -HandMoves.StringBack));
        // The last arrow is on the string until it goes, although the backpack no longer has it.
        bool there = state != HandArrow.None && (Time.time < shotUntil || HasArrows());
        if (arrow.gameObject.activeSelf != there) arrow.gameObject.SetActive(there);
        if (there) Set(arrow, layout.Arrow);
    }

    private static void Stretch(Transform item, System.Numerics.Vector3 from, System.Numerics.Vector3 to)
    {
        System.Numerics.Vector3 way = to - from;
        Set(item, new HandPart(from, HandPose.Aim(way, System.Numerics.Vector3.UnitX)));
        item.localScale = new Vector3(1f, way.Length(), 1f);
    }

    /// <summary>Breath, steps, the weight that stays behind in a turn and the knock of a blow. Nothing of it for whoever asked for calm.</summary>
    private void Sway()
    {
        float gaze = view.Gaze, yaw = transform.eulerAngles.y, time = Mathf.Max(0.001f, Time.deltaTime);
        float turnX = Mathf.DeltaAngle(lastGaze, gaze) / time, turnY = Mathf.DeltaAngle(lastYaw, yaw) / time;
        lastGaze = gaze;
        lastYaw = yaw;
        if (BerneoxPreferences.ReducedMotion)
        {
            root.localPosition = Vector3.zero;
            root.localRotation = Quaternion.identity;
            swayX = swayY = 0f;
            return;
        }
        float ease = 1f - Mathf.Exp(-SwaySharpness * Time.deltaTime);
        swayX = Mathf.Lerp(swayX, Mathf.Clamp(-turnX * SwayShare, -MostSway, MostSway), ease);
        swayY = Mathf.Lerp(swayY, Mathf.Clamp(-turnY * SwayShare, -MostSway, MostSway), ease);
        float steps = view.StepsShare, breath = Mathf.Sin(Time.time * Mathf.PI * 2f / BreathSeconds) * BreathUp * (1f - steps);
        float knock = Mathf.Clamp01(1f - (Time.time - knockedAt) / KnockSeconds);
        knock *= knock;
        float shiver = movement.IsGrabbed ? Mathf.Sin(Time.time * 38f) * 0.006f : 0f;
        // Coming from the other view they rise from below.
        float rise = 1f - Mathf.Clamp01((view.Share - FirstPerson.HandsFrom) / (1f - FirstPerson.HandsFrom));
        root.localPosition = Size * new Vector3(FirstPerson.StepAside(view.Strides) * StepSide * steps + shiver + knock * knockSide * 0.02f,
            breath + FirstPerson.StepUp(view.Strides) * StepUp * steps - knock * 0.035f - rise * RiseMetres, -knock * 0.02f);
        root.localRotation = Quaternion.Euler(swayX + knock * 3f, swayY, knock * knockSide * 4f - swayY * 0.6f);
    }

    private static void Set(Transform item, in HandPart part)
    {
        item.localPosition = V(part.At);
        item.localRotation = new Quaternion(part.Turn.X, part.Turn.Y, part.Turn.Z, part.Turn.W);
    }

    private static Vector3 V(System.Numerics.Vector3 of) => new Vector3(of.X, of.Y, of.Z);
}
