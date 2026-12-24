using System.Collections.Generic;
using Berneox.Choices;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// «¿Cuánto me conoces?»: one chooses in secret, the phone changes hands behind a closed door, the other one
/// guesses, and both choices are uncovered at the same time.
/// </summary>
public sealed partial class ChoicesScreen
{
    private static readonly string[] Faces = { "cat", "fish" };

    // The two leaves of the door that hides the secret.
    private const float ShutSeconds = 0.26f, UnlockSeconds = 0.4f;
    // A finger in a hurry must not open what it has just closed.
    private const float TakeAfter = 0.5f;
    // From the guess to the covered cards, the wait with two heartbeats, and the turn.
    private const float ShowAfter = 0.46f, FirstBeat = 0.45f, SecondBeat = 0.95f, TurnAt = 1.4f, TurnSeconds = 0.34f;
    private const float ShineSeconds = 0.9f;
    // What the two uncovered cards leave below them for what is said.
    private const float SaidHeight = 560f;

    /// <summary>What is on the page. The rules may already be one step ahead.</summary>
    private enum Shown { Doors, Shut, Cards }

    private bool forTwo;
    /// <summary>The game for two, or null.</summary>
    private PairGame pair;
    /// <summary>As the players wrote them. They are forgotten with the screen.</summary>
    private readonly string[] names = { string.Empty, string.Empty };
    /// <summary>How well the same two knew each other in the game before, or nothing.</summary>
    private int? before;
    private RectTransform startPage;
    private NamePad pad;

    private Shown shown;
    private Image face;
    private RectTransform below;
    private RectTransform leaves, leftLeaf, rightLeaf, sign;
    private bool opens;
    private float leavesAt;
    private RectTransform cards;
    private readonly TurningCard[] turning = new TurningCard[2];
    private Image glow;
    private Image fire;
    private int beats;
    private bool uncovered;
    private float uncoveredAt;

    // ---- Start ---------------------------------------------------------------------------

