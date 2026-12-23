using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dozens of windows and lanterns share a few real lights: the ones closest to the survivor are lit,
/// brighter as the night falls, and fade when they are left behind.
/// </summary>
public sealed class ForestLamps : MonoBehaviour
{
    private const int LitAtOnce = 6;
    private const float ChooseInterval = 0.35f;
    private const float Reach = 30f;
    private const float FadeSpeed = 2.5f;
    private const float DayPower = 0.25f;

    private readonly List<Lamp> lamps = new List<Lamp>();
    private readonly Light[] lights = new Light[LitAtOnce];
    private readonly Lamp[] owners = new Lamp[LitAtOnce];
    private readonly List<Lamp> nearest = new List<Lamp>();
    private Vector3 center;
    private float nextChoice;

    private void Awake()
    {
        for (int i = 0; i < lights.Length; i++)
        {
            lights[i] = new GameObject("Lamp light").AddComponent<Light>();
            lights[i].transform.SetParent(transform, false);
            lights[i].type = LightType.Point;
            lights[i].shadows = LightShadows.None;
            lights[i].enabled = false;
        }
    }

    public void Add(Vector3 position, string tone, float radius, float power) =>
        lamps.Add(new Lamp { Position = position, Color = ToneColor(tone), Radius = radius, Power = power, Phase = lamps.Count * 2.7f });

    /// <summary>The campfire is lit by day too, moves more and never gives up its light when it is close.</summary>
    public void AddFire(Vector3 position) =>
        lamps.Add(new Lamp { Position = position, Color = ToneColor("ember"), Radius = 12f, Power = 3.4f, IsFire = true });

    private void Update()
    {
        SurvivalSession session = SurvivalSession.Current;
        if (session == null) return;
        if (Time.time >= nextChoice)
        {
            nextChoice = Time.time + ChooseInterval;
            center = session.Player.transform.position;
            Choose();
        }
        float night = ForestSky.Night;
        float time = BerneoxPreferences.ReducedMotion ? 0f : Time.time;
        for (int i = 0; i < lights.Length; i++)
        {
            Lamp lamp = owners[i];
            if (lamp == null) continue;
            bool wanted = nearest.Contains(lamp);
            lamp.Level = Mathf.MoveTowards(lamp.Level, wanted ? 1f : 0f, FadeSpeed * Time.deltaTime);
            if (!wanted && lamp.Level <= 0f)
            {
                owners[i] = null;
                lights[i].enabled = false;
                continue;
            }
            // A lamp that lights nothing on the screen rests, and is as bright as it was when it is looked at again.
            bool seen = SceneryView.Sees(lamp.Position, lamp.Radius);
            if (lights[i].enabled != seen) lights[i].enabled = seen;
            if (!seen) continue;
            float flicker = lamp.IsFire ? 0.78f + 0.44f * Mathf.PerlinNoise(time * 6.5f, 0.4f) : 0.92f + 0.12f * Mathf.PerlinNoise(time * 1.8f, lamp.Phase);
            lights[i].intensity = lamp.Power * lamp.Level * flicker * Mathf.Lerp(lamp.IsFire ? 0.7f : DayPower, 1f, night) * (lamp.IsFire ? 1f : ForestDread.LampPower);
        }
    }

    private void Choose()
    {
        nearest.Clear();
        foreach (Lamp lamp in lamps)
        {
            lamp.Distance = (lamp.Position - center).sqrMagnitude * (lamp.IsFire ? 0.3f : 1f);
            if (lamp.Distance > Reach * Reach) continue;
            int place = nearest.Count;
            while (place > 0 && nearest[place - 1].Distance > lamp.Distance) place--;
            if (place >= LitAtOnce) continue;
            nearest.Insert(place, lamp);
            if (nearest.Count > LitAtOnce) nearest.RemoveAt(LitAtOnce);
        }
        foreach (Lamp lamp in nearest)
        {
            if (System.Array.IndexOf(owners, lamp) >= 0) continue;
            int free = System.Array.IndexOf(owners, null);
            // Another lamp is still fading; this one gets its light at the next choice.
            if (free < 0) return;
            owners[free] = lamp;
            lamp.Level = 0f;
            lights[free].transform.position = lamp.Position;
            lights[free].color = lamp.Color;
            lights[free].range = lamp.Radius;
            lights[free].intensity = 0f;
            lights[free].enabled = true;
        }
    }

    private static Color ToneColor(string tone)
    {
        switch (tone)
        {
            case "cold": return BerneoxPalette.Hex(0x9FD6FF);
            case "violet": return BerneoxPalette.Hex(0xB48CFF);
            case "green": return BerneoxPalette.Hex(0x86F0A2);
            case "ember": return BerneoxPalette.Hex(0xFF8A45);
            default: return BerneoxPalette.Hex(0xFFC27A);
        }
    }

    private sealed class Lamp
    {
        public Vector3 Position;
        public Color Color;
        public float Radius;
        public float Power;
        public float Phase;
        public float Level;
        public float Distance;
        public bool IsFire;
    }
}
