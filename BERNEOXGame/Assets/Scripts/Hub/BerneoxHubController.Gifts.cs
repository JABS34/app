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
    private const float ChipHeight = 112f;

    private RectTransform chip, passChip;
    private Text chipLabel;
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
        chip = surface.rectTransform.Place(1f, 1f, -Margin, -18f, 150f + 34f * tickets.ToString().Length, ChipHeight);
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
        PassState pass = BerneoxPass.Current;
        Image surface = BerneoxUi.CreatePanel(parent, "Pase", theme.Raised.WithAlpha(0.86f), ChipHeight * 0.5f);
        passChip = surface.rectTransform.Place(1f, 1f, PassChipSide, -18f, 268f, ChipHeight);
        int waiting = BerneoxPass.Waiting;
        BerneoxUi.CreatePicture(surface.transform, "pass", waiting > 0).rectTransform.Place(0f, 0.5f, 18f, 0f, 84f, 84f);
        BerneoxUi.CreateText(surface.transform, "Level", "Nivel " + pass.Level, 42, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(18f, 50f, 110f, 14f);
        Image track = BerneoxUi.CreatePanel(surface.transform, "Track", theme.Selected, 6f);
        track.raycastTarget = false;
        track.rectTransform.Row(74f, 12f, 110f, 34f);
        Image fill = BerneoxUi.CreatePanel(track.transform, "Fill", theme.Highlight, 6f);
        fill.raycastTarget = false;
        fill.rectTransform.Fill();
        fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp(SeasonPass.ShareAt(pass.points), 0.06f, 1f), 1f);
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
            if (!leaving && gift == null) PassPage.Open(theme, sparks);
        }).Reaching();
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
        if (passChip != null) passChip.anchoredPosition = new Vector2(PassChipSide, passChip.anchoredPosition.y);
    }

    /// <summary>What has been won since the last time, once nothing else is moving.</summary>
    private IEnumerator OfferGifts(float delay)
    {
        while (SceneCurtain.IsBusy) yield return null;
        yield return new WaitForSecondsRealtime(delay);
        // Whoever has gone straight to the pass or to the shop finds it when they come out.
        while (TicketShop.IsOpen || PassPage.IsOpen) yield return null;
        if (leaving || gift != null || page != Page.Games) yield break;
        TicketStore.Report();
        List<TicketGift> gifts = PlayerProgress.PendingGifts(records, daily);
        if (gifts.Count > 0) gift = GiftPanel.Open(canvas, gifts, theme, Collect);
        // Here nothing is being played: if Google has to ask something about privacy, it does not cover a game.
        else RewardedAds.Prepare();
    }

    private void Collect(List<TicketGift> gifts, RectTransform source)
    {
        int before = BerneoxWallet.Current.Balance;
        counting = before;
        int more = PlayerProgress.Collect(gifts);
        gift = null;
        BerneoxSound.Play(Sfx.Gift, 0.8f, 0f);
        // That layer and this canvas measure the screen in the same units.
        Vector2 from = sparks.PlaceOf(source);
        sparks.Burst(from, theme.Highlight, 40, 1050f);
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
        private System.Action<List<TicketGift>, RectTransform> collect;

        public static GiftPanel Open(RectTransform parent, List<TicketGift> gifts, BerneoxTheme theme, System.Action<List<TicketGift>, RectTransform> collect)
        {
            int rows = Mathf.Min(gifts.Count, MostGiftRows), total = gifts.Sum(g => g.Tickets), hidden = gifts.Count - rows;
            float height = 620f + rows * 92f + (hidden > 0 ? 60f : 0f);
            RectTransform card = BerneoxUi.CreateDialog(parent, "Gifts", 900f, height, out GameObject root, theme.Raised);
            GiftPanel panel = root.AddComponent<GiftPanel>();
            panel.gifts = gifts;
            panel.collect = collect;

            // Behind the card, so that they only come out over it.
            panel.rays = BerneoxUi.CreateRect(root.transform, "Rays").Place(0.5f, 0.5f, 0f, height * 0.5f - 30f, 700f, 700f);
            panel.rays.SetSiblingIndex(0);
            for (int i = 0; i < Rays; i++)
            {
                RectTransform ray = BerneoxUi.CreateImage(panel.rays, "Ray", BerneoxUi.Soft, theme.Highlight.WithAlpha(i % 2 == 0 ? 0.5f : 0.3f)).rectTransform.Place(0.5f, 0.5f, 0f, 0f, 90f, 1100f);
                ray.localRotation = Quaternion.Euler(0f, 0f, i * 180f / Rays);
            }
            panel.pile = BerneoxUi.CreatePicture(card, total >= 3 ? "ticket_pile" : "ticket", true).rectTransform.Place(0.5f, 1f, 0f, 130f, 320f, 320f);

            BerneoxUi.CreateText(card, "Title", total == 1 ? "¡Un billete!" : "¡" + total + " billetes!", 104, theme.Text, TextAnchor.MiddleCenter, UiWeight.Display).rectTransform.Row(196f, 124f, 30f, 30f);
            float top = 336f;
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
            BerneoxUi.CreateText(card, "Use", "Cada billete sirve para seguir una partida que pierdas.", 36, theme.Dim, TextAnchor.MiddleCenter).rectTransform.Row(top + 6f, 52f, 40f, 40f);
            Button take = BerneoxUi.CreateButton(card, "Recoger", theme.Accent, theme.OnAccent, panel.Take, 54, 36f);
            ((RectTransform)take.transform).Row(top + 84f, 148f, 56f, 56f);
            ButtonShine.Add(take);
            UiMotion.Pop(card, 0f, 0.36f);
            UiMotion.Pop(panel.pile, 0.12f, 0.5f);
            return panel;
        }

        public void Take()
        {
            collect(gifts, pile);
            Destroy(gameObject);
        }

        private void Update()
        {
            if (!BerneoxPreferences.ReducedMotion) rays.Rotate(0f, 0f, -14f * Time.unscaledDeltaTime);
        }
    }
}