    private void AddPlayers(RectTransform start, float top)
    {
        RectTransform row = BerneoxUi.CreateRect(start, "Players").Row(top, 160f, Margin, Margin);
        for (int i = 0; i < PairGame.Players; i++)
        {
            int player = i;
            bool named = names[player].Length > 0;
            Image tile = BerneoxUi.CreatePanel(row, "Player " + (player + 1), Theme.Raised.WithAlpha(Glass), 36f);
            tile.rectTransform.Column(player, 2, 24f);
            BerneoxUi.CreatePicture(tile.transform, Faces[player], true).rectTransform.Place(0f, 0.5f, 18f, 0f, 118f, 118f);
            string name = named ? names[player] : PairNames.Default(player);
            BerneoxUi.CreateText(tile.transform, "Name", name, Fit(name, 310f, 50), Theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(28f, 60f, 152f, 10f);
            BerneoxUi.CreateText(tile.transform, "Detail", named ? "Cambiar el nombre" : "Poner un nombre", 34, Theme.Dim).rectTransform.Row(90f, 44f, 152f, 10f);
            BerneoxUi.MakeButton(tile, () => WriteName(player));
        }
        AddParagraph(start, top + 178f, 50f, "Elige en secreto, pasa el móvil y que te adivinen.");
    }

    private void WriteName(int player)
    {
        if (pad != null) return;
        pad = NamePad.Open(startPage, Theme, Faces[player], PairNames.Default(player), names[player], name =>
        {
            if (names[player] != name) before = null;
            names[player] = name;
            Refresh();
        });
    }

    protected override bool CloseInside()
    {
        if (pad == null) return false;
        pad.Close();
        pad = null;
        return true;
    }

    // ---- Turns ---------------------------------------------------------------------------

    private void BuildPair()
    {
        pair = new PairGame(Draw(PairGame.Spares), names[0], names[1], System.Environment.TickCount);
        leaves = sign = below = cards = null;
        face = glow = fire = null;
        BuildHeader(pair.Count, 150f);
        ShowSecret();
    }

    /// <summary>One of them chooses, and the other one does not look.</summary>
    private void ShowSecret()
    {
        See(pair.Dilemma);
        shown = Shown.Doors;
        string answering = pair.NameOf(pair.Answering);
        Head(pair.Answering, "Que no mire " + pair.NameOf(pair.Guessing), answering + ", ¿qué prefieres?");
        Clear();
        if (pair.SparesLeft > 0)
        {
            string label = "Otra decisión (" + (pair.SparesLeft == 1 ? "queda 1" : "quedan " + pair.SparesLeft) + ")";
            Button swap = BerneoxUi.CreateButton(page, label, Theme.Raised, Theme.Text, SwapDecision, 46, 36f);
            swap.name = "Otra decisión";
            PlaceBelow(swap);
            below = (RectTransform)swap.transform;
        }
        NewDoors(below != null ? WithButton : WithoutButton, pair.Upper, pair.Lower, pair.Dilemma, KeepSecret);
    }

    private void SwapDecision()
    {
        if (IsSeen && pair.Swap()) ShowSecret();
    }

    /// <summary>The choice goes straight behind the door. Nothing on the page tells which one it was.</summary>
    private void KeepSecret(Choice choice)
    {
        if (!pair.Answer(choice)) return;
        doors.Seal();
        shown = Shown.Shut;
        changedAt = Time.unscaledTime;
        Shut();
        BerneoxSound.Play(Sfx.Door, 0.5f);
    }

    /// <summary>The phone is in the hands of the other one.</summary>
    private void Take()
    {
        if (Time.unscaledTime - changedAt < TakeAfter || !pair.Take()) return;
        Destroy(sign.gameObject);
        sign = null;
        shown = Shown.Doors;
        Head(pair.Guessing, "Decisión " + (pair.Index + 1) + " de " + pair.Count, "¿Qué eligió " + pair.NameOf(pair.Answering) + "?");
        if (pair.CanVow) AddVow();
        NewDoors(below != null ? WithButton : WithoutButton, pair.Upper, pair.Lower, pair.Dilemma, Guess);
        // What has just been drawn is behind the leaves until they open.
        leaves.SetAsLastSibling();
        page.Find("Pause").SetAsLastSibling();
        opens = true;
        leavesAt = Time.unscaledTime;
        foreach (RectTransform leaf in new[] { leftLeaf, rightLeaf }) leaf.GetComponent<Image>().raycastTarget = false;
        BerneoxSound.Play(Sfx.Whoosh, 0.4f);
        if (BerneoxPreferences.ReducedMotion) EndLeaves();
    }

    private void Guess(Choice choice)
    {
        bool vowed = pair.IsVowed;
        if (!pair.Guess(choice, Thought)) return;
        changedAt = Time.unscaledTime;
        uncovered = false;
        doors.Settle(choice);
        BerneoxSound.Play(vowed ? Sfx.Swell : Sfx.CardFlip, 0.6f);
        Sparks.BurstOver(doors.Of(choice), vowed ? BerneoxPalette.Flame : BerneoxPalette.Mist, 26, 900f);
    }

    private void GoOn()
    {
        if (!uncovered) return;
        pair.Next();
        if (pair.Stage != PairStage.Finished) ShowSecret();
    }

    private void AdvancePair()
    {
        if (pair.Stage == PairStage.Finished) EndRound(true);
        else if (pair.Stage == PairStage.Reveal && shown == Shown.Doors && Time.unscaledTime - changedAt >= ShowAfter) ShowCards();
    }

    // ---- The page ------------------------------------------------------------------------

    /// <summary>Who has something to do, and what.</summary>
    private void Head(int player, string note, string text)
    {
        if (face != null) Destroy(face.gameObject);
        face = BerneoxUi.CreatePicture(page, Faces[player], true);
        face.rectTransform.Place(0f, 1f, Margin - 6f, -84f, 140f, 140f);
        // Together with the rest of the text, below the leaves of the door.
        face.rectTransform.SetSiblingIndex(number.rectTransform.GetSiblingIndex());
        UiMotion.Pop(face.rectTransform);
        // What somebody has to do now stands out; where the game is, does not.
        noteColor = pair.Stage == PairStage.Answer ? Theme.Highlight : Theme.Dim;
        number.color = noteColor;
        number.text = note;
        number.fontSize = Fit(note, 620f, 46);
        question.text = text;
        question.fontSize = Fit(text, 800f, 76);
        RefreshPairSteps();
    }

    /// <summary>How each decision went, only for those that both have already seen uncovered.</summary>
    private void RefreshPairSteps()
    {
        int seen = pair.Results.Count - (pair.Stage == PairStage.Reveal && !uncovered ? 1 : 0);
        for (int i = 0; i < steps.Length; i++)
        {
            bool hit = i < seen && pair.Results[i].IsHit;
            steps[i].color = hit ? Theme.Highlight : i < seen ? Theme.Dim : i == pair.Index ? Theme.Selected : Theme.Raised;
            // A miss is also thinner: colour alone would not be enough.
            steps[i].rectTransform.offsetMin = new Vector2(steps[i].rectTransform.offsetMin.x, i < seen && !hit ? 8f : 0f);
        }
    }

    /// <summary>Takes away what belongs to the step before.</summary>
    private void Clear()
    {
        foreach (Component old in new Component[] { below, cards, fire })
            if (old != null) Destroy(old.gameObject);
        below = cards = null;
        fire = null;
    }

    // ---- The hand in the fire ------------------------------------------------------------

    private void AddVow()
    {
        Image surface = BerneoxUi.CreatePanel(page, "Mano en el fuego", pair.IsVowed ? Theme.Selected : Theme.Raised, 36f);
        BerneoxUi.CreatePicture(surface.transform, "flame", pair.IsVowed).rectTransform.Place(0f, 0.5f, 34f, 0f, 104f, 104f);
        BerneoxUi.CreateText(surface.transform, "Label", pair.IsVowed ? "¡La mano está en el fuego!" : "Pongo la mano en el fuego", 46, Theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold)
            .rectTransform.Fill(160f, 0f, 110f, 0f);
        if (pair.IsVowed) UiMotion.Pop(BerneoxUi.CreateIcon(surface.transform, "check", Theme.Highlight).rectTransform.Place(1f, 0.5f, -40f, 0f, 60f, 60f));
        Button button = BerneoxUi.MakeButton(surface, ChangeVow);
        PlaceBelow(button);
        below = (RectTransform)button.transform;
    }

    private void ChangeVow()
    {
        if (!pair.Vow()) return;
        Clear();
        AddVow();
        if (!pair.IsVowed) return;
        // The edges of the page catch light while the hand is in.
        fire = BerneoxUi.CreateImage(page, "Fire", BerneoxUi.Vignette, BerneoxPalette.Flame.WithAlpha(0.55f));
        fire.rectTransform.Fill(-60f, -160f, -60f, -160f);
        fire.rectTransform.SetSiblingIndex(0);
        Sparks.BurstOver(below, BerneoxPalette.Flame, 24, 900f);
        BerneoxSound.Play(Sfx.Ember, 0.6f);
    }

    // ---- From hand to hand ---------------------------------------------------------------

    /// <summary>The two leaves close over the page. The colours are those of both doors, so they tell nothing.</summary>
    private void Shut()
    {
        if (leaves != null) Destroy(leaves.gameObject);
        leaves = BerneoxUi.CreateRect(page, "Leaves").Fill(-60f, -260f, -60f, -260f);
        leaves.Apart(true);
        // Over the whole page, except for the pause button.
        page.Find("Pause").SetAsLastSibling();
        leftLeaf = AddLeaf(0, Theme.Cold);
        rightLeaf = AddLeaf(1, Theme.Warm);
        opens = false;
        leavesAt = Time.unscaledTime;
        MoveLeaves();
    }

    private RectTransform AddLeaf(int side, Color fill)
    {
        Image leaf = BerneoxUi.CreatePanel(leaves, side == 0 ? "Left Leaf" : "Right Leaf", fill, 0f);
        RectTransform place = leaf.rectTransform;
        place.anchorMin = new Vector2(side * 0.5f, 0f);
        place.anchorMax = new Vector2(side * 0.5f + 0.5f, 1f);
        place.offsetMin = place.offsetMax = Vector2.zero;
        // The panels of the wood, and the edge where both leaves meet.
        Color carved = BerneoxPalette.Night.WithAlpha(0.1f);
        for (int i = 0; i < 2; i++)
        {
            Image panel = BerneoxUi.CreatePanel(place, "Panel", carved, 40f);
            panel.raycastTarget = false;
            panel.rectTransform.anchorMin = new Vector2(0f, 0.5f * i);
            panel.rectTransform.anchorMax = new Vector2(1f, 0.5f * i + 0.5f);
            panel.rectTransform.offsetMin = new Vector2(side == 0 ? 116f : 56f, i == 0 ? 320f : 30f);
            panel.rectTransform.offsetMax = new Vector2(side == 0 ? -56f : -116f, i == 0 ? -30f : -320f);
        }
        Image edge = BerneoxUi.CreateImage(place, "Edge", null, BerneoxPalette.Night.WithAlpha(0.35f));
        edge.rectTransform.anchorMin = new Vector2(1f - side, 0f);
        edge.rectTransform.anchorMax = new Vector2(1f - side, 1f);
        edge.rectTransform.offsetMin = new Vector2(side == 0 ? -5f : 0f, 0f);
        edge.rectTransform.offsetMax = new Vector2(side == 0 ? 0f : 5f, 0f);
        return place;
    }

    private void MoveLeaves()
    {
        float t = BerneoxPreferences.ReducedMotion ? 1f : Mathf.Clamp01((Time.unscaledTime - leavesAt) / (opens ? UnlockSeconds : ShutSeconds));
        float gone = opens ? t * t * (3f - 2f * t) : (1f - t) * (1f - t), far = leaves.rect.width * 0.5f + 40f;
        leftLeaf.anchoredPosition = new Vector2(-far * gone, 0f);
        rightLeaf.anchoredPosition = new Vector2(far * gone, 0f);
        if (t < 1f) return;
        if (opens) EndLeaves();
        else if (sign == null) HangSign();
    }

    private void EndLeaves()
    {
        Destroy(leaves.gameObject);
        leaves = null;
    }

    /// <summary>With the door shut, whatever was on the page goes away and a sign says who has to take the phone.</summary>
    private void HangSign()
    {
        Clear();
        if (doors != null) Destroy(doors.gameObject);
        doors = null;
        string guessing = pair.NameOf(pair.Guessing), answering = pair.NameOf(pair.Answering);
        Image board = BerneoxUi.CreatePanel(page, "Sign", Theme.Background, 56f);
        sign = board.rectTransform.Place(0.5f, 0.5f, 0f, 0f, 900f, 1160f);
        page.Find("Pause").SetAsLastSibling();
        // It hangs from a nail.
        BerneoxUi.CreateImage(sign, "Nail", BerneoxUi.Circle, Theme.Selected).rectTransform.Place(0.5f, 1f, 0f, -34f, 34f, 34f);
        BerneoxUi.CreatePicture(sign, Faces[pair.Guessing], true).rectTransform.Place(0.5f, 1f, 0f, -110f, 340f, 340f);
        BerneoxUi.CreateText(sign, "Pass", "Pásale el móvil a", 54, Theme.Dim, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Row(480f, 70f, 40f, 40f);
        BerneoxUi.CreateText(sign, "Name", guessing, Fit(guessing, 800f, 150), Theme.Text, TextAnchor.MiddleCenter, UiWeight.Display).rectTransform.Row(550f, 190f, 40f, 40f);
        BerneoxUi.CreateText(sign, "Secret", answering + " ya ha elegido. ¡Que no se le escape!", 40, Theme.Dim, TextAnchor.MiddleCenter).rectTransform.Row(760f, 110f, 60f, 60f);
        string label = "Soy " + guessing;
        Button take = BerneoxUi.CreateButton(sign, label, Theme.Accent, Theme.OnAccent, Take, Fit(label, 740f, 72), 44f);
        take.name = "Tomar el móvil";
        RectTransform place = (RectTransform)take.transform;
        place.anchorMin = Vector2.zero;
        place.anchorMax = new Vector2(1f, 0f);
        place.offsetMin = new Vector2(48f, 48f);
        place.offsetMax = new Vector2(-48f, 248f);
        ButtonShine.Add(take);
        UiMotion.Pop(sign, 0f, 0.32f);
        // The time to touch it begins when it can be read.
        changedAt = Time.unscaledTime;
    }

    // ---- Both choices at once ------------------------------------------------------------

    private void ShowCards()
    {
        shown = Shown.Cards;
        beats = 0;
        PairResult last = pair.Last;
        Clear();
        string guessing = pair.NameOf(last.Guessing), answering = pair.NameOf(last.Answering);
        Head(last.Guessing, "Decisión " + (pair.Index + 1) + " de " + pair.Count, "¿Acertó " + guessing + "?");
        cards = BerneoxUi.CreateRect(page, "Uncovered").Fill();
        cards.SetSiblingIndex(0);
        glow = BerneoxUi.CreateImage(cards, "Glow", BerneoxUi.Vignette, Color.clear);
        glow.rectTransform.Fill(-60f, -160f, -60f, -160f);
        RectTransform room = BerneoxUi.CreateRect(cards, "Room").Fill(Margin, ChoiceDoors.Top, Margin, SaidHeight);
        room.Apart();
        bool large = BerneoxPreferences.LargeText;
        turning[0] = new TurningCard(room, 0, "Chosen", Faces[last.Answering], answering + " eligió", last.Answer, large, Theme);
        turning[1] = new TurningCard(room, 1, "Guessed", Faces[last.Guessing], guessing + " dijo", last.Guess, large, Theme);
        OpenDoor();
        changedAt = Time.unscaledTime;
        AnimatePair();
    }

    private void AnimatePair()
    {
        if (leaves != null) MoveLeaves();
        if (shown != Shown.Cards || cards == null) return;
        if (uncovered)
        {
            Shine();
            return;
        }
        // During a pause the wait stops where it was.
        float t = BerneoxPreferences.ReducedMotion ? 100f : (stoppedAt ?? Time.unscaledTime) - changedAt;
        if (beats < 2 && t >= (beats == 0 ? FirstBeat : SecondBeat) && t < TurnAt)
        {
            beats++;
            BerneoxSound.Play(Sfx.Heartbeat, 0.5f + 0.2f * beats, 0f);
            foreach (TurningCard card in turning) UiMotion.Beat(card.Place, 0.035f * beats, 0.26f);
        }
        if (t < TurnAt) return;
        float turned = Mathf.Clamp01((t - TurnAt) / TurnSeconds);
        PairResult last = pair.Last;
        foreach (TurningCard card in turning) card.Turn(turned, last.IsHit);
        if (turned >= 1f) Uncover(last);
    }

    /// <summary>The edges of the page light up with a hit, and some of that light stays.</summary>
    private void Shine()
    {
        if (!pair.Last.IsHit || glow.color.a > 0f && Time.unscaledTime - uncoveredAt > ShineSeconds) return;
        float left = BerneoxPreferences.ReducedMotion ? 0f : 1f - Mathf.Clamp01((Time.unscaledTime - uncoveredAt) / ShineSeconds);
        glow.color = (pair.Last.Vowed ? BerneoxPalette.Flame : BerneoxPalette.Lantern).WithAlpha(0.4f + 0.55f * left * left);
    }

    /// <summary>Both are in sight: light if they are the same, and something to laugh about in any case.</summary>
    private void Uncover(PairResult last)
    {
        uncovered = true;
        bool hit = last.IsHit;
        foreach (TurningCard card in turning) card.Rest(hit);
        uncoveredAt = Time.unscaledTime;
        RectTransform room = (RectTransform)turning[0].Place.parent;
        Image disc = BerneoxUi.CreateImage(room, "Between", BerneoxUi.Circle, Theme.Background);
        // To one side, where the names and the last line of an option leave room.
        disc.rectTransform.Place(0.5f, 0.5f, 360f, 0f, 176f, 176f);
        BerneoxUi.CreatePicture(disc.transform, last.Vowed ? "flame" : hit ? "heart" : "cloud", true).rectTransform.Fill(28f, 28f, 28f, 28f);
        UiMotion.Pop(disc.rectTransform, 0.04f, 0.42f);

        Text word = BerneoxUi.CreateText(cards, "Word", last.Word, Fit(last.Word, 860f, 128), hit ? Theme.Highlight : Theme.Text, TextAnchor.MiddleCenter, UiWeight.Display);
        PlaceSaid(word.rectTransform, 374f, 160f);
        Text line = BerneoxUi.CreateText(cards, "Line", last.Line, BerneoxPreferences.LargeText ? 50 : 46, Theme.Dim, TextAnchor.UpperCenter, UiWeight.SemiBold);
        PlaceSaid(line.rectTransform, 240f, 130f);
        UiMotion.Pop(word.rectTransform, 0.06f);
        UiMotion.Arrive(line.rectTransform, 0f, -50f, 0.22f);

        bool ends = pair.Index + 1 == pair.Count;
        string label = ends ? "Ver el resultado" : "Ahora elige " + pair.NameOf(last.Guessing);
        AddActions(cards, label, GoOn);
        RectTransform button = (RectTransform)cards.GetChild(cards.childCount - 1);
        button.name = "Seguir";
        UiMotion.Arrive(button, 0f, -80f, 0.4f);
        question.text = hit ? "¡Acertó!" : "Esta vez no";
        RefreshPairSteps();
        UiMotion.Beat(steps[pair.Index].rectTransform, 0.6f);

        if (!hit)
        {
            BerneoxSound.Play(last.Vowed ? Sfx.Burst : Sfx.Pop, 0.6f);
            Sparks.BurstOver(disc.rectTransform, last.Vowed ? BerneoxPalette.Ember : BerneoxPalette.Breath, 18, 620f);
            return;
        }
        BerneoxSound.Play(last.Vowed ? Sfx.Perfect : last.Streak >= 5 ? Sfx.Streak3 : last.Streak == 4 ? Sfx.Streak2 : last.Streak == PairLines.StreakFrom ? Sfx.Streak1 : Sfx.CardPair, 0.75f, 0f);
        foreach (TurningCard card in turning) Sparks.BurstOver(card.Place, BerneoxPalette.Lantern, 22, 1100f);
        if (last.Vowed || last.Streak >= PairLines.StreakFrom) Sparks.BurstOver(word.rectTransform, BerneoxPalette.Flame, 26, 1200f);
    }

    /// <summary>A line of text at a height from the lower edge of the page.</summary>
    private static void PlaceSaid(RectTransform rect, float bottom, float height)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0f);
        rect.offsetMin = new Vector2(Margin, bottom);
        rect.offsetMax = new Vector2(-Margin, bottom + height);
    }

