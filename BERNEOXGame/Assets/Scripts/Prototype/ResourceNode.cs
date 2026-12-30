using System.Collections;
using Berneox.Survival;
using UnityEngine;

/// <summary>A tree, rock, bush or wreck that is worked, gives its material and grows back later.</summary>
public sealed class ResourceNode : SurvivalInteractable
{
    private const float ClearDistance = 5f;

    private ItemId resource;
    private string verb;
    private int effort;
    private int minimumYield;
    private int maximumYield;
    private float respawnSeconds;
    private float reach;
    private bool topples;
    private Transform visuals;
    private string remains;
    private Transform depletedVisuals;
    private int effortLeft;
    private Vector3 restPosition;
    private Quaternion restRotation;
    private Vector3 restScale;
    private Coroutine motion;

    public ItemId Resource => resource;
    public override string Verb => verb;
    public override string Icon => HudFormat.Icon(resource);
    public override float InteractionRange => reach;
    public override float RepeatSeconds => HasGoodTool(SurvivalSession.Current) ? 0.45f : 0.6f;

    public override string GestureWith(ItemId? tool) => SurvivorMoves.Work(resource);
    public override ItemId? Tool => SurvivorMoves.ToolFor(resource);
    // The tree shakes when the axe gets there, not when the button is pressed.
    public override float ContactSeconds => SurvivorMoves.WorkContact;

    /// <param name="left">Optional model shown while the node grows back, such as a stump. It is made the first time it is needed.</param>
    public void Configure(ItemId item, string action, int work, int minimum, int maximum, float respawn,
        float interactionReach, Transform visualRoot, string left, bool fallsOver)
    {
        resource = item;
        verb = action;
        effort = work;
        effortLeft = work;
        minimumYield = minimum;
        maximumYield = maximum;
        respawnSeconds = respawn;
        reach = interactionReach;
        topples = fallsOver;
        visuals = visualRoot;
        restPosition = visuals.localPosition;
        restRotation = visuals.localRotation;
        restScale = visuals.localScale;
        remains = left;
    }

    public override void Interact(SurvivalSession session)
    {
        bool good = HasGoodTool(session);
        effortLeft -= good ? 2 : 1;
        BerneoxSound.Play(WorkSound, 0.75f, 0.1f);
        Vector3 side = session.Player.transform.position - transform.position;
        side.y = 0f;
        if (SurvivalParticles.Current != null)
            SurvivalParticles.Current.Chips(transform.position + side.normalized * 0.45f + Vector3.up * (topples ? 1.1f : 0.5f), resource);
        if (effortLeft > 0)
        {
            Play(session, Shake());
            return;
        }

        int amount = Random.Range(minimumYield, maximumYield + 1);
        if (good && (resource == ItemId.Wood || resource == ItemId.Stone)) amount *= 2;
        amount += session.Boons.ExtraGathered;
        if (!session.TryCollect(resource, amount))
        {
            effortLeft = 1;
            return;
        }

        enabled = false;
        session.ReportHarvest(transform.position);
        SetCollidersEnabled(false);
        if (depletedVisuals != null) depletedVisuals.gameObject.SetActive(true);
        else if (remains != null && BerneoxModels.TrySpawn(remains, transform, out GameObject left)) depletedVisuals = left.transform;
        if (topples)
        {
            BerneoxSound.PlayAt(Sfx.TreeFall, transform.position, 0.9f);
            Play(session, Topple(session.Player.transform.position));
        }
        else visuals.gameObject.SetActive(false);
        session.ScheduleRespawn(this, respawnSeconds);
    }

    public bool CanRespawn(Vector3 playerPosition)
    {
        Vector3 offset = playerPosition - transform.position;
        offset.y = 0f;
        return offset.sqrMagnitude > ClearDistance * ClearDistance;
    }

    public void Respawn(SurvivalSession session)
    {
        effortLeft = effort;
        if (depletedVisuals != null) depletedVisuals.gameObject.SetActive(false);
        visuals.gameObject.SetActive(true);
        SetCollidersEnabled(true);
        enabled = true;
        Play(session, Grow());
    }

    private Sfx WorkSound => resource == ItemId.Wood ? Sfx.Chop
        : resource == ItemId.Stone ? Sfx.Rock
        : resource == ItemId.Scrap ? Sfx.Metal
        : Sfx.Rustle;

    /// <summary>The simple tools always do; the ones made or found, and still whole, do it in half the time.</summary>
    private bool HasGoodTool(SurvivalSession session) => session != null && session.Backpack.HasUsableWeapon(Tool ?? ItemId.Knife);

    private void SetCollidersEnabled(bool value)
    {
        foreach (Collider item in GetComponentsInChildren<Collider>(true)) item.enabled = value;
    }

    private void Play(SurvivalSession session, IEnumerator routine)
    {
        // The session hosts the animation: this component is disabled while the node is depleted.
        if (motion != null) session.StopCoroutine(motion);
        ResetPose();
        motion = session.StartCoroutine(routine);
    }

    private void ResetPose()
    {
        visuals.localPosition = restPosition;
        visuals.localRotation = restRotation;
        visuals.localScale = restScale;
    }

    private IEnumerator Shake()
    {
        for (float time = 0f; time < 0.24f; time += Time.deltaTime)
        {
            float strength = (1f - time / 0.24f) * 0.06f;
            visuals.localPosition = restPosition + new Vector3(Mathf.Sin(time * 70f) * strength, 0f, Mathf.Cos(time * 58f) * strength);
            yield return null;
        }
        ResetPose();
    }

    private IEnumerator Topple(Vector3 pushedFrom)
    {
        Vector3 away = transform.position - pushedFrom;
        away.y = 0f;
        if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
        Vector3 axis = Vector3.Cross(Vector3.up, away.normalized);
        Quaternion start = visuals.rotation;
        for (float time = 0f; time < 0.95f; time += Time.deltaTime)
        {
            float t = time / 0.95f;
            visuals.rotation = Quaternion.AngleAxis(86f * t * t * t, axis) * start;
            yield return null;
        }
        if (SurvivalParticles.Current != null)
        {
            Vector3 crown = transform.position + away.normalized * 2.6f;
            SurvivalParticles.Current.Shed(crown);
            SurvivalParticles.Current.Dust(crown, 6, 1.6f);
        }
        PrototypeFollowCamera.Shake(0.09f);
        yield return new WaitForSeconds(0.35f);
        visuals.gameObject.SetActive(false);
        ResetPose();
    }

    private IEnumerator Grow()
    {
        for (float time = 0f; time < 0.7f; time += Time.deltaTime)
        {
            visuals.localScale = restScale * (1f - Mathf.Pow(1f - time / 0.7f, 3f));
            yield return null;
        }
        ResetPose();
    }
}
