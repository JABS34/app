using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Berneox.Pass;
using Berneox.Wallet;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The billetes on the start screen: how many there are, and the ones that have been won and wait to be collected.</summary>
public sealed partial class BerneoxHubController
{
    private const int MostGiftRows = 4;
    /// <summary>On a tablet it is still as big as a finger.</summary>
    private const float ChipHeight = 118f, ChipTop = -14f;

    /// <summary>Levels of the pass that its chip shows, with their share. Kept between scenes, to be seen climbing from there.</summary>
    private static float passShown = -1f;

    private RectTransform chip, passChip, passFill, passPicture;
    private Text chipLabel, passLabel;
    private GiftPanel gift;
    /// <summary>What the chip says while the billetes are still flying to it.</summary>
    private int? counting;
    /// <summary>The prizes of the pass that the badge has already announced.</summary>
    private int announced;

    /// <summary>How many there are. It opens their page.</summary>
    private void BuildChip(RectTransform parent)
    {
        int tickets = counting ?? BerneoxWallet.Current.Balance;
        Image surface = BerneoxUi.CreatePanel(parent, "Billetes", theme.Raised.WithAlpha(0.86f), ChipHeight * 0.5f);
        chip = surface.rectTransform.Place(1f, 1f, -Margin, ChipTop, 150f + 34f * tickets.ToString().Length, ChipHeight);
        BerneoxUi.CreatePicture(surface.transform, "ticket").rectTransform.Place(0f, 0.5f, 18f, 0f, 88f, 88f);
        chipLabel = BerneoxUi.CreateText(surface.transform, "Tickets", tickets.ToString(), 60, theme.Text, TextAnchor.MiddleRight, UiWeight.SemiBold);
        chipLabel.rectTransform.Fill(100f, 0f, 34f, 0f);
        BerneoxUi.MakeButton(surface, () =>
        {
            if (!leaving && gift == null) TicketShop.Open(theme, sparks);
        }).Reaching();
    }

