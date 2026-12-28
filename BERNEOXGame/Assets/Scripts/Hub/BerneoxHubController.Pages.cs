using System;
using System.Collections.Generic;
using System.Linq;
using Berneox.Account;
using Berneox.Choices;
using Berneox.Device;
using Berneox.Memory;
using Berneox.Progress;
using Berneox.Piano;
using Berneox.Trivia;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Profile, with the medals and the records of each game, and settings.</summary>
public sealed partial class BerneoxHubController
{
    private const float RowGap = 16f;

    /// <summary>Game whose medals the profile shows.</summary>
    private BerneoxGame profile;
    private Medal chosenMedal;
    private bool showingRecords;
    private bool showingMore;
    private bool confirmingReset;
    private float scrolled;
    /// <summary>True while a page is drawn because somebody has just come to it.</summary>
    private bool arriving;
    private RectTransform scrollPage;
    /// <summary>What the last try to enter with Google had to say.</summary>
    private string accountNote, forgetNote;
    private bool confirmingForget;
    private bool askingGoogle;
    /// <summary>The setting that was just touched: its switch slides instead of jumping.</summary>
    private string touched;

    // ---- Profile -------------------------------------------------------------------------

    private void BuildProfile(RectTransform parent)
    {
        List<BerneoxGame> playable = BerneoxCatalog.Games.Where(g => g.IsPlayable).ToList();
        int won = playable.Sum(g => Medals.Won(records, g.Id)), all = playable.Count * Medals.PerGame;
        AddHeading(parent, "Perfil");
        RectTransform page = BuildScroll(parent, 160f);
        float top = 0f;

        Image band = BerneoxUi.CreatePanel(page, "Medals", theme.Raised.WithAlpha(0.84f), 40f);
        band.raycastTarget = false;
        band.rectTransform.Row(top, 212f, Margin, Margin);
        Text total = BerneoxUi.CreateText(band.transform, "Won", won.ToString(), 150, theme.Highlight, TextAnchor.MiddleLeft, UiWeight.Display);
        total.rectTransform.Place(0f, 0.5f, 40f, 0f, 170f, 180f);
        if (arriving) UiMotion.Count(total, won, "", 0.2f);
        BerneoxUi.CreateText(band.transform, "All", "de " + all + " medallas", 50, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(38f, 60f, 220f, 30f);
        BerneoxUi.CreateText(band.transform, "Days", daily.completed == 0 ? "Tu camino empieza hoy" : Counted(daily.completed, "día del camino", "días del camino"), 38, theme.Dim)
            .rectTransform.Row(96f, 50f, 220f, 30f);
        AddBar(band.transform, 164f, 220f, 40f, (float)won / all, theme.Highlight);
        top += 212f + 24f;
        AddAccount(page, ref top);

        RectTransform tabs = BerneoxUi.CreateRect(page, "Tabs").Row(top, TokenSize, Margin, Margin);
        for (int i = 0; i < playable.Count; i++) AddTab(tabs, i, playable.Count, playable[i]);
        top += TokenSize + 26f;

        BerneoxUi.CreateText(page, "Game", profile.Title, 84, theme.Text, TextAnchor.MiddleLeft, UiWeight.Display).rectTransform.Row(top, 100f, Margin, Margin);
        top += 108f;
        AddFigures(page, top, Figures(profile.Id));
        top += 220f + 34f;
        AddMedals(page, ref top);

        AddLink(page, ref top, showingRecords ? "Ocultar los récords" : "Ver todos los récords", () =>
        {
            showingRecords = !showingRecords;
            Rebuild();
        });
        if (showingRecords) AddRecords(page, ref top);
        page.sizeDelta = new Vector2(page.sizeDelta.x, top + 30f);
    }

    /// <summary>Who plays on this device. Signing in is offered here too, for whoever began as a guest.</summary>
    private void AddAccount(RectTransform page, ref float top)
    {
        PlayerAccount account = BerneoxAccount.Current;
        bool google = account.Kind == AccountKind.Google, offered = !google && BerneoxAccount.OffersGoogle;
        float height = offered ? 320f : 160f;
        Image panel = BerneoxUi.CreatePanel(page, "Account", theme.Raised.WithAlpha(0.84f), 40f);
        panel.raycastTarget = false;
        panel.rectTransform.Row(top, height, Margin, Margin);
        top += height + 34f;
        string name = google ? account.name.Length > 0 ? account.name : "Tu cuenta de Google" : "Juegas como invitado";
        string detail = accountNote ?? (google ? "Tus récords siguen en este dispositivo." : offered ? "Para mejorar o comprar algo hará falta tu cuenta." : "Tus récords se guardan en este dispositivo.");
        BerneoxUi.CreatePicture(panel.transform, google ? "crown" : "cat", true).rectTransform.Place(0f, 1f, 30f, -28f, 104f, 104f);
        float right = google ? 260f : 30f;
        BerneoxUi.CreateText(panel.transform, "Name", name, 46, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(26f, 56f, 160f, right);
        BerneoxUi.CreateText(panel.transform, "Detail", detail, 36, theme.Dim).rectTransform.Row(82f, 50f, 160f, right);
        if (google)
        {
            Button leave = BerneoxUi.CreateButton(panel.transform, "Cerrar sesión", theme.Selected, theme.Text, () =>
            {
                BerneoxAccount.Leave();
                accountNote = null;
                Rebuild();
            }, 36, 30f);
            ((RectTransform)leave.transform).Place(1f, 0.5f, -30f, 0f, 220f, 96f);
        }
        else if (offered)
        {
            Button enter = BerneoxUi.CreateButton(panel.transform, askingGoogle ? "Esperando a Google…" : "Entrar con Google", Color.white, BerneoxPalette.Hex(0x1F1F1F), EnterWithGoogle, 44, 36f).Reaching(10f);
            ((RectTransform)enter.transform).Row(168f, 122f, 30f, 30f);
            BerneoxUi.CreateImage(enter.transform, "Google", Resources.Load<Sprite>("BERNEOX/Logo/Google"), Color.white).rectTransform.Place(0f, 0.5f, 40f, 0f, 56f, 56f);
        }
    }

    /// <summary>Google Play asks for a way to delete the account from the app itself.</summary>
    private void AddForget(RectTransform page, ref float top)
    {
        AddLink(page, ref top, confirmingForget ? "Toca otra vez para borrar tu cuenta" : "Borrar mi cuenta de BERNEOX", () =>
        {
            if (!confirmingForget)
            {
                confirmingForget = true;
                Rebuild();
                return;
            }
            confirmingForget = false;
            TicketStore.Forget(done =>
            {
                if (done) BerneoxAccount.Leave();
                forgetNote = done ? "Tu cuenta se ha borrado." : "No se pudo borrar. Comprueba la conexión y prueba otra vez.";
                if (this != null && !leaving) Rebuild();
            });
        });
        if (confirmingForget) AddParagraph(page, ref top, 106f, "Se borra del servidor con los billetes comprados que te queden. Los que ganaste jugando y tus récords siguen aquí.");
    }

    private void EnterWithGoogle()
    {
        if (askingGoogle) return;
        askingGoogle = true;
        accountNote = null;
        Rebuild();
        BerneoxAccount.EnterWithGoogle(problem =>
        {
            askingGoogle = false;
            accountNote = string.IsNullOrEmpty(problem) ? null : problem;
            // The answer can come when the player is already somewhere else.
            if (this != null && !leaving) Rebuild();
        });
    }

    private void AddTab(RectTransform tabs, int index, int count, BerneoxGame game)
    {
        bool active = game == profile;
        Image token = CreateToken(tabs, game, active, 1f);
        token.rectTransform.Place(count == 1 ? 0f : index / (count - 1f), 0.5f, 0f, 0f, TokenSize, TokenSize);
        BerneoxUi.MakeButton(token, () =>
        {
            profile = game;
            chosenMedal = null;
            Rebuild();
        });
    }

    /// <summary>The five medals of the game. Touching one tells how it is won; the next one is chosen at first.</summary>
    private void AddMedals(RectTransform page, ref float top)
    {
        List<Medal> medals = Medals.Of(profile.Id).ToList();
        if (chosenMedal == null) chosenMedal = medals.FirstOrDefault(m => !m.IsWon(records)) ?? medals[medals.Count - 1];
        const float size = 160f;
        RectTransform row = BerneoxUi.CreateRect(page, "Row").Row(top, size, Margin, Margin);
        for (int i = 0; i < medals.Count; i++)
        {
            Medal medal = medals[i];
            bool won = medal.IsWon(records), active = medal == chosenMedal;
            RectTransform cell = BerneoxUi.CreateRect(row, "Cell").Place(i / (medals.Count - 1f), 0.5f, 0f, 0f, size, size);
            Image face = BerneoxUi.CreatePicture(cell, won ? "medal_won" : "medal_rest");
            face.name = medal.Title;
            face.rectTransform.Fill();
            BerneoxUi.CreateIcon(face.transform, medal.Icon, won ? BerneoxPalette.Hex(0x6B3A08) : BerneoxPalette.Mist.WithAlpha(0.45f), active).rectTransform.Fill(47f, 47f, 47f, 47f);
            if (arriving) UiMotion.Pop(cell, 0.28f + 0.06f * i);
            if (!won && medal.Progress(records) > 0)
            {
                Image done = BerneoxUi.CreateImage(cell, "Done", BerneoxUi.Ring, theme.Gold);
                done.rectTransform.Fill();
                done.type = Image.Type.Filled;
                done.fillMethod = Image.FillMethod.Radial360;
                done.fillOrigin = (int)Image.Origin360.Top;
                done.fillAmount = (float)medal.Progress(records) / medal.Target;
            }
            if (active) BerneoxUi.CreatePanel(cell, "Here", theme.Text, 5f).rectTransform.Place(0.5f, 0f, 0f, -24f, 60f, 10f);
            BerneoxUi.MakeButton(face, () =>
            {
                chosenMedal = medal;
                Rebuild();
                if (won) sparks.Burst(sparks.PlaceOf(cell), theme.Gold, 16, 480f);
            });
        }
        top += size + 40f;

        Image card = BerneoxUi.CreatePanel(page, "Medal", theme.Raised.WithAlpha(0.84f), 36f);
        card.raycastTarget = false;
        card.rectTransform.Row(top, 186f, Margin, Margin);
        int progress = chosenMedal.Progress(records);
        bool complete = progress >= chosenMedal.Target;
        BerneoxUi.CreateText(card.transform, "Title", chosenMedal.Title, 50, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(22f, 60f, 36f, 220f);
        BerneoxUi.CreateText(card.transform, "Detail", chosenMedal.Detail, 40, theme.Dim).rectTransform.Row(80f, 52f, 36f, 36f);
        BerneoxUi.CreateText(card.transform, "Count", complete ? "Ganada" : chosenMedal.Target == 1 ? string.Empty : progress + " de " + chosenMedal.Target, 40, complete ? theme.Good : theme.Dim,
            TextAnchor.MiddleRight, UiWeight.SemiBold).rectTransform.Row(24f, 56f, 640f, 36f);
        AddBar(card.transform, 148f, 36f, 36f, (float)progress / chosenMedal.Target, complete ? theme.Good : theme.Highlight);
        top += 186f + 20f;
    }

    private void AddBar(Transform parent, float top, float left, float right, float share, Color color)
    {
        Image track = BerneoxUi.CreatePanel(parent, "Track", theme.Selected, 6f);
        track.raycastTarget = false;
        track.rectTransform.Row(top, 12f, left, right);
        if (share <= 0f) return;
        Image fill = BerneoxUi.CreatePanel(track.transform, "Fill", color, 6f);
        fill.raycastTarget = false;
        fill.rectTransform.Fill();
        fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp(share, 0.02f, 1f), 1f);
    }

    /// <summary>The three figures that matter in each game, as pairs of value and name.</summary>
    private string[] Figures(string game)
    {
        switch (game)
        {
            case "piano":
                return new[] { records.Piano.BestScore.ToString(), "Puntos", records.Piano.Stars.ToString(), "Estrellas", records.Piano.bestStreak.ToString(), "Mejor racha" };
            case "memory":
                return new[] { records.Memory.timed.highestLevel.ToString(), "Nivel con límite", records.Memory.relaxed.highestLevel.ToString(), "Nivel sin límite", records.BoardsSolved.ToString(), "Tableros" };
            case "trivia":
                return new[] { Mathf.Max(records.Trivia.bestTimedScore, records.Trivia.bestRelaxedScore).ToString(), "Puntos", records.Trivia.bestStreak.ToString(), "Mejor racha", records.RightAnswers.ToString(), "Aciertos" };
            case "choices":
                return new[] { records.Choices.rounds.ToString(), "Rondas", records.TopicsCompleted.ToString(), "Temas enteros" };
            default:
                return new[] { records.Survival.bestHordesCleared.ToString(), "Hordas", HudFormat.Clock(records.Survival.bestSeconds), "Mejor tiempo", records.Survival.bestScore.ToString(), "Puntos" };
        }
    }

    private void AddFigures(RectTransform parent, float top, string[] pairs)
    {
        RectTransform row = BerneoxUi.CreateRect(parent, "Figures").Row(top, 220f, Margin, Margin);
        for (int i = 0; i < pairs.Length; i += 2)
            BerneoxUi.CreateFigure(row, pairs[i], pairs[i + 1], theme).rectTransform.Column(i / 2, pairs.Length / 2, 20f);
    }

    private void AddRecords(RectTransform page, ref float top)
    {
        switch (profile.Id)
        {
            case "piano":
                AddRecord(page, ref top, "Total", string.Empty, string.Empty, theme.Dim);
                AddRecord(page, ref top, "Partidas", records.Piano.gamesPlayed.ToString(), string.Empty, theme.Text);
                AddRecord(page, ref top, "Teclas", records.Piano.totalKeys.ToString(), string.Empty, theme.Text);
                AddRecord(page, ref top, "Canciones", PianoSongs.All.Count(records.Piano.IsOpen) + " de " + PianoSongs.All.Count, string.Empty, theme.Text);
                AddRecord(page, ref top, "Coronas", records.Piano.Crowns.ToString(), string.Empty, theme.Text);
                AddRecord(page, ref top, "Paisajes", records.Piano.landscapes + " de " + PianoRoute.Places, string.Empty, theme.Text);
                AddRecord(page, ref top, "Puntos", PianoScreen.Name(PianoMode.Normal), PianoScreen.Name(PianoMode.Calm), theme.Dim);
                foreach (PianoSongRecord best in records.Piano.songs.OrderByDescending(s => s.bestScore).Take(4))
                    AddRecord(page, ref top, PianoSongs.Find(best.id).Title, Measured(best.bestScore, string.Empty), Measured(best.bestCalmScore, string.Empty), theme.Text);
                break;
            case "memory":
                AddRecord(page, ref top, "Tablero", "Con límite", "Sin límite", theme.Dim);
                for (int i = 0; i < MemoryLevels.Sizes.Length; i++)
                    AddRecord(page, ref top, MemoryLevels.Sizes[i].ToString(), Describe(records.Memory.timed.sizes[i]), Describe(records.Memory.relaxed.sizes[i]), theme.Text);
                break;
            case "trivia":
                AddRecord(page, ref top, "Tema", "Aciertos", string.Empty, theme.Dim);
                for (int i = 0; i < TriviaCategories.Count; i++)
                {
                    int asked = records.Trivia.asked[i], hits = records.Trivia.hits[i];
                    AddRecord(page, ref top, TriviaCategories.Names[i], asked == 0 ? "–" : hits + " de " + asked, asked == 0 ? string.Empty : Mathf.RoundToInt(hits * 100f / asked) + " %", theme.Text);
                }
                break;
            case "choices":
                AddRecord(page, ref top, "Tema", "Vistas", string.Empty, theme.Dim);
                for (int i = 0; i < DilemmaCategories.Count; i++)
                {
                    int times = records.Choices.completed[i];
                    AddRecord(page, ref top, DilemmaCategories.Names[i], ChoicesScreen.Progress(records.Choices, i), times == 0 ? string.Empty : times == 1 ? "1 vez entero" : times + " veces entero", theme.Text);
                }
                AddParagraph(page, ref top, 56f, "Lo que eliges no se guarda.");
                break;
            default:
                AddRecord(page, ref top, "Total", string.Empty, string.Empty, theme.Dim);
                AddRecord(page, ref top, "Partidas", records.Survival.runsPlayed.ToString(), string.Empty, theme.Text);
                AddRecord(page, ref top, "Zombis", records.Survival.totalZombies.ToString(), string.Empty, theme.Text);
                AddRecord(page, ref top, "Recursos", records.Survival.totalResources.ToString(), string.Empty, theme.Text);
                AddRecord(page, ref top, "Tiempo", HudFormat.Clock(records.Survival.totalSeconds), string.Empty, theme.Text);
                break;
        }
    }

    private static string Measured(int value, string unit) => value == 0 ? "–" : value + unit;

    private static string Describe(MemorySizeRecord best) =>
        best.timesSolved == 0 ? "–" : MemoryScreen.Clock(best.bestMilliseconds) + ", " + MemoryScreen.Mistakes(best.fewestMistakes).ToLowerInvariant();

    private static void AddRecord(RectTransform parent, ref float top, string name, string first, string second, Color ink)
    {
        // The long titles of some songs take two lines.
        float height = name.Length > 18 ? 116f : 72f;
        BerneoxUi.CreateText(parent, "Name", name, 42, ink, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Place(0f, 1f, Margin, -top, 366f, height);
        BerneoxUi.CreateText(parent, "First", first, 40, ink).rectTransform.Row(top, height, 430f, 330f);
        BerneoxUi.CreateText(parent, "Second", second, 40, ink).rectTransform.Row(top, height, 750f, 20f);
        top += height;
    }

    // ---- Settings ------------------------------------------------------------------------

    private void BuildSettings(RectTransform parent)
    {
        AddHeading(parent, "Ajustes");
        RectTransform page = BuildScroll(parent, 160f);
        float top = 0f;
        AddToggle(page, ref top, "Efectos de sonido", "Golpes, avisos y botones", BerneoxPreferences.Effects, value => BerneoxPreferences.Effects = value);
        AddToggle(page, ref top, "Música y ambiente", "También los sonidos del bosque", BerneoxPreferences.Music, value => BerneoxPreferences.Music = value);
        AddToggle(page, ref top, "Tema oscuro", "De noche junto a la hoguera, o al amanecer", BerneoxPreferences.DarkTheme, value => BerneoxPreferences.DarkTheme = value);
        AddToggle(page, ref top, "Letra grande", "En Trivia y en ¿Qué prefieres?", BerneoxPreferences.LargeText, value => BerneoxPreferences.LargeText = value);
        AddToggle(page, ref top, "Movimiento reducido", "Sin viajes de cámara ni balanceos", BerneoxPreferences.ReducedMotion, value => BerneoxPreferences.ReducedMotion = value);

        AddLink(page, ref top, showingMore ? "Menos opciones" : "Más opciones", () =>
        {
            showingMore = !showingMore;
            confirmingReset = confirmingForget = false;
            forgetNote = null;
            Rebuild();
        });
        if (showingMore)
        {
            AddPicture(page, ref top);
            AddParagraph(page, ref top, 154f, BerneoxAccount.OffersGoogle
                ? "Los récords y estos ajustes se guardan en tu dispositivo. Si entras con Google, aquí solo se guarda tu nombre." + (TicketStore.IsConnected ? " El servidor guarda cuántos billetes compraste, sin tu nombre ni tu correo." : "")
                : "Los récords y estos ajustes se guardan en tu dispositivo. BERNEOX no pide datos personales" + (BerneoxWallet.Keys.HasAds ? "." : " ni usa internet."));
            if (BerneoxWallet.Keys.HasAds)
            {
                AddParagraph(page, ref top, 154f, "Los anuncios son de Google AdMob y solo salen cuando tú los pides para seguir una partida. No son personalizados.");
                if (RewardedAds.OffersPrivacy) AddLink(page, ref top, "Privacidad de los anuncios", RewardedAds.OpenPrivacy);
            }
            AddLink(page, ref top, "Condiciones, privacidad y devoluciones", () => LegalPage.Open(theme));
            if (forgetNote != null) AddParagraph(page, ref top, 106f, forgetNote);
            if (TicketStore.IsConnected && BerneoxAccount.Current.Kind == AccountKind.Google) AddForget(page, ref top);
            Button reset = BerneoxUi.CreateButton(page, confirmingReset ? "Toca otra vez para borrarlos" : "Borrar mis récords",
                confirmingReset ? theme.Alert : theme.Raised, confirmingReset ? theme.Background : theme.Text, ResetRecords, 44, 36f);
            ((RectTransform)reset.transform).Row(top, 132f, Margin, Margin);
            top += 132f + 34f;
            AddParagraph(page, ref top, 106f, "COINS: aún no se pueden ganar. Ni las COINS ni los billetes se cambian por dinero.");
            AddParagraph(page, ref top, 156f, "Versión " + Application.version + ", en desarrollo. Letras: Londrina Solid y Barlow Semi Condensed, con licencia OFL.");
        }
        page.sizeDelta = new Vector2(page.sizeDelta.x, top + 30f);
    }

    private void AddToggle(RectTransform parent, ref float top, string title, string detail, bool value, Action<bool> change)
    {
        Image row = BerneoxUi.CreatePanel(parent, title, theme.Raised.WithAlpha(0.84f), 36f);
        row.rectTransform.Row(top, 158f, Margin, Margin);
        top += 158f + RowGap;
        BerneoxUi.CreateText(row.transform, "Title", title, 46, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(24f, 58f, 36f, 210f);
        BerneoxUi.CreateText(row.transform, "Detail", detail, 37, theme.Dim).rectTransform.Row(82f, 50f, 36f, 190f);
        Image track = BerneoxUi.CreatePanel(row.transform, "Switch", value ? theme.Text : theme.Selected, 38f);
        track.raycastTarget = false;
        track.rectTransform.Place(1f, 0.5f, -36f, 0f, 136f, 76f);
        RectTransform knob = BerneoxUi.CreateImage(track.transform, "Knob", BerneoxUi.Circle, value ? theme.Background : theme.Dim).rectTransform;
        knob.Place(value ? 1f : 0f, 0.5f, value ? -8f : 8f, 0f, 60f, 60f);
        if (touched == title)
        {
            touched = null;
            UiMotion.Slide(knob, value ? -60f : 60f, 0f);
        }
        BerneoxUi.MakeButton(row, () =>
        {
            change(!value);
            touched = title;
            Rebuild();
        });
    }

    /// <summary>How detailed the 3D scenes are. The phone decides unless somebody wants something else.</summary>
    private void AddPicture(RectTransform parent, ref float top)
    {
        PictureDetail? chosen = BerneoxPreferences.Picture;
        Image row = BerneoxUi.CreatePanel(parent, "Picture", theme.Raised.WithAlpha(0.84f), 36f);
        row.rectTransform.Row(top, 306f, Margin, Margin);
        top += 306f + RowGap;
        BerneoxUi.CreateText(row.transform, "Title", "Calidad de imagen", 46, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(24f, 58f, 36f, 36f);
        BerneoxUi.CreateText(row.transform, "Detail", chosen.HasValue ? "Si algo va lento, vuelve a Automática" : "La mejor que va fluida aquí: " + PictureLevel.NameOf(PictureLook.Detail), 37, theme.Dim)
            .rectTransform.Row(82f, 50f, 36f, 36f);
        var choices = new (string Name, PictureDetail? Value)[] { ("Automática", null), ("Ligera", PictureDetail.Light), ("Completa", PictureDetail.Full) };
        float wide = (1080f - Margin * 2f - 36f * 2f - 16f * 2f) / 3f;
        for (int i = 0; i < choices.Length; i++)
        {
            PictureDetail? value = choices[i].Value;
            bool selected = chosen == value;
            Button pick = BerneoxUi.CreateButton(row.transform, choices[i].Name, selected ? theme.Text : theme.Selected, selected ? theme.Background : theme.Text, () =>
            {
                if (BerneoxPreferences.Picture == value) return;
                BerneoxPreferences.Picture = value;
                FramePace.Refit();
                Rebuild();
            }, 40, 28f);
            ((RectTransform)pick.transform).Place(0f, 1f, 36f + i * (wide + 16f), -146f, wide, 132f);
        }
    }

    private void ResetRecords()
    {
        if (confirmingReset)
        {
            PlayerProgress.Delete();
            records = PlayerProgress.Load();
            daily = PlayerProgress.RefreshDaily(records, out _);
            // The pass begins to count from here. Otherwise the next game would only fill the hole.
            BerneoxPass.Refresh(records, daily);
        }
        confirmingReset = !confirmingReset;
        Rebuild();
    }

    // ---- Shared pieces -------------------------------------------------------------------

    private void AddHeading(RectTransform parent, string text) =>
        BerneoxUi.CreateText(parent, text, text, 104, theme.Text, TextAnchor.MiddleLeft, UiWeight.Display).rectTransform.Row(24f, 120f, Margin, Margin);

    private void AddParagraph(RectTransform parent, ref float top, float height, string text)
    {
        BerneoxUi.CreateText(parent, "Paragraph", text, 40, theme.Dim, TextAnchor.UpperLeft).rectTransform.Row(top, height, Margin, Margin);
        top += height + 10f;
    }

    /// <summary>Text that opens or closes something.</summary>
    private void AddLink(RectTransform parent, ref float top, string label, Action onClick)
    {
        Image area = BerneoxUi.CreatePanel(parent, label, Color.clear, 30f);
        area.rectTransform.Row(top, 136f, Margin, Margin);
        BerneoxUi.CreateText(area.transform, "Label", label, 44, theme.Link, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Fill();
        BerneoxUi.MakeButton(area, onClick);
        top += 136f;
    }

    /// <summary>A page that may be taller than the screen, between the heading and the navigation.</summary>
    private RectTransform BuildScroll(RectTransform parent, float top)
    {
        Image area = BerneoxUi.CreateImage(parent, "Scroll", null, Color.clear);
        area.raycastTarget = true;
        area.rectTransform.Fill(0f, top, 0f, NavigationHeight + 24f);
        area.gameObject.AddComponent<RectMask2D>();
        RectTransform page = scrollPage = BerneoxUi.CreateRect(area.transform, "Page").Row(0f, 100f);
        ScrollRect scroll = area.gameObject.AddComponent<ScrollRect>();
        scroll.content = page;
        scroll.viewport = area.rectTransform;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        // Rebuilding must not lose the place where the player was.
        page.anchoredPosition = new Vector2(0f, scrolled);
        scroll.onValueChanged.AddListener(_ => scrolled = page.anchoredPosition.y);
        return page;
    }
}
