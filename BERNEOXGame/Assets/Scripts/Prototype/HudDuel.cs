using System;
using Berneox.Duels;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A night against a friend: the wait until both are in their forest, the points of the two while it lasts, and who has
/// won. Each one is in a forest of their own; what they share is the start and the luck with the boons.
/// </summary>
public sealed class HudDuel
{
    private const float TellEvery = 0.5f;

    private readonly SurvivalSession session;
    private readonly Duel duel;
    private readonly Text mine, theirs;
    private readonly Image theirFace;
    private readonly GameObject wait;
    private readonly Text waitTitle, waitDetail;
    private float tellAt;
    private int shownCount = -1;
    private bool ended;

    /// <summary>The forest is still until the other one is in theirs.</summary>
    public bool IsWaiting => wait != null && wait.activeSelf;
    /// <summary>Whoever is playing at the same time as somebody else cannot begin again on their own.</summary>
    public bool IsLive => duel != null && duel.Role == DuelRole.Live;
    public bool IsAgainst => duel != null && duel.Role != DuelRole.Making;
    /// <summary>A mark that is left for somebody is made with one life, as theirs will be.</summary>
    public bool IsDuel => duel != null;
    public bool IsMaking => duel != null && duel.Role == DuelRole.Making;
    /// <summary>Whether to begin again is to try the same challenge.</summary>
    public bool Repeats => duel != null && duel.Role == DuelRole.Answering;

    /// <summary>What there is to say at the end has changed: the title, the line below it and the drawing.</summary>
    public event Action<string, string, string> Told;

    public HudDuel(RectTransform parent, SurvivalSession session, Action leave)
    {
        this.session = session;
        duel = session.Duel;
        if (!IsAgainst) return;
        Image panel = BerneoxUi.CreatePanel(parent, "Duel", BerneoxPalette.Night.WithAlpha(0.62f), 18f);
        panel.raycastTarget = false;
        panel.rectTransform.Place(1f, 1f, -24f, -206f, 158f, 100f).Apart();
        mine = AddSide(panel.transform, 0f, DuelTrack.MyFace, out _);
        theirs = AddSide(panel.transform, -48f, DuelTrack.TheirFace, out theirFace);
        theirs.text = duel.Game.Mark.ToString();
        if (!IsLive) return;

        RectTransform card = BerneoxUi.CreateDialog(parent, "Duel Wait", 640f, 330f, out wait);
        BerneoxUi.CreatePicture(card, DuelTrack.MyFace, true).rectTransform.Place(0.5f, 1f, -84f, 34f, 132f, 132f);
        BerneoxUi.CreatePicture(card, DuelTrack.TheirFace, true).rectTransform.Place(0.5f, 1f, 84f, 34f, 132f, 132f);
        waitTitle = BerneoxUi.CreateText(card, "Title", "Esperando a tu rival…", 40, BerneoxPalette.Mist, TextAnchor.MiddleCenter, UiWeight.SemiBold);
        waitTitle.rectTransform.Row(106f, 56f, 20f, 20f);
        waitDetail = BerneoxUi.CreateText(card, "Detail", "Empiezan a la vez, cada quien en su bosque.", 24, BerneoxPalette.Dim, TextAnchor.MiddleCenter);
        waitDetail.rectTransform.Row(164f, 40f, 20f, 20f);
        Button exit = BerneoxUi.CreateButton(card, "Salir al inicio", BerneoxPalette.Raised, BerneoxPalette.Mist, leave, 26);
        ((RectTransform)exit.transform).Place(0.5f, 0f, 0f, 28f, 300f, 76f);
    }

    private static Text AddSide(Transform panel, float top, string face, out Image picture)
    {
        picture = BerneoxUi.CreatePicture(panel, face);
        picture.rectTransform.Place(0f, 1f, 10f, top - 6f, 40f, 40f);
        Text points = BerneoxUi.CreateText(panel, face + " points", "0", 27, BerneoxPalette.Mist, TextAnchor.MiddleRight, UiWeight.SemiBold);
        points.rectTransform.Place(0f, 1f, 54f, top - 6f, 90f, 40f);
        return points;
    }