    /// <summary>One of the two choices, face down until both turn at the same time.</summary>
    private sealed class TurningCard
    {
        private readonly Image panel;
        private readonly GameObject back;
        private readonly GameObject front;
        private readonly BerneoxTheme theme;
        private readonly int place;

        public RectTransform Place => panel.rectTransform;

        /// <param name="place">0 is the upper one.</param>
        public TurningCard(RectTransform room, int place, string name, string face, string who, string option, bool large, BerneoxTheme theme)
        {
            this.theme = theme;
            this.place = place;
            panel = BerneoxUi.CreatePanel(room, name, theme.Back, 48f);
            panel.raycastTarget = false;
            // Turning needs the middle, and later they lean to one side from there.
            Place.pivot = new Vector2(0.5f, 0.5f);
            Spread(14f);
            back = BerneoxUi.CreateRect(Place, "Back").Fill().gameObject;
            BerneoxUi.CreateText(back.transform, "Ask", "?", 260, BerneoxPalette.Mist, TextAnchor.MiddleCenter, UiWeight.Display).rectTransform.Fill();
            front = BerneoxUi.CreateRect(Place, "Front").Fill().gameObject;
            BerneoxUi.CreateText(front.transform, "Option", option, large ? 80 : 74, BerneoxPalette.Night, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Fill(56f, 146f, 56f, 40f);
            front.SetActive(false);
            BerneoxUi.CreatePicture(Place, face, true).rectTransform.Place(0f, 1f, 36f, -26f, 124f, 124f);
            Text title = BerneoxUi.CreateText(Place, "Who", who, 50, BerneoxPalette.Mist, TextAnchor.MiddleLeft, UiWeight.SemiBold);
            title.rectTransform.Row(50f, 76f, 184f, 130f);
            Who = title;
        }

        private Text Who { get; }

        /// <param name="gap">What each one gives up in the middle.</param>
        private void Spread(float gap)
        {
            Place.anchorMin = new Vector2(0f, place == 0 ? 0.5f : 0f);
            Place.anchorMax = new Vector2(1f, place == 0 ? 1f : 0.5f);
            Place.offsetMin = new Vector2(0f, place == 0 ? gap : 0f);
            Place.offsetMax = new Vector2(0f, place == 0 ? 0f : -gap);
        }

        /// <summary>From its back, 0, to its face, 1.</summary>
        public void Turn(float turned, bool hit)
        {
            bool faceUp = turned >= 0.5f;
            if (faceUp != front.activeSelf)
            {
                front.SetActive(faceUp);
                back.SetActive(!faceUp);
                // The same answer has the same colour, and a different one a different colour.
                panel.color = !faceUp ? theme.Back : hit || place == 1 ? theme.Warm : theme.Cold;
                Who.color = faceUp ? BerneoxPalette.Night : BerneoxPalette.Mist;
                if (faceUp && place == 0) BerneoxSound.Play(Sfx.CardFlip, 0.7f);
            }
            Place.localScale = new Vector3(1f, Mathf.Max(0.02f, Mathf.Abs(Mathf.Cos(turned * Mathf.PI))), 1f);
        }

        /// <summary>The same answer joins them. A different one makes them lean apart.</summary>
        public void Rest(bool hit)
        {
            Place.localScale = Vector3.one;
            Spread(hit ? 0f : 24f);
            if (!hit) Place.localRotation = Quaternion.Euler(0f, 0f, place == 0 ? 1.6f : -1.6f);
            else if (!BerneoxPreferences.ReducedMotion) UiMotion.Slide(Place, 0f, place == 0 ? 46f : -46f, 0.24f);
        }
    }

