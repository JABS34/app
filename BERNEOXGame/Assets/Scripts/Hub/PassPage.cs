using System;
using System.Collections.Generic;
using System.Linq;
using Berneox.Account;
using Berneox.Pass;
using Berneox.Wallet;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The page of the pass: what each level gives, the looks to wear and how to go up. Everything is in sight from
/// the first day, the golden way included, and nothing in it hurries anybody.
/// </summary>
public sealed class PassPage : MonoBehaviour
{
    private const float Margin = 56f;
    private const float BodyTop = 536f;
    private const float RowHeight = 186f, TileHeight = 164f;
    private const float ActionHeight = 146f;
    private const float Cell = 138f;
    private const int PerLine = 7;

    private enum Tab { Rewards, Looks, Points }

    private static readonly string[] KindNames = { "Teclas del piano", "Cartas de Memory", "Chaqueta", "Hoguera" };

    private static PassPage open;

    private BerneoxTheme theme;
    private UiSparks sparks;
    private RectTransform canvas, safe, page, bar, body;
    private RecycledList list;
    /// <summary>The two cards that open over the page, never both at once: the golden way, and a look that is not theirs yet.</summary>
    private GameObject offer, fitting;
    private Action<string> play;
    private Tab tab = Tab.Rewards;
    private float shown = -1f, scrolled = float.NaN;
    private bool askingGoogle, drawing;
    private Text collecting;
    /// <summary>What the page was drawn with.</summary>
    private (int Points, bool Shows, bool Owns) drawn;
    private string accountNote;

    public static bool IsOpen => open != null;

    /// <param name="play">Goes straight into a game, to see there a look that is being tried.</param>
    /// <param name="atLooks">It opens where the looks are chosen.</param>
    public static void Open(BerneoxTheme theme, UiSparks sparks, Action<string> play, bool atLooks = false)
    {
        if (open != null) return;
        RectTransform canvas = BerneoxUi.CreateCanvas("Pass Page", new Vector2(1080f, 1920f), 15);
        open = canvas.gameObject.AddComponent<PassPage>();
        open.canvas = canvas;
        open.theme = theme;
        open.sparks = sparks;
        open.play = play;
        if (atLooks) open.tab = Tab.Looks;
        Image cover = BerneoxUi.CreateImage(canvas, "Cover", null, theme.Background);
        cover.raycastTarget = true;
        cover.rectTransform.Fill();
        BerneoxUi.CreateImage(canvas, "Light", BerneoxUi.Soft, BerneoxPalette.Hex(0x7C53DB).WithAlpha(BerneoxPreferences.DarkTheme ? 0.34f : 0.3f)).rectTransform.Place(0f, 1f, -420f, 420f, 1500f, 1500f);
        BerneoxUi.CreateImage(canvas, "Warm Light", BerneoxUi.Soft, BerneoxPalette.Flame.WithAlpha(BerneoxPreferences.DarkTheme ? 0.18f : 0.24f)).rectTransform.Place(1f, 0f, 520f, -420f, 1400f, 1400f);
        UiGrain.Add(canvas, theme.Text);
        open.safe = BerneoxUi.CreateSafeArea(canvas);
        open.Draw();
        for (int i = 0; i < open.page.childCount; i++) UiMotion.Arrive((RectTransform)open.page.GetChild(i), 0f, -90f, 0.03f + 0.04f * i);
        TicketStore.Changed += open.Hear;
        TicketStore.PassBought += open.CelebrateGold;
        TicketStore.Open();
    }

    /// <summary>One step back: first the card that is over the page, and then the page.</summary>
    /// <returns>False when it was not open.</returns>
    public static bool Close()
    {
        if (open == null) return false;
        if (open.offer != null || open.fitting != null)
        {
            open.CloseCards();
            return true;
        }
        Destroy(open.gameObject);
        open = null;
        return true;
    }

    private void CloseCards()
    {
        if (offer != null) Destroy(offer);
        if (fitting != null) Destroy(fitting);
        offer = fitting = null;
    }

    private void OnDestroy()
    {
        TicketStore.Changed -= Hear;
        TicketStore.PassBought -= CelebrateGold;
        if (open == this) open = null;
    }

