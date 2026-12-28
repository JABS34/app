using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A drawing that moves in its own way: the gear turns, the lantern swings, the owl hops. It answers when
/// it is touched, and the chosen one also moves a little by itself.
/// </summary>
public sealed class LiveIcon : MonoBehaviour
{
    private enum Way { Beat, Spin, Swing, Hop, Flip, Nudge, Flicker, Shiver, Turn, Open }

    private const float Seconds = 0.62f;

    private static readonly Dictionary<string, Way> Ways = new Dictionary<string, Way>
    {
        { "gear", Way.Spin }, { "rotate", Way.Spin }, { "clock", Way.Turn }, { "trophy", Way.Swing }, { "play", Way.Nudge }, { "next", Way.Nudge }, { "back", Way.Nudge },
        { "fire", Way.Flicker }, { "heart", Way.Beat }, { "moon", Way.Swing }, { "boss", Way.Shiver }, { "attack", Way.Turn }, { "backpack", Way.Hop },
        { "pic_zombie", Way.Shiver }, { "pic_piano", Way.Hop }, { "pic_memory", Way.Flip }, { "pic_trivia", Way.Hop }, { "pic_choices", Way.Open },
        { "pic_topic_viajes", Way.Spin }, { "pic_topic_imposibles", Way.Flip }, { "pic_topic_superpoderes", Way.Shiver }, { "pic_topic_comida", Way.Swing }, { "pic_topic_vida", Way.Hop },
        { "pic_flame", Way.Flicker }, { "pic_bell", Way.Swing }, { "pic_umbrella", Way.Swing }, { "pic_leaf", Way.Swing }, { "pic_key", Way.Swing }, { "pic_moon", Way.Swing },
        { "pic_star", Way.Hop }, { "pic_mushroom", Way.Hop }, { "pic_cat", Way.Hop }, { "pic_fish", Way.Nudge }, { "pic_cloud", Way.Nudge }, { "pic_bolt", Way.Shiver }, { "pic_medal_won", Way.Flip },
        { "pic_heart", Way.Beat }, { "pic_ticket", Way.Hop }, { "pic_ticket_pile", Way.Hop }
    };

    private RectTransform rect;
    private Way way;
    private float started = -10f;
    private float phase;
    private bool alive;

    private void Awake()
    {
        rect = (RectTransform)transform;
        phase = Random.value * 6.28f;
        enabled = alive && !BerneoxPreferences.ReducedMotion;
    }

    /// <summary>Gives its movement to a drawing that already exists.</summary>
    /// <param name="alive">It also moves without being touched.</param>
    public static LiveIcon Add(Image image, string icon, bool alive = false)
    {
        LiveIcon live = image.gameObject.AddComponent<LiveIcon>();
        live.way = Ways.TryGetValue(icon, out Way way) ? way : Way.Beat;
        live.IsAlive = alive;
        return live;
    }

    /// <summary>Whether it also moves without being touched.</summary>
    public bool IsAlive
    {
        set
        {
            alive = value;
            if (!value || BerneoxPreferences.ReducedMotion) return;
            enabled = true;
            // It changes in every frame: on its own, Unity does not join the whole page again each time.
            if (GetComponent<Canvas>() == null) ((RectTransform)transform).Apart();
        }
    }

    public void Play()
    {
        if (BerneoxPreferences.ReducedMotion) return;
        started = Time.unscaledTime;
        enabled = true;
    }

    private void Update()
    {
        float now = Time.unscaledTime, t = (now - started) / Seconds;
        bool playing = t < 1f;
        if (!playing && !alive)
        {
            Rest();
            enabled = false;
            return;
        }
        rect.TurnFromMiddle();
        float strength = playing ? 1f - t : 0f, wave = now * 2.1f + phase;
        float turn = 0f, wide = 1f, tall = 1f;
        switch (way)
        {
            case Way.Spin:
                turn = -200f * (playing ? 1f - strength * strength * strength : 0f) - (alive ? now * 14f % 360f : 0f);
                break;
            case Way.Swing:
                turn = Mathf.Sin(t * 14f) * 20f * strength + (alive ? Mathf.Sin(wave) * 5f : 0f);
                break;
            case Way.Hop:
                float jump = playing ? Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f)) * strength : 0f, breath = alive ? Mathf.Sin(wave) * 0.025f : 0f;
                wide = 1f - jump * 0.16f - breath;
                tall = 1f + jump * 0.26f + breath;
                break;
            case Way.Flip:
                wide = playing ? Mathf.Abs(Mathf.Cos(t * Mathf.PI * 2f)) : alive ? 1f - 0.1f * Mathf.Max(0f, Mathf.Sin(wave)) : 1f;
                break;
            case Way.Nudge:
                wide = tall = 1f + Mathf.Sin(t * Mathf.PI) * (playing ? 0.24f : 0f);
                break;
            case Way.Flicker:
                tall = 1f + 0.09f * Mathf.Sin(wave * 3.1f) * (alive || playing ? 1f : 0f) + 0.3f * strength * Mathf.Sin(t * 9f);
                wide = 1f - 0.05f * Mathf.Sin(wave * 2.3f);
                break;
            case Way.Shiver:
                turn = Mathf.Sin(t * 44f) * 11f * strength + (alive ? Mathf.Sin(wave * 0.8f) * 3f : 0f);
                wide = tall = 1f + 0.16f * strength;
                break;
            case Way.Turn:
                turn = -360f * (playing ? Mathf.SmoothStep(0f, 1f, t) : 0f);
                break;
            case Way.Open:
                wide = 1f + 0.28f * Mathf.Sin(t * Mathf.PI) * (playing ? 1f : 0f) + (alive ? 0.03f * Mathf.Sin(wave) : 0f);
                tall = 1f + 0.08f * strength;
                break;
            default:
                wide = tall = 1f + 0.2f * Mathf.Sin(t * 9f) * strength + (alive ? 0.035f * Mathf.Sin(wave) : 0f);
                break;
        }
        rect.localRotation = Quaternion.Euler(0f, 0f, turn);
        rect.localScale = new Vector3(wide, tall, 1f);
    }

    private void Rest()
    {
        rect.localRotation = Quaternion.identity;
        rect.localScale = Vector3.one;
    }

    private void OnDisable()
    {
        if (rect != null) Rest();
    }
}
