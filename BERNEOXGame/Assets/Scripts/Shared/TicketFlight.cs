using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Billetes that go from one place to another, one after the other, each one with its own curve.</summary>
public sealed class TicketFlight : MonoBehaviour
{
    private const int Most = 12;
    private const float Seconds = 0.66f, Gap = 0.08f, Size = 118f;

    private RectTransform[] tickets;
    private Vector2 from, to;
    private float began;
    private int landed;
    private Action<float> arrived;

    /// <param name="layer">Covers the screen; the two places are measured from its middle.</param>
    /// <param name="arrived">Called with each one that gets there, with the share that has arrived already.</param>
    public static void Go(RectTransform layer, Vector2 from, Vector2 to, int count, Action<float> arrived)
    {
        if (BerneoxPreferences.ReducedMotion)
        {
            arrived(1f);
            return;
        }
        TicketFlight flight = BerneoxUi.CreateRect(layer, "Ticket Flight").Fill().gameObject.AddComponent<TicketFlight>();
        flight.from = from;
        flight.to = to;
        flight.arrived = arrived;
        flight.began = Time.unscaledTime;
        flight.tickets = new RectTransform[Mathf.Clamp(count, 1, Most)];
        for (int i = 0; i < flight.tickets.Length; i++)
        {
            Image ticket = BerneoxUi.CreatePicture(flight.transform, "ticket");
            ticket.raycastTarget = false;
            flight.tickets[i] = ticket.rectTransform.Place(0.5f, 0.5f, from.x, from.y, Size, Size);
        }
    }

    private void Update()
    {
        for (int i = 0; i < tickets.Length; i++)
        {
            if (tickets[i] == null) continue;
            float t = (Time.unscaledTime - began - i * Gap) / Seconds;
            if (t < 0f) continue;
            if (t >= 1f)
            {
                Destroy(tickets[i].gameObject);
                tickets[i] = null;
                landed++;
                BerneoxSound.Play(Sfx.Ticket, 0.5f, 0.05f);
                arrived((float)landed / tickets.Length);
                continue;
            }
            // First they open like a fan, then they all look for the same place.
            float side = (i % 2 == 0 ? 1f : -1f) * (90f + 46f * (i % 4));
            Vector2 way = (to - from).normalized, across = new Vector2(-way.y, way.x);
            tickets[i].anchoredPosition = from + (to - from) * (t * t * (1.7f * t - 0.7f)) + across * (Mathf.Sin(t * Mathf.PI) * side);
            tickets[i].localRotation = Quaternion.Euler(0f, 0f, side * 0.35f * (1f - t));
            tickets[i].localScale = Vector3.one * Mathf.Lerp(1f, 0.6f, t);
        }
        if (landed == tickets.Length) Destroy(gameObject);
    }
}
