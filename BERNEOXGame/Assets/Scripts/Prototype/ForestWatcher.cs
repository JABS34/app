using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;

/// <summary>
/// Somebody very tall stands between the trees and looks. It never comes closer, cannot be touched and
/// does no harm: it is gone as soon as the survivor walks towards it, stares for too long or looks away.
/// </summary>
public sealed class ForestWatcher : MonoBehaviour
{
    private const string Model = "Omen_Watcher";
    private const float Nearest = 11f, Farthest = 16f, ShyDistance = 7.5f;
    private const float LongestStay = 15f, LongestStare = 2.4f, LeaveSeconds = 0.4f, UnfoldSeconds = 1.3f;
    // It is noticed when it is this close to the middle of what is seen.
    private const float Noticed = 0.9f;
    private const float AloneDistance = 10f, StingGap = 25f;
    private const float Height = 2.4f, CrownRadius = 2.2f;
    private const int Attempts = 36;
    // Where the sockets of the skull are, from its feet.
    private static readonly Vector3 Sockets = new Vector3(0.115f, 2.79f, 0.3f);
    private static readonly Color EyeColor = BerneoxPalette.Hex(0xDCE9F2);

    private readonly List<Vector3> hides = new List<Vector3>();
    private ForestDread dread;
    private Transform view, body;
    private float nextVisit, cameAt, leftAt, stared, nextSting;
    private bool here, seen, unfolds;

    /// <summary>True while it stands somewhere, whether or not anybody has seen it.</summary>
    public bool IsHere => here;

    public void Build(SurvivalWorld world, ForestDread fears, IReadOnlyList<Spot> trees)
    {
        dread = fears;
        foreach (Spot tree in trees) hides.Add(new Vector3(tree.X, 0f, tree.Z));
        nextVisit = Time.time + Random.Range(24f, 38f);
        // It is needed late, so it comes after everything that can be seen from the beginning.
        world.Later(ForestPlan.Border, () =>
        {
            if (!BerneoxModels.TrySpawn(Model, transform, out GameObject model)) return;
            body = model.transform;
            model.SetActive(false);
        });
    }

    private void Update()
    {
        SurvivalSession session = SurvivalSession.Current;
        if (session == null || body == null || Time.deltaTime <= 0f) return;
        if (view == null && Camera.main != null) view = Camera.main.transform;
        if (view == null) return;
        Vector3 player = session.Player.transform.position;
        player.y = 0f;
        if (here) Look(session, player);
        else if (Time.time >= nextVisit) Come(session, player);
    }

    private void Come(SurvivalSession session, Vector3 player)
    {
        nextVisit = Time.time + 2f;
        if (!session.Player.IsAlive || HasCompany(session, player)) return;
        for (int attempt = 0; attempt < Attempts; attempt++)
        {
            // Beside a tree if there is one in a good place, and if not in the open.
            Vector3 way = attempt < Attempts / 2 ? hides[Random.Range(0, hides.Count)] - player
                : Quaternion.Euler(0f, Random.Range(-60f, 60f), 0f) * new Vector3(view.forward.x, 0f, view.forward.z).normalized * Random.Range(Nearest, Farthest);
            float distance = way.magnitude;
            if (distance < Nearest || distance > Farthest) continue;
            way /= distance;
            float ahead = Vector3.Dot(view.forward, way);
            // At one side of what is seen, or just out of it: it has to be found.
            if (ahead < 0.35f || ahead > 0.94f) continue;
            // Beside the trunk and on this side of it, so that the crown does not cover it.
            Vector3 place = player + way * (distance - 0.9f) + Vector3.Cross(Vector3.up, way) * (Random.value < 0.5f ? -1.1f : 1.1f);
            if (!SurvivalWorld.IsInside(place) || !SurvivalWorld.Current.Ways.IsFree(place.x, place.z) || IsCovered(player, place)) continue;
            here = true;
            seen = false;
            stared = 0f;
            leftAt = 0f;
            cameAt = Time.time;
            unfolds = SceneryView.Sees(place + Vector3.up * Height, 1f);
            place = ForestGround.Floor(place);
            body.SetPositionAndRotation(place, Quaternion.LookRotation(new Vector3(player.x - place.x, 0f, player.z - place.z)));
            body.localScale = Vector3.one;
            body.gameObject.SetActive(true);
            Show(player);
            return;
        }
    }

