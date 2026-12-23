using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Stands where the advertisement would be while there is no account of AdMob. It never appears in a version
/// for players, it says what it is, and it lets whoever develops try the two endings: seeing it all or leaving.
/// </summary>
public sealed class TestAd : MonoBehaviour
{
    private const float Seconds = 5f;

    private Action<RewardedAds.Result> done;
    private Text left;
    private Text leave;
    private RectTransform bar;
    private float time;

    public static void Show(Action<RewardedAds.Result> done)
    {
        bool wide = Screen.width > Screen.height;
        RectTransform canvas = BerneoxUi.CreateCanvas("Test Ad", wide ? new Vector2(1280f, 720f) : new Vector2(1080f, 1920f), 60);
        TestAd ad = canvas.gameObject.AddComponent<TestAd>();
        ad.done = done;
        ad.Build(canvas, wide ? 0.6f : 1f);
        AudioListener.pause = true;
    }

    private void Build(RectTransform canvas, float scale)
    {
        Image cover = BerneoxUi.CreateImage(canvas, "Cover", null, BerneoxPalette.Hex(0x101820));
        cover.raycastTarget = true;
        cover.rectTransform.Fill();
        RectTransform page = BerneoxUi.CreateRect(canvas, "Page").Place(0.5f, 0.5f, 0f, 0f, 900f, 1000f);
        page.localScale = new Vector3(scale, scale, 1f);
        BerneoxUi.CreateText(page, "Title", "Anuncio de prueba", 88, BerneoxPalette.Mist, TextAnchor.MiddleCenter, UiWeight.Display).rectTransform.Row(150f, 110f);
        BerneoxUi.CreateText(page, "Text", "Aquí irá un anuncio de AdMob cuando pongas tus identificadores. Esta página solo sale en las versiones de desarrollo.", 42, BerneoxPalette.Dim, TextAnchor.UpperCenter)
            .rectTransform.Row(280f, 180f, 40f, 40f);
        left = BerneoxUi.CreateText(page, "Left", string.Empty, 170, BerneoxPalette.Lantern, TextAnchor.MiddleCenter, UiWeight.Display);
        left.rectTransform.Row(480f, 200f);
        Image track = BerneoxUi.CreatePanel(page, "Track", BerneoxPalette.Raised, 8f);
        track.raycastTarget = false;
        track.rectTransform.Row(710f, 16f, 60f, 60f);
        Image fill = BerneoxUi.CreatePanel(track.transform, "Fill", BerneoxPalette.Lantern, 8f);
        fill.raycastTarget = false;
        bar = fill.rectTransform.Fill();
        Button exit = BerneoxUi.CreateButton(page, "Cerrar el anuncio", BerneoxPalette.Raised, BerneoxPalette.Mist, Leave, 44, 36f);
        ((RectTransform)exit.transform).Row(800f, 130f, 60f, 60f);
        leave = exit.GetComponentInChildren<Text>();
        Refresh();
    }

    private void Update()
    {
        if (time >= Seconds) return;
        time += Mathf.Min(0.1f, Time.unscaledDeltaTime);
        Refresh();
    }

    private void Refresh()
    {
        bool whole = time >= Seconds;
        left.text = whole ? "Listo" : Mathf.CeilToInt(Seconds - time).ToString();
        leave.text = whole ? "Volver a la partida" : "Salir sin premio";
        bar.anchorMax = new Vector2(Mathf.Clamp01(time / Seconds), 1f);
    }

    /// <summary>Also when its scene is left with the back key.</summary>
    private void OnDestroy() => AudioListener.pause = false;

    private void Leave()
    {
        AudioListener.pause = false;
        Destroy(gameObject);
        done(time >= Seconds ? RewardedAds.Result.Seen : RewardedAds.Result.Closed);
    }
}