    // ---- Results -------------------------------------------------------------------------

    private const float TalkHeight = 392f, TilesHeight = 184f;

    private void BuildPairResults(RectTransform results)
    {
        string title = pair.NameOf(0) + " y " + pair.NameOf(1) + " se conocen un";
        BerneoxUi.CreateText(results, "Title", title, Fit(title, 960f, 84), Theme.Text, TextAnchor.MiddleCenter, UiWeight.Display).rectTransform.Row(50f, 110f, Margin, Margin);

        // From the buttons up: what to talk about and what each one did. The heart takes the rest.
        float talk = 400f, tiles = talk + TalkHeight + 22f, said = tiles + TilesHeight + 18f;
        RectTransform room = BerneoxUi.CreateRect(results, "Heart").Fill(Margin, 160f, Margin, said + 116f);
        Image light = BerneoxUi.CreateImage(room, "Light", BerneoxUi.Soft, UpperLight.WithAlpha(BerneoxPreferences.DarkTheme ? 0.34f : 0.5f));
        light.preserveAspect = true;
        light.rectTransform.Fill(0f, -80f, 0f, -80f);
        BerneoxUi.CreatePicture(room, "heart", true).rectTransform.Fill();
        Text percent = BerneoxUi.CreateText(room, "Percent", string.Empty, 172, BerneoxPalette.Mist, TextAnchor.MiddleCenter, UiWeight.Display);
        // The heart is wider above its middle.
        percent.rectTransform.Fill(0f, 0f, 0f, 80f);
        Outline edge = percent.gameObject.AddComponent<Outline>();
        edge.effectColor = BerneoxPalette.Night.WithAlpha(0.8f);
        edge.effectDistance = new Vector2(6f, -6f);
        UiMotion.Count(percent, pair.Percent, " %", 0.35f, 1.1f);

        Text verdict = BerneoxUi.CreateText(results, "Verdict", PairLines.Verdict(pair.Percent), 48, Theme.Highlight, TextAnchor.MiddleCenter, UiWeight.SemiBold);
        PlaceSaid(verdict.rectTransform, said + 50f, 62f);
        string compared = pair.Hits + " aciertos de " + pair.Results.Count + (before.HasValue ? ". La vez anterior, un " + before.Value + " %." : ".");
        if (pair.Hits == 1) compared = compared.Replace("aciertos", "acierto");
        PlaceSaid(BerneoxUi.CreateText(results, "Compared", compared, 38, Theme.Dim, TextAnchor.MiddleCenter).rectTransform, said, 50f);
        if (before.HasValue && pair.Percent > before.Value) UiMotion.Beat(verdict.rectTransform, 0.12f, 0.5f);

        RectTransform row = BerneoxUi.CreateRect(results, "Players");
        PlaceSaid(row, tiles, TilesHeight);
        for (int player = 0; player < PairGame.Players; player++) AddPlayerResult(row, player);
        AddTalk(results, talk);

        before = pair.Percent;
        AddActions(results, "La revancha", Begin, "Volver al catálogo", Leave);
    }