    private void Update()
    {
        if (bar == null) return;
        float goal = SeasonPass.LevelAt(BerneoxPass.Current.points) + SeasonPass.ShareAt(BerneoxPass.Current.points) * 0.999f;
        if (shown == goal) return;
        // It is seen filling up, level by level, but never makes anybody wait.
        shown = shown < 0f || BerneoxPreferences.ReducedMotion ? goal : Mathf.MoveTowards(shown, goal, Mathf.Max(0.5f, (goal - shown) * 3f) * Time.unscaledDeltaTime);
        bar.anchorMax = new Vector2(Mathf.Clamp(BerneoxPass.Current.Level >= SeasonPass.Levels ? 1f : shown % 1f, 0.02f, 1f), 1f);
    }

    // ---- Structure -----------------------------------------------------------------------

    private static (int, bool, bool) Now => (BerneoxPass.Current.points, BerneoxPass.ShowsGold, BerneoxPass.OwnsGold);

    /// <summary>Google Play has said something. Prices and waits are only seen in the offer, so the page is left alone.</summary>
    private void Hear()
    {
        if (drawing) return;
        if (drawn != Now) Draw();
        else if (offer != null) DrawOffer();
    }

    private void Draw()
    {
        // Something that is drawn may announce a change that would draw everything again.
        if (drawing) return;
        drawing = true;
        drawn = Now;
        if (list != null) scrolled = list.Position;
        if (page != null) Destroy(page.gameObject);
        list = null;
        page = BerneoxUi.CreateRect(safe, "Page").Fill();
        Button back = BerneoxUi.MakeButton(BerneoxUi.CreateDisc(page, "Cerrar pase", "back", theme.Raised, theme.Text), () => Close()).Reaching();
        ((RectTransform)back.transform).Place(0f, 1f, Margin - 8f, -30f, 112f, 112f);
        BerneoxUi.CreateText(page, "Title", SeasonPass.Name, 84, theme.Text, TextAnchor.MiddleLeft, UiWeight.Display).rectTransform.Row(24f, 124f, 200f, Margin);
        AddLevel();
        AddTabs();
        body = null;
        DrawBody();
        if (offer != null) DrawOffer();
        drawing = false;
    }

    /// <summary>What is under the tabs.</summary>
    private void DrawBody()
    {
        if (body != null) Destroy(body.gameObject);
        body = BerneoxUi.CreateRect(page, "Body").Fill(0f, BodyTop, 0f, 0f);
        collecting = null;
        if (tab == Tab.Rewards) AddRewards();
        else if (tab == Tab.Looks) AddLooks();
        else AddPoints();
    }

    private void AddLevel()
    {
        PassState pass = BerneoxPass.Current;
        int level = pass.Level;
        Image panel = BerneoxUi.CreatePanel(page, "Level", theme.Raised.WithAlpha(0.88f), 40f);
        panel.raycastTarget = false;
        panel.rectTransform.Row(168f, 196f, Margin, Margin);
        BerneoxUi.CreatePicture(panel.transform, "pass", true).rectTransform.Place(0f, 0.5f, 26f, 0f, 150f, 150f);
        BerneoxUi.CreateText(panel.transform, "Name", "Nivel " + level, 70, theme.Text, TextAnchor.MiddleLeft, UiWeight.Display).rectTransform.Row(20f, 80f, 204f, 280f);
        BerneoxUi.CreateText(panel.transform, "Of", "de " + SeasonPass.Levels, 40, theme.Dim, TextAnchor.MiddleRight, UiWeight.SemiBold).rectTransform.Row(20f, 80f, 600f, 36f);
        int left = SeasonPass.PointsFor(level + 1) - pass.points;
        BerneoxUi.CreateText(panel.transform, "Left", level == SeasonPass.Levels ? "Lo has completado entero" : left == 1 ? "Falta 1 punto para el siguiente" : "Faltan " + left + " puntos para el siguiente", 40, theme.Dim)
            .rectTransform.Row(96f, 50f, 204f, 30f);
        Image track = BerneoxUi.CreatePanel(panel.transform, "Track", theme.Selected, 8f);
        track.raycastTarget = false;
        track.rectTransform.Row(156f, 16f, 204f, 36f);
        Image fill = BerneoxUi.CreatePanel(track.transform, "Fill", theme.Gold, 8f);
        fill.raycastTarget = false;
        bar = fill.rectTransform.Fill();
        bar.anchorMax = new Vector2(Mathf.Clamp(level == SeasonPass.Levels ? 1f : SeasonPass.ShareAt(pass.points), 0.02f, 1f), 1f);
    }