    /// <param name="over">The run has ended.</param>
    public void Tick(bool over)
    {
        if (!IsAgainst) return;
        if (IsWaiting) Wait();
        if (Time.unscaledTime < tellAt) return;
        tellAt = Time.unscaledTime + TellEvery;
        int score = session.CurrentResult().Score;
        DuelRoom room = IsLive ? DuelLink.Room : null;
        int other = room == null ? duel.Game.Mark : room.TheirMark;
        mine.text = score.ToString();
        theirs.text = other.ToString();
        mine.color = score > other ? BerneoxPalette.Lantern : BerneoxPalette.Mist;
        theirs.color = other > score ? BerneoxPalette.Lantern : BerneoxPalette.Mist;
        if (room == null) return;
        theirFace.color = Color.white.WithAlpha(room.TheyAreGone || room.IsShaky || room.Phase == DuelPhase.Lost ? 0.35f : 1f);
        room.Tell(session.Horde.Cycle.CompletedRounds, score);
        if (over && !ended) Say();
    }

    private void Wait()
    {
        // The curtain sets the time going when it opens.
        Time.timeScale = 0f;
        DuelRoom room = DuelLink.Room;
        if (room == null || room.Phase == DuelPhase.Lost)
        {
            if (shownCount == -2) return;
            shownCount = -2;
            waitTitle.text = "No se pudo jugar";
            waitDetail.text = room == null ? "La sala se ha cerrado." : room.Problem;
            return;
        }
        room.GetReady();
        if (room.Phase == DuelPhase.Playing)
        {
            wait.SetActive(false);
            Time.timeScale = 1f;
            return;
        }
        int count = room.Phase == DuelPhase.Counting ? Mathf.CeilToInt((float)room.StartsIn) : 0;
        if (count <= 0) waitTitle.text = room.TheyAreGone ? "Tu amigo tiene que volver…" : "Esperando a tu rival…";
        if (count <= 0 || count == shownCount) return;
        shownCount = count;
        waitTitle.text = "Empieza en " + count;
        BerneoxSound.Play(Sfx.Tick, 0.6f, 0f);
        UiMotion.Beat(waitTitle.rectTransform, 0.12f);
    }

    /// <summary>The run has ended: the other phone is told at once.</summary>
    public void Finish()
    {
        if (IsLive && DuelLink.Room != null) DuelLink.Room.Finish(session.CurrentResult().Score);
    }

    /// <summary>What there is to say now. While the other one is still standing it is said again each time that they win points.</summary>
    public void Say()
    {
        if (!IsAgainst || ended) return;
        int score = session.CurrentResult().Score, other = duel.Game.Mark;
        string note = string.Empty;
        if (IsLive)
        {
            DuelRoom room = DuelLink.Room;
            if (room == null || !room.TheyAreDone && room.Phase == DuelPhase.Lost && room.TheirMark == 0)
            {
                ended = true;
                Told?.Invoke("Sin respuesta de tu rival", "Hiciste " + DuelWords.Mark(DuelGame.Zombie, score) + ".", "moon");
                return;
            }
            other = room.TheirMark;
            if (!room.TheyAreDone && room.Phase != DuelPhase.Over && room.Phase != DuelPhase.Lost)
            {
                Told?.Invoke("Tu rival sigue en pie…", "Hiciste " + DuelWords.Mark(DuelGame.Zombie, score) + ". Tu rival lleva " + other + ".", DuelTrack.TheirFace);
                return;
            }
            if (!room.TheyAreDone) note = " Se fue antes de terminar.";
        }
        ended = true;
        DuelVerdict verdict = DuelWords.Judge(DuelGame.Zombie, score, other);
        Told?.Invoke(DuelWords.Title(DuelGame.Zombie, score, other), score + " contra " + other + ". " + DuelWords.Detail(DuelGame.Zombie, score, other) + note, verdict == DuelVerdict.Won ? "crown" : verdict == DuelVerdict.Lost ? "moon" : "zombie");
    }

    /// <summary>The run that has just ended, ready to be sent.</summary>
    public Challenge Played(RunResult run) => Challenge.OfZombie(run.hordesCleared, session.Seed, BerneoxDuels.EditionOf(DuelGame.Zombie), run.Score);

    /// <summary>The next run is this same challenge.</summary>
    public void Repeat() => BerneoxDuels.Prepare(duel);
}