    /// <summary>What one of them guessed of the other one, and what became of the hand.</summary>
    private void AddPlayerResult(RectTransform row, int player)
    {
        Image tile = BerneoxUi.CreatePanel(row, "Player " + (player + 1), Theme.Raised.WithAlpha(Glass), 36f);
        tile.raycastTarget = false;
        tile.rectTransform.Column(player, 2, 24f);
        BerneoxUi.CreatePicture(tile.transform, Faces[player], true).rectTransform.Place(0f, 0.5f, 16f, 0f, 112f, 112f);
        string name = pair.NameOf(player);
        PairResult vow = pair.VowOf(player);
        BerneoxUi.CreateText(tile.transform, "Name", name, Fit(name, 310f, 42), Theme.Dim, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(20f, 48f, 144f, 10f);
        BerneoxUi.CreateText(tile.transform, "Hits", "Acertó " + pair.HitsOf(player) + " de " + pair.GuessesOf(player), 46, Theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold)
            .rectTransform.Row(66f, 56f, 144f, 10f);
        BerneoxUi.CreateText(tile.transform, "Hand", vow == null ? "Sin mano en el fuego" : vow.IsHit ? "La mano, intacta" : "La mano, chamuscada", 34, vow != null && vow.IsHit ? Theme.Highlight : Theme.Dim)
            .rectTransform.Row(122f, 42f, 144f, 4f);
    }

    /// <summary>The decision where they differed most, to begin to talk.</summary>
    private void AddTalk(RectTransform results, float bottom)
    {
        PairResult about = pair.Surprise ?? pair.Hardest;
        string guessing = pair.NameOf(about.Guessing), answering = pair.NameOf(about.Answering);
        Image tile = BerneoxUi.CreatePanel(results, "Talk", Theme.Raised.WithAlpha(Glass), 36f);
        tile.raycastTarget = false;
        PlaceSaid(tile.rectTransform, bottom, TalkHeight);
        BerneoxUi.CreateText(tile.transform, "Title", about.IsHit ? "La que más costó" : "La gran sorpresa", 48, Theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(22f, 62f, 36f, 160f);
        BerneoxUi.CreatePicture(tile.transform, about.Vowed ? "flame" : about.IsHit ? "crown" : "cloud", true).rectTransform.Place(1f, 1f, -24f, -10f, 96f, 96f);
        BerneoxUi.CreateText(tile.transform, "Tale", PairLines.Tale(about, guessing, answering), 40, Theme.Dim, TextAnchor.UpperLeft).rectTransform.Row(106f, 200f, 36f, 36f);
        Text ask = BerneoxUi.CreateText(tile.transform, "Invitation", pair.Invitation, Fit(pair.Invitation, 890f, 44), Theme.Highlight, TextAnchor.MiddleLeft, UiWeight.SemiBold);
        ask.rectTransform.anchorMin = Vector2.zero;
        ask.rectTransform.anchorMax = new Vector2(1f, 0f);
        ask.rectTransform.offsetMin = new Vector2(36f, 20f);
        ask.rectTransform.offsetMax = new Vector2(-36f, 80f);
    }
}