    private void AddTabs()
    {
        RectTransform row = BerneoxUi.CreateRect(page, "Tabs").Row(384f, 126f, Margin, Margin);
        string[] names = { "Premios", "Estilos", "Cómo subir" };
        for (int i = 0; i < names.Length; i++)
        {
            Tab each = (Tab)i;
            bool active = each == tab;
            Image chip = BerneoxUi.CreatePanel(row, names[i], active ? theme.Selected : theme.Raised.WithAlpha(0.7f), 63f);
            chip.rectTransform.Column(i, names.Length, 16f);
            BerneoxUi.CreateText(chip.transform, "Name", names[i], 42, active ? theme.Text : theme.Dim, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Fill();
            if (active) BerneoxUi.CreatePanel(chip.transform, "Here", theme.Gold, 4f).rectTransform.Place(0.5f, 0f, 0f, 8f, 56f, 8f);
            BerneoxUi.MakeButton(chip, () =>
            {
                if (each == tab) return;
                tab = each;
                Draw();
            }).Reaching(8f);
        }
    }

    // ---- What each level gives -----------------------------------------------------------

    private void AddRewards()
    {
        bool gold = BerneoxPass.ShowsGold, owned = BerneoxPass.OwnsGold;
        int waiting = BerneoxPass.Waiting;
        if (gold)
        {
            BerneoxUi.CreateText(body, "Free", "Para todos", 40, theme.Dim, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Place(0f, 1f, Margin, 0f, 404f, 56f);
            Text golden = BerneoxUi.CreateText(body, "Gold", owned ? "Dorado, es tuyo" : "Dorado", 40, theme.Highlight, TextAnchor.MiddleCenter, UiWeight.SemiBold);
            golden.rectTransform.Place(1f, 1f, -Margin, 0f, 404f, 56f);
        }
        bool offers = waiting == 0 && gold && !owned;
        float foot = waiting > 0 || offers ? ActionHeight + 56f + 28f : 24f;
        RectTransform area = BerneoxUi.CreateRect(body, "Levels").Fill(0f, gold ? 64f : 0f, 0f, foot);
        list = RecycledList.Create(area, SeasonPass.Levels, RowHeight, rect =>
        {
            LevelRow row = new LevelRow(this, rect, gold);
            return index => row.Show(index + 1);
        });
        // It opens at what waits to be collected, or at the level that comes next.
        if (float.IsNaN(scrolled))
        {
            int first = waiting > 0 ? BerneoxPass.Current.Pending(owned)[0].Level : BerneoxPass.Current.Level + 1;
            scrolled = Mathf.Max(0f, (first - 2) * RowHeight);
        }
        list.Position = scrolled;

        if (foot < ActionHeight) return;
        Button action = BerneoxUi.CreateButton(body, offers ? "Ver el pase dorado" : Collecting(waiting), theme.Accent, theme.OnAccent, offers ? (Action)ShowOffer : CollectAll, 54, 40f);
        RectTransform at = (RectTransform)action.transform;
        at.anchorMin = Vector2.zero;
        at.anchorMax = new Vector2(1f, 0f);
        at.pivot = new Vector2(0.5f, 0f);
        at.offsetMin = new Vector2(Margin, 56f);
        at.offsetMax = new Vector2(-Margin, 56f + ActionHeight);
        ButtonShine.Add(action);
        if (!offers) collecting = action.GetComponentInChildren<Text>();
    }

    private static string Collecting(int waiting) => waiting == 1 ? "Recoger mi premio" : "Recoger mis " + waiting + " premios";

    /// <summary>A level: what it gives to everybody, its number, and what the golden way gives.</summary>
    private sealed class LevelRow
    {
        private readonly PassPage page;
        private readonly BerneoxTheme theme;
        private readonly RewardTile free, golden;
        private readonly Image disc, before, after;
        private readonly Text number;

        public LevelRow(PassPage page, RectTransform rect, bool gold)
        {
            this.page = page;
            theme = page.theme;
            float middle = gold ? 0.5f : 0f, x = gold ? 0f : Margin + 45f;
            before = Line(rect, middle, x, 1f);
            after = Line(rect, middle, x, 0f);
            disc = BerneoxUi.CreateImage(rect, "Disc", BerneoxUi.Circle, theme.Raised);
            Centre(disc.rectTransform, middle, 0.5f, x, 0f, 100f, 100f);
            number = BerneoxUi.CreateText(disc.transform, "Number", string.Empty, 50, theme.Text, TextAnchor.MiddleCenter, UiWeight.Display);
            number.rectTransform.Fill();
            free = new RewardTile(page, rect, false);
            if (gold)
            {
                free.Rect.Place(0f, 0.5f, Margin, 0f, 404f, TileHeight);
                golden = new RewardTile(page, rect, true);
                golden.Rect.Place(1f, 0.5f, -Margin, 0f, 404f, TileHeight);
            }
            else
            {
                free.Rect.Row((RowHeight - TileHeight) * 0.5f, TileHeight, Margin + 120f, Margin);
            }
        }

        private Image Line(RectTransform rect, float anchor, float x, float side)
        {
            Image line = BerneoxUi.CreateImage(rect, "Line", null, theme.Selected);
            Centre(line.rectTransform, anchor, 0.5f, x, (side - 0.5f) * RowHeight * 0.5f, 10f, RowHeight * 0.5f);
            return line;
        }

        private static void Centre(RectTransform rect, float anchorX, float anchorY, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(anchorX, anchorY);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        public void Show(int level)
        {
            int reached = BerneoxPass.Current.Level;
            bool done = level <= reached;
            number.text = level.ToString();
            number.color = done ? BerneoxPalette.Night : theme.Dim;
            disc.color = done ? BerneoxPalette.Lantern : theme.Selected;
            before.enabled = level > 1;
            after.enabled = level < SeasonPass.Levels;
            before.color = done ? BerneoxPalette.Lantern : theme.Selected;
            after.color = level < reached ? BerneoxPalette.Lantern : theme.Selected;
            free.Show(SeasonPass.RewardOf(level, false));
            golden?.Show(SeasonPass.RewardOf(level, true));
        }
    }

    private sealed class RewardTile
    {
        private readonly PassPage page;
        private readonly BerneoxTheme theme;
        private readonly Image panel, glow, picture, mark;
        private readonly Text name, state;
        private PassReward reward;

        public RectTransform Rect => panel.rectTransform;

        public RewardTile(PassPage page, RectTransform row, bool gold)
        {
            this.page = page;
            theme = page.theme;
            panel = BerneoxUi.CreatePanel(row, gold ? "Golden Reward" : "Reward", theme.Raised, 34f);
            glow = BerneoxUi.CreatePanel(panel.transform, "Glow", Color.clear, 34f);
            glow.raycastTarget = false;
            glow.rectTransform.Fill();
            picture = BerneoxUi.CreatePicture(panel.transform, "ticket");
            picture.rectTransform.Place(0f, 0.5f, 18f, 0f, 116f, 116f);
            name = BerneoxUi.CreateText(panel.transform, "Name", string.Empty, 38, theme.Text, TextAnchor.LowerLeft, UiWeight.SemiBold);
            name.rectTransform.Fill(148f, 10f, 16f, 62f);
            state = BerneoxUi.CreateText(panel.transform, "State", string.Empty, 34, theme.Dim, TextAnchor.MiddleLeft, UiWeight.SemiBold);
            state.rectTransform.Fill(148f, TileHeight - 62f, 60f, 14f);
            mark = BerneoxUi.CreateIcon(panel.transform, "lock", theme.Dim);
            mark.rectTransform.Place(1f, 0f, -20f, 16f, 40f, 40f);
            BerneoxUi.MakeButton(panel, Touch);
        }

        public void Show(PassReward next)
        {
            reward = next;
            panel.gameObject.SetActive(reward != null);
            if (reward == null) return;
            PassState pass = BerneoxPass.Current;
            bool owns = BerneoxPass.OwnsGold, taken = pass.HasCollected(reward), waits = pass.CanCollect(reward, owns);
            picture.SetIcon("pic_" + (reward.Look != null ? BerneoxPass.PictureOf(reward.Look.Kind) : reward.Tickets == 1 ? "ticket" : reward.Tickets == 2 ? "tickets" : "ticket_pile"));
            Color tint = reward.Look != null ? BerneoxPass.Sample(reward.Look) : Color.white;
            picture.color = tint.WithAlpha(taken ? 0.45f : 1f);
            panel.color = waits ? theme.Selected : theme.Raised.WithAlpha(taken ? 0.5f : 0.9f);
            glow.color = waits ? theme.Gold.WithAlpha(0.06f) : Color.clear;
            name.text = reward.Name;
            name.color = taken ? theme.Dim : theme.Text;
            state.text = taken ? "Recogido" : waits ? "Toca y es tuyo" : reward.IsGold && !owns ? "Dorado" : "Nivel " + reward.Level;
            state.color = waits ? theme.Text : taken ? theme.Good : theme.Dim;
            // The mark says the same as the colour, for whoever does not tell them apart.
            mark.SetIcon(taken ? "check" : waits ? "hand" : "lock");
            mark.color = waits ? theme.Highlight : taken ? theme.Good : theme.Dim;
        }

        private void Touch()
        {
            if (reward == null) return;
            if (BerneoxPass.Current.CanCollect(reward, BerneoxPass.OwnsGold)) page.Collect(reward, Rect);
            else if (reward.Look != null && !BerneoxPass.Wardrobe.Has(reward.Look)) page.ShowFitting(reward.Look);
            else if (reward.IsGold && !BerneoxPass.OwnsGold) page.ShowOffer();
            else UiMotion.Beat(picture.rectTransform, 0.12f, 0.3f);
        }
    }

    private void Collect(PassReward reward, RectTransform from)
    {
        if (BerneoxPass.Collect(reward).Count == 0) return;
        BerneoxSound.Play(Sfx.Gift, 0.7f, 0.06f);
        Color light = reward.Look != null ? BerneoxPass.Sample(reward.Look) : theme.Gold;
        if (sparks != null) sparks.BurstOver(from, light, 30, 880f);
        ShowCollected();
    }

    /// <summary>The rows and the figure of the button. With nothing left to collect there is another button, or none.</summary>
    private void ShowCollected()
    {
        int waiting = BerneoxPass.Waiting;
        if (waiting == 0 || list == null || collecting == null)
        {
            Draw();
            return;
        }
        list.Refresh();
        collecting.text = Collecting(waiting);
    }

    private void CollectAll()
    {
        List<PassReward> rewards = BerneoxPass.Collect(BerneoxPass.Current.Pending(BerneoxPass.OwnsGold).ToArray());
        if (rewards.Count == 0) return;
        BerneoxSound.Play(Sfx.Gift, 0.9f, 0f);
        if (sparks != null)
            foreach (PassReward reward in rewards.Take(6))
            {
                RectTransform row = list == null ? null : list.Find(reward.Level - 1);
                if (row != null) sparks.BurstOver(row, reward.Look != null ? BerneoxPass.Sample(reward.Look) : theme.Gold, 22, 900f);
            }
        ShowCollected();
    }

    // ---- The golden way ------------------------------------------------------------------

    private void ShowOffer()
    {
        if (offer != null || BerneoxPass.OwnsGold) return;
        CloseCards();
        DrawOffer();
        PopCard(offer);
    }

    private static void PopCard(GameObject cover) => UiMotion.Pop((RectTransform)cover.transform.GetChild(cover.transform.childCount - 1), 0f, 0.3f);

    private void DrawOffer()
    {
        if (offer != null) Destroy(offer);
        offer = null;
        if (BerneoxPass.OwnsGold) return;
        bool guest = BerneoxAccount.PurchaseGate == PurchaseGate.NeedsAccount && BerneoxAccount.OffersGoogle;
        RectTransform card = BerneoxUi.CreateDialog(canvas, "Offer", 940f, 1354f, out offer, theme.Raised);
        PassReward[] rewards = SeasonPass.Rewards(true).ToArray();
        Look[] looks = rewards.Where(r => r.Look != null).Select(r => r.Look).ToArray();
        BerneoxUi.CreateText(card, "Title", "Pase dorado", 96, theme.Text, TextAnchor.MiddleCenter, UiWeight.Display).rectTransform.Row(44f, 116f, 30f, 30f);
        const int perRow = 6;
        const float size = 128f;
        for (int i = 0; i < looks.Length; i++)
        {
            int row = i / perRow, inRow = Mathf.Min(perRow, looks.Length - row * perRow);
            Look look = looks[i];
            Image picture = BerneoxUi.CreatePicture(card, BerneoxPass.PictureOf(look.Kind));
            picture.color = BerneoxPass.Sample(look);
            BerneoxUi.MakeButton(picture, () => ShowFitting(look)).Reaching(6f);
            picture.rectTransform.Place(0.5f, 1f, (i % perRow - (inRow - 1) * 0.5f) * (size + 14f), -186f - row * (size + 14f), size, size);
        }
        BerneoxUi.CreateText(card, "What", looks.Length + " estilos y " + rewards.Sum(r => r.Tickets) + " billetes más, uno en cada nivel. " + AtMyLevel(rewards), 42, theme.Text, TextAnchor.UpperCenter)
            .rectTransform.Row(478f, 156f, 40f, 40f);
        BerneoxUi.CreateText(card, "Try", "Toca un estilo para probarlo gratis.", 42, theme.Highlight, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Row(638f, 56f, 40f, 40f);
        BerneoxUi.CreateText(card, "Once", "Se paga una vez y no caduca. Los estilos solo cambian los colores: no ayudan a ganar.", 40, theme.Dim, TextAnchor.UpperCenter).rectTransform.Row(706f, 106f, 50f, 50f);
        Button buy;
        if (guest)
        {
            buy = BerneoxUi.CreateButton(card, askingGoogle ? "Esperando a Google…" : "Entrar con Google", Color.white, BerneoxPalette.Hex(0x1F1F1F), EnterWithGoogle, 48, 36f);
            BerneoxUi.CreateImage(buy.transform, "Google", Resources.Load<Sprite>("BERNEOX/Logo/Google"), Color.white).rectTransform.Place(0f, 0.5f, 40f, 0f, 56f, 56f);
        }
        else
        {
            buy = BerneoxUi.CreateButton(card, TicketStore.IsBusy ? "Esperando a Google Play…" : "Comprar por " + TicketStore.LabelOf(TicketPacks.Pass), theme.Accent, theme.OnAccent, () => TicketStore.Buy(TicketPacks.Pass), 50, 36f);
            buy.interactable = !TicketStore.IsBusy;
        }
        ((RectTransform)buy.transform).Row(828f, 140f, 56f, 56f);
        BerneoxUi.CreateText(card, "Note", accountNote ?? TicketStore.Note ?? (guest ? "Para comprar hace falta tu cuenta de Google." : "El precio y el pago son de Google Play. Si eres menor de edad, pide permiso a quien paga."), 36, theme.Dim, TextAnchor.UpperCenter)
            .rectTransform.Row(978f, 92f, 50f, 50f);
        LegalPage.AddRefundsLink(card, theme).Row(1066f, 132f, 56f, 56f);
        Button no = BerneoxUi.CreateButton(card, "No, gracias", theme.Selected, theme.Text, () => Close(), 44, 32f);
        ((RectTransform)no.transform).Row(1202f, 126f, 56f, 56f);
    }

    /// <summary>What would be collected at once, so that nobody expects anything else.</summary>
    private static string AtMyLevel(PassReward[] rewards)
    {
        int level = BerneoxPass.Current.Level, looks = rewards.Count(r => r.Level <= level && r.Look != null), tickets = rewards.Where(r => r.Level <= level).Sum(r => r.Tickets);
        if (looks + tickets == 0) return "Los irás recogiendo al subir de nivel, jugando.";
        string many = (looks == 1 ? "1 estilo" : looks + " estilos") + (tickets == 0 ? string.Empty : " y " + BerneoxWallet.Count(tickets));
        return "Con tu nivel recogerías ahora " + many + (level == SeasonPass.Levels ? "." : "; el resto, al subir jugando.");
    }

    // ---- Trying a look -------------------------------------------------------------------

    /// <summary>A look that is not theirs yet: what it changes, where it is won, and a way to see it on the real thing for nothing.</summary>
    private void ShowFitting(Look look)
    {
        CloseCards();
        string game = LookTrial.GameOf(look.Kind);
        bool golden = SeasonPass.Rewards(true).Any(r => r.Look == look), offers = golden && BerneoxPass.ShowsGold && !BerneoxPass.OwnsGold;
        RectTransform card = BerneoxUi.CreateDialog(canvas, "Fitting", 900f, offers ? 1096f : 950f, out fitting, theme.Raised);
        BerneoxUi.CreateImage(card, "Halo", BerneoxUi.Soft, BerneoxPass.Sample(look).WithAlpha(0.5f)).rectTransform.Place(0.5f, 1f, 0f, 200f, 640f, 640f);
        Image picture = BerneoxUi.CreatePicture(card, BerneoxPass.PictureOf(look.Kind), true);
        picture.color = BerneoxPass.Sample(look);
        picture.rectTransform.Place(0.5f, 1f, 0f, 110f, 340f, 340f);
        BerneoxUi.CreateText(card, "Title", look.Name, 84, theme.Text, TextAnchor.MiddleCenter, UiWeight.Display).rectTransform.Row(238f, 104f, 30f, 30f);
        BerneoxUi.CreateText(card, "Where", WhereToWin(look), 42, theme.Highlight, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Row(342f, 56f, 40f, 40f);
        BerneoxUi.CreateText(card, "What", "Solo cambia el color: no ayuda a ganar.", 40, theme.Dim, TextAnchor.MiddleCenter).rectTransform.Row(400f, 52f, 40f, 40f);
        Button wear = BerneoxUi.CreateButton(card, game.Length == 0 ? "Probar en la hoguera" : "Probar en " + BerneoxCatalog.Find(game).Title, theme.Accent, theme.OnAccent, () => Try(look, game), 52, 36f);
        ((RectTransform)wear.transform).Row(490f, 146f, 56f, 56f);
        ButtonShine.Add(wear);
        BerneoxUi.CreateText(card, "Note", game.Length == 0 ? "Gratis. Se quita cuando tú quieras." : "Gratis. Al volver al inicio se quita solo.", 38, theme.Dim, TextAnchor.MiddleCenter).rectTransform.Row(650f, 96f, 50f, 50f);
        float top = 770f;
        if (offers)
        {
            ((RectTransform)BerneoxUi.CreateButton(card, "Ver el pase dorado", theme.Selected, theme.Text, ShowOffer, 44, 32f).transform).Row(top, 126f, 56f, 56f);
            top += 146f;
        }
        ((RectTransform)BerneoxUi.CreateButton(card, "No, gracias", offers ? Color.clear : theme.Selected, theme.Text, () => Close(), 44, 32f).transform).Row(top, 126f, 56f, 56f);
        PopCard(fitting);
        UiMotion.Pop(picture.rectTransform, 0.1f, 0.45f);
    }

    private static string WhereToWin(Look look)
    {
        int step = DayTrail.StepOf(look);
        if (step > 0) return "Día " + step + " del camino de misiones";
        PassReward from = SeasonPass.Rewards(false).Concat(SeasonPass.Rewards(true)).First(r => r.Look == look);
        return "Nivel " + from.Level + (from.IsGold ? " del pase dorado" : ", para todos");
    }

    /// <summary>The look is put on and the page closes: what it dresses is somewhere else.</summary>
    private void Try(Look look, string game)
    {
        if (!BerneoxPass.TryOn(look)) return;
        BerneoxSound.Play(Sfx.Whoosh, 0.5f, 0.05f);
        Action<string> go = play;
        CloseCards();
        Close();
        if (game.Length > 0) go(game);
    }

    private void EnterWithGoogle()
    {
        if (askingGoogle) return;
        askingGoogle = true;
        accountNote = null;
        Hear();
        BerneoxAccount.EnterWithGoogle(problem =>
        {
            askingGoogle = false;
            accountNote = string.IsNullOrEmpty(problem) ? null : problem;
            // The answer can come when this page is closed already.
            if (this == null) return;
            Hear();
            if (problem == null) TicketStore.Open(true);
        });
    }

    private void CelebrateGold()
    {
        CloseCards();
        scrolled = float.NaN;
        tab = Tab.Rewards;
        list = null;
        Draw();
        BerneoxSound.Play(Sfx.Gift, 0.9f, 0f);
        if (sparks != null) sparks.Burst(Vector2.zero, theme.Gold, 60, 1300f);
    }

    // ---- What is worn --------------------------------------------------------------------

    private void AddLooks()
    {
        float top = 0f;
        for (int kind = 0; kind < Looks.Kinds; kind++) AddKind((LookKind)kind, ref top);
        BerneoxUi.CreateText(body, "Hint", "Los que tienen candado se pueden probar gratis. Tócalos.", 38, theme.Dim, TextAnchor.MiddleCenter).rectTransform.Row(top, 56f, Margin, Margin);
    }

    private void AddKind(LookKind kind, ref float top)
    {
        Wardrobe wardrobe = BerneoxPass.Wardrobe;
        Look worn = wardrobe.Worn(kind), tried = BerneoxPass.Trial?.Kind == kind ? BerneoxPass.Trial : null;
        BerneoxUi.CreateText(body, "Kind", KindNames[(int)kind], 50, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(top, 62f, Margin, 400f);
        BerneoxUi.CreateText(body, "Told", tried == null ? worn.Name : "Probando: " + tried.Name, 38, theme.Highlight).rectTransform.Row(top + 60f, 50f, Margin, Margin);
        int at = 0;
        foreach (Look look in Looks.Of(kind))
        {
            bool owned = wardrobe.Has(look);
            // What cannot be won in this version is not shown.
            if (!owned && !BerneoxPass.ShowsGold && SeasonPass.Rewards(true).Any(r => r.Look == look)) continue;
            RectTransform cell = BerneoxUi.CreateRect(body, "Look").Place(0f, 1f, Margin - 4f + at % PerLine * Cell, -top - 118f - at / PerLine * Cell, Cell - 6f, Cell - 6f);
            Image disc = BerneoxUi.CreateImage(cell, look.Name, BerneoxUi.Circle, look == worn ? theme.Selected : theme.Raised.WithAlpha(owned ? 0.85f : 0.45f));
            disc.raycastTarget = true;
            disc.rectTransform.Fill();
            if (look == worn) BerneoxUi.CreateImage(disc.transform, "Rim", BerneoxUi.Ring, theme.Gold).rectTransform.Fill();
            Image picture = BerneoxUi.CreatePicture(disc.transform, BerneoxPass.PictureOf(kind), look == worn);
            picture.color = BerneoxPass.Sample(look).WithAlpha(owned ? 1f : 0.55f);
            picture.rectTransform.Fill(22f, 22f, 22f, 22f);
            if (!owned) BerneoxUi.CreateIcon(disc.transform, "lock", theme.Text).rectTransform.Place(1f, 0f, -4f, 2f, 42f, 42f);
            BerneoxUi.MakeButton(disc, () => Choose(look, cell)).Reaching(3f);
            at++;
        }
        top += 118f + (at + PerLine - 1) / PerLine * Cell + 18f;
    }

    private void Choose(Look look, RectTransform from)
    {
        PassReward waits = BerneoxPass.Current.Pending(BerneoxPass.OwnsGold).FirstOrDefault(r => r.Look == look);
        if (waits != null) Collect(waits, from);
        else if (BerneoxPass.Wear(look)) DrawBody();
        else ShowFitting(look);
    }

    // ---- How to go up --------------------------------------------------------------------

    private void AddPoints()
    {
        float top = 0f;
        BerneoxUi.CreateText(body, "How", "Los puntos se suman solos al terminar cada partida, en cualquier juego.", 42, theme.Dim, TextAnchor.UpperLeft).rectTransform.Row(top, 110f, Margin, Margin);
        top += 122f;
        // The missions first: they are the shortest way.
        foreach (PassSource source in PassSources.All.OrderBy(s => s == PassSources.OfAMission ? 0 : s == PassSources.OfADay ? 1 : 2))
        {
            if (source.Game.Length > 0 && !BerneoxCatalog.IsPlayable(source.Game)) continue;
            Image row = BerneoxUi.CreatePanel(body, "Source", theme.Raised.WithAlpha(0.88f), 32f);
            row.raycastTarget = false;
            row.rectTransform.Row(top, 108f, Margin, Margin);
            BerneoxUi.CreatePicture(row.transform, source.Game.Length == 0 ? "flame" : BerneoxCatalog.Find(source.Game).Picture).rectTransform.Place(0f, 0.5f, 22f, 0f, 80f, 80f);
            BerneoxUi.CreateText(row.transform, "Text", source.Text, 40, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Fill(124f, 0f, 170f, 0f);
            BerneoxUi.CreateText(row.transform, "Points", "+" + source.Points, 52, theme.Highlight, TextAnchor.MiddleRight, UiWeight.Display).rectTransform.Fill(700f, 0f, 32f, 0f);
            top += 122f;
        }
        BerneoxUi.CreateText(body, "Forever", "El pase no tiene fecha de fin. Si lo dejas un mes, lo encontrarás como estaba.", 42, theme.Dim, TextAnchor.UpperLeft).rectTransform.Row(top + 8f, 110f, Margin, Margin);
    }
}