    /// <summary>The level of the pass and how much of the next one is done. It opens its page, and says when something waits there.</summary>
    private void BuildPassChip(RectTransform parent)
    {
        if (passShown < 0f || BerneoxPreferences.ReducedMotion) passShown = PassGoal;
        Image surface = BerneoxUi.CreatePanel(parent, "Pase", theme.Raised.WithAlpha(0.86f), ChipHeight * 0.5f);
        passChip = surface.rectTransform.Place(1f, 1f, PassChipSide, ChipTop, 268f, ChipHeight);
        int waiting = BerneoxPass.Waiting;
        passPicture = BerneoxUi.CreatePicture(surface.transform, "pass", waiting > 0).rectTransform.Place(0f, 0.5f, 18f, 0f, 84f, 84f);
        passLabel = BerneoxUi.CreateText(surface.transform, "Level", string.Empty, 42, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold);
        passLabel.rectTransform.Row(21f, 50f, 110f, 14f);
        Image track = BerneoxUi.CreatePanel(surface.transform, "Track", theme.Selected, 6f);
        track.raycastTarget = false;
        track.rectTransform.Row(77f, 12f, 110f, 34f);
        Image fill = BerneoxUi.CreatePanel(track.transform, "Fill", theme.Highlight, 6f);
        fill.raycastTarget = false;
        passFill = fill.rectTransform.Fill();
        ShowPass();
        if (waiting > 0)
        {
            Image badge = BerneoxUi.CreateImage(surface.transform, "Badge", BerneoxUi.Circle, BerneoxPalette.Lantern);
            badge.rectTransform.Place(1f, 1f, 12f, 14f, 58f, 58f);
            BerneoxUi.CreateText(badge.transform, "Count", waiting.ToString(), 40, BerneoxPalette.Night, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Fill();
            if (waiting != announced) UiMotion.Pop(badge.rectTransform, 0.5f, 0.4f);
        }
        announced = waiting;
        BerneoxUi.MakeButton(surface, () =>
        {
            if (!leaving && gift == null) PassPage.Open(theme, sparks, PlayNow);
        }).Reaching();
    }

    private bool IsClimbing => passFill != null && passShown != PassGoal;
    private static float PassGoal => BerneoxPass.Current.Level + SeasonPass.ShareAt(BerneoxPass.Current.points) * 0.999f;

    private void ShowPass()
    {
        int level = Mathf.FloorToInt(passShown);
        passLabel.text = "Nivel " + Mathf.Min(level, SeasonPass.Levels);
        passFill.anchorMax = new Vector2(Mathf.Clamp(passShown - level, 0.06f, 1f), 1f);
    }

    /// <summary>What has been won in the game is seen going up here, once the lights of the missions have arrived.</summary>
    private void ClimbPass()
    {
        if (!IsClimbing || intro != null || IsCelebrating || SceneCurtain.IsBusy) return;
        float goal = PassGoal;
        int before = Mathf.FloorToInt(passShown);
        passShown = passShown > goal ? goal : Mathf.MoveTowards(passShown, goal, Mathf.Max(0.4f, (goal - passShown) * 4f) * Time.unscaledDeltaTime);
        int level = Mathf.FloorToInt(passShown);
        // The text is only written again when the level changes.
        if (level == before) passFill.anchorMax = new Vector2(Mathf.Clamp(passShown - level, 0.06f, 1f), 1f);
        else
        {
            ShowPass();
            UiMotion.Beat(passPicture, 0.3f, 0.3f);
            sparks.BurstOver(passPicture, theme.Highlight, 16, 560f);
        }
    }

    /// <summary>To the left of the billetes, whatever their number takes.</summary>
    private float PassChipSide => -Margin - chip.sizeDelta.x - 16f;

    private void RefreshPassChip()
    {
        // Under a page that covers it, it is drawn once, when it is seen again.
        if (passChip == null || !content.gameObject.activeSelf) return;
        Transform parent = passChip.parent;
        int place = passChip.GetSiblingIndex();
        Destroy(passChip.gameObject);
        BuildPassChip((RectTransform)parent);
        passChip.SetSiblingIndex(place);
    }

    private void RefreshChip()
    {
        if (chipLabel == null || counting.HasValue) return;
        ShowOnChip(BerneoxWallet.Current.Balance);
    }

    private void ShowOnChip(int tickets)
    {
        if (chipLabel == null) return;
        chipLabel.text = tickets.ToString();
        chip.sizeDelta = new Vector2(150f + 34f * chipLabel.text.Length, ChipHeight);
        KeepRight(chip, -Margin);
        if (passChip != null) KeepRight(passChip, PassChipSide);
    }

    /// <summary>Holds its right edge there, also after a heartbeat, which moves the point that holds it to its middle.</summary>
    private static void KeepRight(RectTransform rect, float side) =>
        rect.anchoredPosition = new Vector2(side - (1f - rect.pivot.x) * rect.sizeDelta.x, rect.anchoredPosition.y);

    /// <summary>What has been won since the last time, once nothing else is moving.</summary>
    private IEnumerator OfferGifts(float delay)
    {
        while (SceneCurtain.IsBusy) yield return null;
        if (missions != null) missions.Begin();
        yield return new WaitForSecondsRealtime(delay);
        // First the missions tick themselves and the pass goes up. Whoever has gone straight to another page finds it when they come out.
        while (IsCovered || IsCelebrating || IsClimbing) yield return null;
        if (leaving || gift != null || page != Page.Games) yield break;
        TicketStore.Report();
        List<TicketGift> gifts = PlayerProgress.PendingGifts(records, daily);
        List<Look> looks = PlayerProgress.PendingLooks(daily);
        if (gifts.Count > 0 || looks.Count > 0) gift = GiftPanel.Open(canvas, gifts, looks, theme, Collect);
        // Here nothing is being played: if Google has to ask something about privacy, it does not cover a game.
        else RewardedAds.Prepare();
    }

    private void Collect(List<TicketGift> gifts, List<Look> looks, RectTransform source)
    {
        int before = BerneoxWallet.Current.Balance;
        counting = before;
        int more = PlayerProgress.Collect(gifts, looks);
        gift = null;
        // A look is put on at once, and it ends the trial of another one of its kind.
        if (looks.Count > 0) RefreshNote();
        BerneoxSound.Play(Sfx.Gift, 0.8f, 0f);
        // That layer and this canvas measure the screen in the same units.
        Vector2 from = sparks.PlaceOf(source);
        sparks.Burst(from, looks.Count > 0 ? BerneoxPass.Sample(looks[0]) : theme.Highlight, 40, 1050f);
        if (more == 0)
        {
            counting = null;
            return;
        }
        TicketFlight.Go(canvas, from, chip == null ? Vector2.zero : sparks.PlaceOf(chip), more, share =>
        {
            counting = before + Mathf.RoundToInt(more * share);
            ShowOnChip(counting.Value);
            if (chip != null)
            {
                UiMotion.Beat(chip, 0.16f, 0.2f);
                sparks.BurstOver(chip, theme.Highlight, 7, 420f);
            }
            if (share < 1f) return;
            counting = null;
            RefreshChip();
            RewardedAds.Prepare();
        });
    }

    /// <summary>The card that says what has been won and why. It has one button, and closing it also collects.</summary>
    private sealed class GiftPanel : MonoBehaviour
    {
        private const int Rays = 9;

        private RectTransform rays;
        private RectTransform pile;
        private List<TicketGift> gifts;
        private List<Look> looks;
        private System.Action<List<TicketGift>, List<Look>, RectTransform> collect;

        public static GiftPanel Open(RectTransform parent, List<TicketGift> gifts, List<Look> looks, BerneoxTheme theme, System.Action<List<TicketGift>, List<Look>, RectTransform> collect)
        {
            int rows = Mathf.Min(gifts.Count, MostGiftRows), total = gifts.Sum(g => g.Tickets), hidden = gifts.Count - rows;
            float height = 620f + (rows + looks.Count) * 92f + (hidden > 0 ? 60f : 0f);
            RectTransform card = BerneoxUi.CreateDialog(parent, "Gifts", 900f, height, out GameObject root, theme.Raised);
            GiftPanel panel = root.AddComponent<GiftPanel>();
            panel.gifts = gifts;
            panel.looks = looks;
            panel.collect = collect;

            // Behind the card, so that they only come out over it.
            panel.rays = BerneoxUi.CreateRect(root.transform, "Rays").Place(0.5f, 0.5f, 0f, height * 0.5f - 30f, 700f, 700f);
            panel.rays.SetSiblingIndex(0);
            for (int i = 0; i < Rays; i++)
            {
                RectTransform ray = BerneoxUi.CreateImage(panel.rays, "Ray", BerneoxUi.Soft, theme.Highlight.WithAlpha(i % 2 == 0 ? 0.5f : 0.3f)).rectTransform.Place(0.5f, 0.5f, 0f, 0f, 90f, 1100f);
                ray.localRotation = Quaternion.Euler(0f, 0f, i * 180f / Rays);
            }
            Image drawn = BerneoxUi.CreatePicture(card, total >= 3 ? "ticket_pile" : total > 0 ? "ticket" : BerneoxPass.PictureOf(looks[0].Kind), true);
            if (total == 0) drawn.color = BerneoxPass.Sample(looks[0]);
            panel.pile = drawn.rectTransform.Place(0.5f, 1f, 0f, 130f, 320f, 320f);

            BerneoxUi.CreateText(card, "Title", total == 0 ? looks.Count == 1 ? "¡Un estilo!" : "¡" + looks.Count + " estilos!" : total == 1 ? "¡Un billete!" : "¡" + total + " billetes!", 104, theme.Text, TextAnchor.MiddleCenter, UiWeight.Display).rectTransform.Row(196f, 124f, 30f, 30f);
            float top = 336f;
            for (int i = 0; i < looks.Count; i++)
            {
                RectTransform row = BerneoxUi.CreateRect(card, "Look").Row(top, 84f, 56f, 56f);
                Image picture = BerneoxUi.CreatePicture(row, BerneoxPass.PictureOf(looks[i].Kind));
                picture.color = BerneoxPass.Sample(looks[i]);
                picture.rectTransform.Place(0f, 0.5f, 0f, 0f, 72f, 72f);
                BerneoxUi.CreateText(row, "Title", looks[i].Name, 42, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Fill(92f, 0f, 170f, 0f);
                BerneoxUi.CreateText(row, "Worth", "día " + DayTrail.StepOf(looks[i]), 42, theme.Highlight, TextAnchor.MiddleRight, UiWeight.SemiBold).rectTransform.Fill(600f, 0f, 0f, 0f);
                UiMotion.Arrive(row, 0f, -60f, 0.14f + 0.09f * i);
                top += 92f;
            }
            for (int i = 0; i < rows; i++)
            {
                TicketGift each = gifts[i];
                RectTransform row = BerneoxUi.CreateRect(card, "Reason").Row(top, 84f, 56f, 56f);
                bool drawing = each.Icon.StartsWith("pic_", System.StringComparison.Ordinal);
                BerneoxUi.CreateIcon(row, each.Icon, drawing ? Color.white : theme.Highlight).rectTransform.Place(0f, 0.5f, 0f, 0f, 68f, 68f);
                BerneoxUi.CreateText(row, "Title", each.Title, 42, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Fill(92f, 0f, 110f, 0f);
                BerneoxUi.CreateText(row, "Worth", "+" + each.Tickets, 50, theme.Highlight, TextAnchor.MiddleRight, UiWeight.SemiBold).rectTransform.Fill(600f, 0f, 0f, 0f);
                UiMotion.Arrive(row, 0f, -60f, 0.22f + 0.09f * i);
                top += 92f;
            }
            if (hidden > 0)
            {
                BerneoxUi.CreateText(card, "More", hidden == 1 ? "y 1 motivo más" : "y " + hidden + " motivos más", 38, theme.Dim, TextAnchor.MiddleCenter).rectTransform.Row(top, 52f, 56f, 56f);
                top += 60f;
            }
            BerneoxUi.CreateText(card, "Use", total == 0 ? "Te lo pones y te lo quitas en el pase, en «Estilos»." : "Cada billete sirve para seguir una partida que pierdas.", 36, theme.Dim, TextAnchor.MiddleCenter).rectTransform.Row(top + 6f, 52f, 40f, 40f);
            Button take = BerneoxUi.CreateButton(card, "Recoger", theme.Accent, theme.OnAccent, panel.Take, 54, 36f);
            ((RectTransform)take.transform).Row(top + 84f, 148f, 56f, 56f);
            ButtonShine.Add(take);
            UiMotion.Pop(card, 0f, 0.36f);
            UiMotion.Pop(panel.pile, 0.12f, 0.5f);
            return panel;
        }

        public void Take()
        {
            collect(gifts, looks, pile);
            Destroy(gameObject);
        }

        private void Update()
        {
            if (!BerneoxPreferences.ReducedMotion) rays.Rotate(0f, 0f, -14f * Time.unscaledDeltaTime);
        }
    }
}
