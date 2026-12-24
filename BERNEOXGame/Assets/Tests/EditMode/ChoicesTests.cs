using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Berneox.Choices.Tests
{
    public sealed class ChoicesTests
    {
        private static readonly string[] Categories = { "superpoderes", "viajes", "comida", "imposibles", "vida" };

        private static List<Dilemma> Bank() =>
            (from category in Categories
             from n in Enumerable.Range(0, 30)
             select new Dilemma { id = category + n, category = category, first = "a" + n, second = "b" + n }).ToList();

        /// <summary>Plays a round as the screen does: every dilemma counts as seen when it appears.</summary>
        private static List<Dilemma> Play(List<Dilemma> bank, int category, ChoicesRecords records, Random random)
        {
            List<Dilemma> drawn = ChoicesDraw.Draw(bank, category, records, random);
            records.StartRound();
            foreach (Dilemma dilemma in drawn) records.See(dilemma, bank);
            return drawn;
        }

        [Test]
        public void NothingComesBackUntilItsCategoryRunsOut()
        {
            for (int seed = 0; seed < 40; seed++)
            {
                List<Dilemma> bank = Bank();
                ChoicesRecords records = new ChoicesRecords();
                Random random = new Random(seed);
                Dictionary<string, List<string>> shown = Categories.ToDictionary(c => c, _ => new List<string>());
                for (int round = 0; round < 40; round++)
                {
                    // Mixed rounds and rounds of one category, in any order.
                    List<Dilemma> drawn = Play(bank, random.Next(-1, 5), records, random);
                    Assert.That(drawn.Count, Is.EqualTo(10));
                    Assert.That(drawn.Distinct().Count(), Is.EqualTo(10));
                    foreach (Dilemma dilemma in drawn) shown[dilemma.category].Add(dilemma.id);
                }
                for (int c = 0; c < Categories.Length; c++)
                {
                    List<string> all = shown[Categories[c]];
                    for (int start = 0; start < all.Count; start += 30)
                        Assert.That(all.Skip(start).Take(30).Distinct().Count(), Is.EqualTo(Math.Min(30, all.Count - start)));
                    Assert.That(records.completed[c], Is.EqualTo(all.Count / 30));
                    Assert.That(records.SeenIn(c, bank), Is.EqualTo(all.Count % 30));
                }
            }
        }

        [Test]
        public void TwoRoundsInARowShareNothing()
        {
            List<Dilemma> bank = Bank();
            ChoicesRecords records = new ChoicesRecords();
            Random random = new Random(3);
            List<Dilemma> before = Play(bank, 2, records, random);
            for (int round = 0; round < 30; round++)
            {
                List<Dilemma> now = Play(bank, 2, records, random);
                Assert.That(now.Intersect(before), Is.Empty);
                Assert.That(now.All(d => d.category == "comida"));
                before = now;
            }
        }

        [Test]
        public void EveryDilemmaHasTheSameChance()
        {
            List<Dilemma> bank = Bank();
            Dictionary<string, int> times = bank.ToDictionary(d => d.id, _ => 0);
            Random random = new Random(11);
            for (int round = 0; round < 6000; round++)
                foreach (Dilemma dilemma in ChoicesDraw.Draw(bank, DilemmaCategories.All, new ChoicesRecords(), random)) times[dilemma.id]++;
            // 400 times each, more or less.
            Assert.That(times.Values.Min(), Is.GreaterThan(300));
            Assert.That(times.Values.Max(), Is.LessThan(500));
        }

        [Test]
        public void BothOptionsAppearInBothPlaces()
        {
            int swapped = 0;
            for (int seed = 0; seed < 100; seed++)
            {
                ChoicesGame game = new ChoicesGame(Bank().Take(10), seed);
                foreach (ChoicesTurn turn in game.Turns)
                {
                    Assert.That(new[] { turn.Upper, turn.Lower }, Is.EquivalentTo(new[] { turn.Dilemma.first, turn.Dilemma.second }));
                    if (turn.Upper == turn.Dilemma.second) swapped++;
                }
            }
            Assert.That(swapped, Is.InRange(400, 600));
        }

        [TestCase(0, false), TestCase(4, false), TestCase(5, true), TestCase(10, true)]
        public void ARoundCountsWhenHalfOfItHasBeenChosen(int chosen, bool counts)
        {
            ChoicesGame game = new ChoicesGame(Bank().Take(10), 3);
            for (int i = 0; !game.IsFinished; i++)
            {
                game.Choose(i < chosen ? Choice.Upper : Choice.Skipped);
                game.Next();
            }
            Assert.That(game.Needed, Is.EqualTo(5));
            Assert.That(game.IsPlayed, Is.EqualTo(counts));
        }

        [Test]
        public void ADilemmaIsSettledOnlyOnce()
        {
            ChoicesGame game = new ChoicesGame(Bank().Take(3), 1);
            Assert.That(game.Current.Choice, Is.EqualTo(Choice.None), "nothing is chosen beforehand");
            game.Next();
            Assert.That(game.Index, Is.Zero, "it cannot be left without an answer");
            Assert.That(game.Choose(Choice.None), Is.False);
            Assert.That(game.Choose(Choice.Lower));
            Assert.That(game.Choose(Choice.Upper), Is.False);
            Assert.That(game.Current.Chosen, Is.EqualTo(game.Current.Lower));
            Assert.That(game.Current.Rejected, Is.EqualTo(game.Current.Upper));
            game.Next();
            Assert.That(game.Choose(Choice.Skipped));
            Assert.That(game.Current.Chosen, Is.Null);
            game.Next();
            game.Choose(Choice.Upper);
            game.Next();
            Assert.That(game.IsFinished);
            Assert.That(game.Choose(Choice.Upper), Is.False);
            Assert.That(game.Chosen, Is.EqualTo(2));
        }

        [Test]
        public void AShortBankIsNotEnough()
        {
            Assert.That(ChoicesDraw.IsEnough(Bank()));
            Assert.That(ChoicesDraw.IsEnough(Bank().Take(149).ToList()), Is.False);
            Assert.That(ChoicesDraw.IsEnough(new List<Dilemma>()), Is.False);
            Assert.Throws<ArgumentException>(() => ChoicesDraw.Draw(new List<Dilemma>(), DilemmaCategories.All, new ChoicesRecords(), new Random(1)));
            Assert.That(Bank()[0].IsReviewed, Is.False);
        }

        // ---- «¿Cuánto me conoces?» -----------------------------------------------------------

        private static PairGame Pair(int seed, int spares = 0) => new PairGame(Bank().Where((_, i) => i % 7 == 0).Take(10 + spares), "Ana", "Leo", seed);

        /// <summary>One whole decision. The guess is the right one or the other one, wherever they are.</summary>
        private static PairResult Turn(PairGame game, bool hit, bool vow = false, double seconds = 3.0, Choice choice = Choice.Upper)
        {
            string wanted = choice == Choice.Upper ? game.Upper : game.Lower;
            Assert.That(game.Answer(choice));
            Assert.That(game.Take());
            if (vow) Assert.That(game.Vow());
            Assert.That(game.Guess(game.Upper == wanted == hit ? Choice.Upper : Choice.Lower, seconds));
            PairResult result = game.Last;
            Assert.That(result.Answer, Is.EqualTo(wanted));
            Assert.That(result.IsHit, Is.EqualTo(hit));
            return result;
        }

        /// <summary>Everything that can be read from outside, written as text.</summary>
        private static string Seen(PairGame game) => string.Join("\n", typeof(PairGame).GetProperties().Select(p => p.Name + "=" + Told(p.GetValue(game))))
            + "\n" + game.NameOf(0) + game.NameOf(1) + game.HitsOf(0) + game.HitsOf(1) + game.GuessesOf(0) + game.GuessesOf(1) + Told(game.VowOf(0)) + Told(game.VowOf(1)) + game;
        private static string Told(object value) =>
            value is Dilemma d ? d.id : value is PairResult r ? r.Dilemma.id + r.Answer + r.Guess + r.IsHit + r.Line
            : value is IEnumerable<PairResult> all ? string.Join(",", all.Select(r => Told(r))) : value?.ToString() ?? "null";

        [Test]
        public void TheSecretChoiceCannotBeReadUntilItIsUncovered()
        {
            for (int seed = 0; seed < 60; seed++)
            {
                // The same game twice. Only what is chosen in secret is different.
                PairGame one = Pair(seed), other = Pair(seed);
                for (int i = 0; i < one.Count; i++)
                {
                    Assert.That(one.Answer(Choice.Upper));
                    Assert.That(other.Answer(Choice.Lower));
                    Assert.That(Seen(one), Is.EqualTo(Seen(other)), "while the phone changes hands");
                    Assert.That(one.Guess(Choice.Upper), Is.False, "nobody guesses before taking the phone");
                    one.Take();
                    other.Take();
                    Assert.That(Seen(one), Is.EqualTo(Seen(other)), "while the other one thinks");
                    Assert.That(one.Results.Count, Is.EqualTo(i));
                    one.Guess(Choice.Upper);
                    other.Guess(Choice.Upper);
                    Assert.That(one.Last.Answer, Is.Not.EqualTo(other.Last.Answer));
                    Assert.That(one.Last.IsHit, Is.Not.EqualTo(other.Last.IsHit));
                    one.Next();
                    // From here on they would not be alike, so the other one is played again up to this point.
                    other = Pair(seed);
                    foreach (PairResult known in one.Results)
                    {
                        other.Answer(other.Upper == known.Answer ? Choice.Upper : Choice.Lower);
                        other.Take();
                        other.Guess(other.Upper == known.Guess ? Choice.Upper : Choice.Lower);
                        other.Next();
                    }
                }
            }
        }

        [Test]
        public void ThePlaceOfTheFingerTellsNothing()
        {
            int same = 0, times = 0;
            for (int seed = 0; seed < 200; seed++)
            {
                PairGame game = Pair(seed);
                while (game.Stage != PairStage.Finished)
                {
                    string upper = game.Upper;
                    game.Answer(Choice.Upper);
                    game.Take();
                    if (game.Upper == upper) same++;
                    times++;
                    game.Guess(Choice.Upper);
                    game.Next();
                }
            }
            Assert.That((double)same / times, Is.InRange(0.45, 0.55));
        }

        [Test]
        public void TheyTakeTurnsAndThePhoneChangesHandsOncePerDecision()
        {
            PairGame game = Pair(5);
            Assert.That(game.Count, Is.EqualTo(10));
            for (int i = 0; i < game.Count; i++)
            {
                Assert.That(game.Stage, Is.EqualTo(PairStage.Answer));
                Assert.That(game.Index, Is.EqualTo(i));
                Assert.That(game.Answering, Is.EqualTo(i % 2));
                Assert.That(game.Guessing, Is.Not.EqualTo(game.Answering));
                int guessing = game.Guessing;
                PairResult result = Turn(game, true);
                Assert.That(result.Guessing, Is.EqualTo(guessing));
                game.Next();
                // Whoever guessed has the phone, and is the next one to choose.
                if (game.Stage != PairStage.Finished) Assert.That(game.Answering, Is.EqualTo(guessing));
            }
            Assert.That(game.Stage, Is.EqualTo(PairStage.Finished));
            Assert.That(game.GuessesOf(0), Is.EqualTo(5));
            Assert.That(game.GuessesOf(1), Is.EqualTo(5));
            Assert.That(game.Results.Select(r => r.Dilemma.id).Distinct().Count(), Is.EqualTo(10));
        }

        [Test]
        public void EachStepWaitsForItsMoment()
        {
            PairGame game = Pair(2);
            Assert.That(game.Take(), Is.False);
            Assert.That(game.Vow(), Is.False);
            Assert.That(game.Guess(Choice.Upper), Is.False);
            Assert.That(game.Answer(Choice.None), Is.False);
            Assert.That(game.Answer(Choice.Skipped), Is.False);
            game.Next();
            Assert.That(game.Stage, Is.EqualTo(PairStage.Answer));
            Assert.That(game.Last, Is.Null);
            Assert.That(game.Percent, Is.Zero);
            game.Answer(Choice.Lower);
            Assert.That(game.Answer(Choice.Upper), Is.False, "a second touch does not change the secret");
            Assert.That(game.Swap(), Is.False);
            game.Take();
            Assert.That(game.Guess(Choice.Skipped), Is.False);
            game.Guess(Choice.Lower);
            Assert.That(game.Guess(Choice.Upper), Is.False);
            Assert.That(game.Results.Count, Is.EqualTo(1));
        }

        [TestCase(0, 0), TestCase(3, 30), TestCase(7, 70), TestCase(10, 100)]
        public void ThePercentageIsWhatTheyGuessedAndNothingElse(int hits, int percent)
        {
            PairGame game = Pair(8);
            // The hand in the fire is for laughing: it does not move the figure.
            for (int i = 0; game.Stage != PairStage.Finished; i++)
            {
                Turn(game, i < hits, game.Index < 2);
                game.Next();
            }
            Assert.That(game.Percent, Is.EqualTo(percent));
            Assert.That(game.Hits, Is.EqualTo(hits));
            Assert.That(game.HitsOf(0) + game.HitsOf(1), Is.EqualTo(hits));
            Assert.That(game.HitsOf(1), Is.EqualTo((hits + 1) / 2), "the second one guesses the first decision");
            Assert.That(PairLines.Verdict(percent), Is.Not.Empty);
        }

        [Test]
        public void ADecisionCanBeSwappedThreeTimes()
        {
            PairGame game = Pair(4, 9);
            Assert.That(game.Count, Is.EqualTo(10));
            HashSet<string> shown = new HashSet<string> { game.Dilemma.id };
            for (int i = 0; i < PairGame.Spares; i++)
            {
                Assert.That(game.Swap());
                Assert.That(shown.Add(game.Dilemma.id), "another one every time");
                Assert.That(game.Index, Is.Zero);
            }
            Assert.That(game.Swap(), Is.False);
            while (game.Stage != PairStage.Finished)
            {
                Turn(game, true);
                game.Next();
                shown.Add(game.Dilemma.id);
            }
            Assert.That(shown.Count, Is.EqualTo(13));
            Assert.That(game.Results.Count, Is.EqualTo(10));
            Assert.That(Pair(1).Swap(), Is.False, "without spares there is nothing to swap for");
            Assert.That(new PairGame(Bank().Take(7), "", "", 1).Count, Is.EqualTo(6), "both guess the same number of times");
            Assert.Throws<ArgumentException>(() => new PairGame(Bank().Take(1), "", "", 1));
        }

        [Test]
        public void EachOneHasASingleHandToPutInTheFire()
        {
            PairGame game = Pair(6);
            game.Answer(Choice.Upper);
            game.Take();
            Assert.That(game.CanVow && game.Vow() && game.IsVowed);
            Assert.That(game.Vow() && !game.IsVowed, "it can be taken out before guessing");
            game.Guess(Choice.Upper);
            Assert.That(game.VowOf(1), Is.Null);
            game.Next();
            Turn(game, false, true);
            Assert.That(game.VowOf(0), Is.EqualTo(game.Last));
            Assert.That(game.IsVowed, Is.False);
            game.Next();
            Turn(game, true, true);
            game.Next();
            for (; game.Stage != PairStage.Finished; game.Next())
            {
                game.Answer(Choice.Upper);
                game.Take();
                Assert.That(game.Vow(), Is.False, "both have already used theirs");
                game.Guess(Choice.Upper);
            }
            Assert.That(game.Results.Count(r => r.Vowed), Is.EqualTo(2));
        }

        [Test]
        public void TheSurpriseIsTheMissThatWasSaidWithTheLeastDoubt()
        {
            PairGame game = Pair(9);
            double[] times = { 5, 2, 9, 4, 1, 3, 3, 3, 3, 8 };
            for (int i = 0; i < 10; i++, game.Next()) Turn(game, i > 3, false, times[i]);
            Assert.That(game.Surprise, Is.EqualTo(game.Results[1]));
            Assert.That(game.Hardest, Is.EqualTo(game.Results[9]));
            Assert.That(PairLines.Tale(game.Surprise, "Ana", "Leo"), Is.EqualTo("En 2 segundos, Ana dijo «" + game.Results[1].Guess + "». Leo eligió «" + game.Results[1].Answer + "»."));
            Assert.That(game.Invitation, Does.Contain("Leo"));

            game = Pair(9);
            for (int i = 0; i < 10; i++, game.Next()) Turn(game, i > 3, i == 2, times[i]);
            Assert.That(game.Surprise, Is.EqualTo(game.Results[2]), "the hand in the fire comes first");
            Assert.That(PairLines.Tale(game.Surprise, "Ana", "Leo"), Does.StartWith("Ana puso la mano en el fuego por «"));

            game = Pair(9);
            for (int i = 0; i < 10; i++, game.Next()) Turn(game, true, false, times[i]);
            Assert.That(game.Surprise, Is.Null);
            Assert.That(PairLines.Tale(game.Hardest, "Leo", "Ana"), Is.EqualTo("Ana eligió «" + game.Hardest.Answer + "». Leo dio con ello en 9 segundos."));
            Assert.That(game.Invitation, Is.Not.Empty);
        }

        [Test]
        public void WhatIsSaidFitsAndIsNotRepeatedInAGame()
        {
            for (int seed = 0; seed < 300; seed++)
            {
                Random random = new Random(seed);
                PairGame game = new PairGame(Bank().Take(10), "Maximilian", "Maximilian", seed);
                HashSet<string> said = new HashSet<string>();
                int row = 0;
                string before = null;
                while (game.Stage != PairStage.Finished)
                {
                    PairResult result = Turn(game, random.Next(100) < seed % 101, random.Next(4) == 0 && game.Index < 2);
                    row = result.IsHit ? row + 1 : 0;
                    Assert.That(result.Streak, Is.EqualTo(row));
                    Assert.That(said.Add(result.Line), result.Line);
                    Assert.That(result.Line, Does.Not.Contain("{"));
                    Assert.That(result.Line.Length, Is.LessThanOrEqualTo(72), result.Line);
                    Assert.That(result.Word.Length, Is.LessThanOrEqualTo(16), result.Word);
                    Assert.That(result.Word, Is.Not.EqualTo(before));
                    if (row >= PairLines.StreakFrom && !result.Vowed) Assert.That(result.Word, Is.EqualTo("¡" + row + " seguidas!"));
                    before = result.Word;
                    game.Next();
                }
                Assert.That(game.Invitation, Does.Not.Contain("{"));
            }
        }

        [Test]
        public void AGameForTwoSharesNothingWithTheRoundBefore()
        {
            List<Dilemma> bank = Bank();
            ChoicesRecords records = new ChoicesRecords();
            Random random = new Random(21);
            List<string> before = new List<string>();
            for (int round = 0; round < 40; round++)
            {
                PairGame game = new PairGame(ChoicesDraw.Draw(bank, 3, records, random, PairGame.Spares), "", "", round);
                records.StartRound();
                records.See(game.Dilemma, bank);
                for (int swaps = random.Next(4); swaps > 0 && game.Swap(); swaps--) records.See(game.Dilemma, bank);
                while (game.Stage != PairStage.Finished)
                {
                    Turn(game, true);
                    game.Next();
                    if (game.Stage != PairStage.Finished) records.See(game.Dilemma, bank);
                }
                Assert.That(records.last.Count, Is.InRange(10, 13));
                Assert.That(records.last.Intersect(before), Is.Empty);
                before = records.last.ToList();
            }
            Assert.That(ChoicesDraw.Draw(bank, 3, new ChoicesRecords(), random, 90).Count, Is.EqualTo(30), "spares are only given when there are");
        }

        [TestCase("ana", "Ana"), TestCase("  josé   luis ", "José Luis"), TestCase("ÑOÑO", "Ñoño"), TestCase("Maximiliano", "Maximilian"), TestCase("maría josé p", "María José")]
        [TestCase("<b>Leo</b>", "Bleob"), TestCase("a{0}b", "Ab"), TestCase("R2-D2", "Rd"), TestCase("\u202eevil\n", "Evil"), TestCase("😀", ""), TestCase("", ""), TestCase(null, "")]
        public void ANameOnlyHasLettersAndFits(string written, string name)
        {
            Assert.That(PairNames.Clean(written), Is.EqualTo(name));
            Assert.That(PairNames.Clean(name), Is.EqualTo(name), "cleaning it again changes nothing");
        }

        [Test]
        public void ANameIsWrittenKeyByKey()
        {
            string name = "";
            foreach (char key in " MARIA") name = PairNames.Type(name, key);
            Assert.That(name, Is.EqualTo("Maria"));
            name = PairNames.Accent(PairNames.Erase(name));
            Assert.That(name, Is.EqualTo("Marí"));
            name = PairNames.Type(PairNames.Type(PairNames.Type(name, 'A'), ' '), ' ');
            Assert.That(name, Is.EqualTo("María "));
            foreach (char key in "JOSEFINA") name = PairNames.Type(name, key);
            Assert.That(name, Is.EqualTo("María Jose"));
            Assert.That(PairNames.Accent("Lu"), Is.EqualTo("Lú"));
            Assert.That(PairNames.Accent("Lú"), Is.EqualTo("Lü"));
            Assert.That(PairNames.Accent("Lü"), Is.EqualTo("Lu"));
            Assert.That(PairNames.Accent("A"), Is.EqualTo("Á"));
            Assert.That(PairNames.Accent("Al"), Is.EqualTo("Al"));
            Assert.That(PairNames.Accent(PairNames.Erase("")), Is.Empty);
            Assert.That(PairNames.Type("Maximilia", ' '), Is.EqualTo("Maximilia"), "a space with no room for the next letter");
            foreach (char key in PairNames.Keys) Assert.That(PairNames.Type("", key), Is.EqualTo(key.ToString()));
        }

        [Test]
        public void WithoutANameEachOneIsCalledLikeTheirDrawing()
        {
            Assert.That(PairNames.Both("", null), Is.EqualTo(new[] { "Gato", "Pez" }));
            Assert.That(PairNames.Both("ana", ""), Is.EqualTo(new[] { "Ana", "Pez" }));
            Assert.That(PairNames.Both("ana", "ANA"), Is.EqualTo(new[] { "Ana", "Ana 2" }), "two people with the same name are told apart");
            Assert.That(PairNames.Both("pez", ""), Is.EqualTo(new[] { "Pez", "Pez 2" }));
        }

        [Test]
        public void NeitherTheNamesNorTheChoicesAreKept()
        {
            // What is saved has these fields and no other, and none of them can hold a name or a choice.
            Assert.That(typeof(ChoicesRecords).GetFields().Where(f => !f.IsLiteral).Select(f => f.Name), Is.EquivalentTo(new[] { "rounds", "completed", "seen", "last" }));
            foreach (Type type in new[] { typeof(PairGame), typeof(PairResult), typeof(ChoicesPortrait) }) Assert.That(type.GetCustomAttributes(typeof(SerializableAttribute), false), Is.Empty);
        }

        // ---- Portrait ------------------------------------------------------------------------

        private static ChoicesGame Round(IEnumerable<Dilemma> dilemmas, params double[] seconds)
        {
            ChoicesGame game = new ChoicesGame(dilemmas, 3);
            foreach (double time in seconds)
            {
                // A negative time stands for one that was skipped.
                game.Choose(time < 0.0 ? Choice.Skipped : game.Index % 2 == 0 ? Choice.Upper : Choice.Lower, Math.Abs(time));
                game.Next();
            }
            return game;
        }

        [Test]
        public void ThePortraitOnlyTellsWhatWasDone()
        {
            ChoicesGame game = Round(Bank().Take(10), 3, 4, 1.2, 3, -30, 3, 9, 3, -0.1, 3);
            ChoicesPortrait portrait = new ChoicesPortrait(game.Turns);
            Assert.That(portrait.Quickest, Is.EqualTo(game.Turns[2]));
            Assert.That(portrait.Slowest, Is.EqualTo(game.Turns[6]), "what was skipped does not count");
            Assert.That(portrait.Detail, Is.Null);
        }

        [Test]
        public void ThePortraitSaysNothingWithoutEnoughToSayIt()
        {
            Assert.That(new ChoicesPortrait(Round(Bank().Take(10), 3, 3.5, 4, 3, 3, 4, 4.5, 3, 4, 3).Turns).IsEmpty, "all took about the same");
            Assert.That(new ChoicesPortrait(Round(Bank().Take(10), 1, 9, 1, 9, -1, -1, -1, -1, -1, -1).Turns).IsEmpty, "four choices are too few");
            Assert.That(new ChoicesPortrait(new List<ChoicesTurn>()).IsEmpty);
        }

        [Test]
        public void ThePortraitComparesTopicsAndDoors()
        {
            // Three of food at once and three journeys with calm.
            IEnumerable<Dilemma> mixed = Bank().Where(d => d.category == "comida").Take(3).Concat(Bank().Where(d => d.category == "viajes").Take(3)).ToList();
            Assert.That(new ChoicesPortrait(Round(mixed, 1, 2, 1, 6, 7, 6).Turns).Detail, Is.EqualTo("Al grano en «Comida», con calma en «Viajes»."));
            Assert.That(new ChoicesPortrait(Round(mixed, 3, 3, 3, 4, 4, 4).Turns).Detail, Is.Null);

            ChoicesGame game = new ChoicesGame(Bank().Take(10), 1);
            for (int i = 0; !game.IsFinished; i++, game.Next()) game.Choose(i < 2 ? Choice.Upper : Choice.Lower, 2.0);
            ChoicesPortrait portrait = new ChoicesPortrait(game.Turns);
            Assert.That(portrait.Quickest, Is.Null);
            Assert.That(portrait.Detail, Is.EqualTo("Abriste la puerta de abajo 8 de 10 veces, ¡y se sortean!"));
        }
    }
}