    /// <summary>True when another tree stands in between.</summary>
    private bool IsCovered(Vector3 player, Vector3 place)
    {
        Vector3 way = place - player;
        float distance = way.magnitude;
        way /= distance;
        foreach (Vector3 tree in hides)
        {
            Vector3 offset = tree - player;
            float along = Vector3.Dot(offset, way);
            if (along > -5f && along < distance - 0.2f && (offset - way * along).sqrMagnitude < CrownRadius * CrownRadius) return true;
        }
        return false;
    }

    private void Look(SurvivalSession session, Vector3 player)
    {
        Vector3 head = body.position + Vector3.up * Height, way = head - view.position;
        bool inSight = SceneryView.Sees(head, 1f);
        if (leftAt > 0f)
        {
            if (!inSight || Time.time >= leftAt + LeaveSeconds) Go(session);
            else Show(player);
            return;
        }
        if (inSight && Vector3.Dot(view.forward, way.normalized) > Noticed)
        {
            if (!seen) Notice();
            stared += Time.deltaTime;
        }
        bool feelsSeen = (ForestGround.Floor(player) - body.position).sqrMagnitude < ShyDistance * ShyDistance || stared > LongestStare || HasCompany(session, player);
        if (seen && !inSight || !inSight && Time.time > cameAt + LongestStay) { Go(session); return; }
        if (feelsSeen || Time.time > cameAt + LongestStay)
        {
            if (BerneoxPreferences.ReducedMotion) { Go(session); return; }
            leftAt = Time.time;
            BerneoxSound.PlayAt(Sfx.Whisper, body.position, 0.9f, 0.05f);
            SurvivalParticles.Current?.Dust(body.position + Vector3.up * 0.6f, 9, 0.75f);
        }
        Show(player);
    }

    private void Notice()
    {
        seen = true;
        dread.FailLamps();
        if (Time.time < nextSting) return;
        nextSting = Time.time + StingGap;
        BerneoxSound.Play(Sfx.Sting, Mathf.Lerp(0.34f, 0.5f, ForestSky.Night), 0.03f);
    }

    /// <summary>It turns with the survivor, unfolds when it comes and folds like smoke when it goes.</summary>
    private void Show(Vector3 player)
    {
        Vector3 way = player - body.position;
        way.y = 0f;
        body.rotation = Quaternion.LookRotation(way);
        float wide = 1f, tall = 1f;
        if (!BerneoxPreferences.ReducedMotion)
        {
            if (unfolds) wide = Mathf.SmoothStep(0f, 1f, (Time.time - cameAt) / UnfoldSeconds);
            if (leftAt > 0f)
            {
                float t = (Time.time - leftAt) / LeaveSeconds;
                wide *= 1f - t * t;
                tall = 1f + 0.12f * t;
            }
            tall *= 1f + 0.008f * Mathf.Sin(Time.time * 1.7f);
        }
        body.localScale = new Vector3(Mathf.Max(0.02f, wide), tall, Mathf.Max(0.02f, wide));
        float open = Mathf.Clamp01((ForestSky.Night - 0.2f) * 2.5f) * wide;
        if (open <= 0f || SurvivalParticles.Current == null) return;
        SurvivalParticles.Current.Eye(body.TransformPoint(Sockets), 0.05f, EyeColor, open);
        SurvivalParticles.Current.Eye(body.TransformPoint(new Vector3(-Sockets.x, Sockets.y, Sockets.z)), 0.05f, EyeColor, open);
    }

    private void Go(SurvivalSession session)
    {
        here = false;
        body.gameObject.SetActive(false);
        bool dark = ForestSky.Night > 0.35f;
        nextVisit = Time.time + (session.Horde.HordeActive ? Random.Range(24f, 42f) : dark ? Random.Range(9f, 18f) : Random.Range(26f, 48f));
    }

    private static bool HasCompany(SurvivalSession session, Vector3 player)
    {
        foreach (PrototypeZombieEnemy zombie in session.Horde.ActiveZombies)
            if ((zombie.transform.position - player).sqrMagnitude < AloneDistance * AloneDistance) return true;
        return false;
    }
}
