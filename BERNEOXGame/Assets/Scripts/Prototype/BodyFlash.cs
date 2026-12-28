using UnityEngine;

/// <summary>Lights a whole body up for an instant, so that a blow is seen on whoever takes it.</summary>
public sealed class BodyFlash
{
    private const float Seconds = 0.14f;
    private const float Strength = 0.7f;
    // Through the eyes of the survivor a body fills the screen, and a white screen several times in a second tires and hurts.
    private const float StrengthInFirstPerson = 0.25f;
    private static readonly int FlashId = Shader.PropertyToID("_Flash");

    private MaterialPropertyBlock paint;
    private Renderer[] skins;
    private Color color;
    private float left;

    /// <summary>The body that lights up from now on.</summary>
    public void Wear(Component body)
    {
        skins = body.GetComponentsInChildren<Renderer>(true);
        End();
    }

    public void Begin(Color tone)
    {
        color = tone;
        left = 1f;
    }

    /// <summary>Stays lit, without blinking, until another call.</summary>
    public void Hold(Color tone, float amount)
    {
        left = 0f;
        Paint(tone, amount);
    }

    public void Tick()
    {
        if (left <= 0f) return;
        left -= Time.deltaTime / Seconds;
        if (left <= 0f) End();
        else Paint(color, left * (PrototypeFollowCamera.IsFirstPerson ? StrengthInFirstPerson : Strength));
    }

    public void End()
    {
        left = 0f;
        // Without its own values a body is drawn together with the others again.
        if (skins != null) foreach (Renderer skin in skins) skin.SetPropertyBlock(null);
    }

    private void Paint(Color tone, float amount)
    {
        // Unity does not allow it while the object that owns this is being built.
        if (paint == null) paint = new MaterialPropertyBlock();
        tone.a = amount;
        paint.SetColor(FlashId, tone);
        foreach (Renderer skin in skins) skin.SetPropertyBlock(paint);
    }
}
