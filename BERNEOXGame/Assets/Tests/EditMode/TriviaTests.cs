using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Berneox.Trivia.Tests
{
    public sealed class TriviaTests
    {
        private static readonly string[] Categories = { "cultura", "tecnologia", "ciencia", "historia", "entretenimiento", "videojuegos", "deportes" };

        /// <summary>Like the first batch: two easy, two medium and one hard question of each subject.</summary>
        private static List<TriviaQuestion> Bank() =>
            (from category in Categories
             from n in Enumerable.Range(0, 5)
             select new TriviaQuestion
             {
                 id = category + n, category = category, difficulty = n / 2 + 1, question = "¿" + category + n + "?",
                 answers = new[] { "bien", "mal 1", "mal 2", "mal 3" }, source = "x"
             }).ToList();

        private static List<TriviaQuestion> Draw(int seed, params string[] recent) => TriviaDraw.Draw(Bank(), recent, new Random(seed));

        private static void AnswerAll(TriviaGame game, Func<int, bool> right)
        {
            while (game.Phase != TriviaPhase.Finished)
            {
                game.Answer(right(game.Index) ? game.RightAnswer : (game.RightAnswer + 1) % 4);
                game.Next();
            }
        }

        /// <summary>Four easy, four medium and two hard questions, to check the points.</summary>
        private static List<TriviaQuestion> FixedGame() =>
            Enumerable.Range(1, 3).SelectMany(d => Bank().Where(q => q.difficulty == d).Take(d < 3 ? 4 : 2)).ToList();

        [Test]
        public void EveryQuestionHasTheSameChanceInEveryPlace()
        {
            const int games = 7000;
            int[] times = new int[35];
            int[] first = new int[35];
            List<string> ids = Bank().Select(q => q.id).ToList();
            Random random = new Random(7);
            for (int game = 0; game < games; game++)
            {
                List<TriviaQuestion> drawn = TriviaDraw.Draw(Bank(), new string[0], random);
                Assert.That(drawn.Distinct().Count(), Is.EqualTo(10));
                first[ids.IndexOf(drawn[0].id)]++;
                foreach (TriviaQuestion question in drawn) times[ids.IndexOf(question.id)]++;
            }
            // 2000 times each, more or less, and any of the easy ones can be the first.
            Assert.That(times.Min(), Is.GreaterThan(1800));
            Assert.That(times.Max(), Is.LessThan(2200));
            int easiest = Bank().Min(q => q.difficulty);
            for (int i = 0; i < first.Length; i++)
                if (Bank()[i].difficulty == easiest) Assert.That(first[i], Is.GreaterThan(130));
        }

        [Test]
        public void TheQuestionsThatComeOutAreAskedFromEasyToHard()
        {
            bool mixed = false;
            for (int seed = 0; seed < 40; seed++)
            {
                List<int> difficulties = Draw(seed).Select(q => q.difficulty).ToList();
                Assert.That(difficulties, Is.Ordered);
                mixed |= difficulties.First() != difficulties.Last();
            }
            Assert.That(mixed);
        }

        [Test]
        public void EachQuestionHasALittleLessTime()
        {
            for (int i = 1; i < 10; i++) Assert.That(TriviaGame.SecondsFor(i, 10), Is.LessThan(TriviaGame.SecondsFor(i - 1, 10)));
            Assert.That((TriviaGame.SecondsFor(0, 10), TriviaGame.SecondsFor(9, 10), TriviaGame.SecondsFor(0, 1)), Is.EqualTo((20.0, 12.0, 20.0)));
        }

        [Test]
        public void NoQuestionComesBackInTheNextTwoGames()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                TriviaRecords records = new TriviaRecords();
                Random random = new Random(seed);
                List<string> seen = new List<string>();
                for (int game = 0; game < 12; game++)
                {
                    List<TriviaQuestion> drawn = TriviaDraw.Draw(Bank(), records.recent, random);
                    records.Remember(drawn);
                    seen.AddRange(drawn.Select(q => q.id));
                    List<string> lastThree = seen.Skip(Math.Max(0, seen.Count - 30)).ToList();
                    Assert.That(lastThree.Distinct().Count(), Is.EqualTo(lastThree.Count));
                }
                Assert.That(records.recent.Count, Is.EqualTo(20));
            }
        }

        [Test]
        public void AShortBankIsNotEnough()
        {
            Assert.That(TriviaDraw.IsEnough(Bank()));
            Assert.That(TriviaDraw.IsEnough(Bank().Take(30).ToList()));
            Assert.That(TriviaDraw.IsEnough(Bank().Take(29).ToList()), Is.False);
            Assert.That(TriviaDraw.IsEnough(new List<TriviaQuestion>()), Is.False);
            Assert.Throws<ArgumentException>(() => TriviaDraw.Draw(new List<TriviaQuestion>(), new string[0], new Random(1)));
        }

        [Test]
        public void ADraftIsNotReviewed()
        {
            TriviaQuestion question = Bank()[0];
            Assert.That(question.IsReviewed, Is.False);
            question.reviewer = "Alguien";
            Assert.That(question.IsReviewed, Is.False);
            question.reviewedOn = "2026-12-22";
            Assert.That(question.IsReviewed);
            question.source = "";
            Assert.That(question.IsReviewed, Is.False);
        }

        [Test]
        public void TheRightAnswerMovesAround()
        {
            int[] times = new int[4];
            for (int seed = 0; seed < 400; seed++)
            {
                TriviaGame game = new TriviaGame(Draw(seed), true, seed);
                Assert.That(game.Answers[game.RightAnswer], Is.EqualTo("bien"));
                Assert.That(game.Answers, Is.EquivalentTo(game.Question.answers));
                times[game.RightAnswer]++;
            }
            Assert.That(times.Min(), Is.GreaterThan(60));
        }

        [Test]
        public void PointsGrowWithDifficultyAndStreak()
        {
            TriviaGame perfect = new TriviaGame(FixedGame(), true, 1);
            AnswerAll(perfect, _ => true);
            // 4 × 100 + 4 × 150 + 2 × 200, and 10 + 20 + 30 + 40 + 5 × 50 for the streak.
            Assert.That(perfect.Score, Is.EqualTo(1750));
            Assert.That(perfect.BestStreak, Is.EqualTo(10));

            TriviaGame broken = new TriviaGame(FixedGame(), true, 1);
            AnswerAll(broken, i => i != 2);
            Assert.That(broken.Hits, Is.EqualTo(9));
            Assert.That(broken.BestStreak, Is.EqualTo(7));
            Assert.That(broken.Score, Is.EqualTo(1300 + 10 + 10 + 20 + 30 + 40 + 50 + 50));
        }

        [Test]
        public void TheTimeRunsOnlyWhileAsking()
        {
            TriviaGame game = new TriviaGame(Draw(2), true, 2);
            game.Tick(19.9);
            Assert.That(game.Phase, Is.EqualTo(TriviaPhase.Asking));
            game.Tick(0.2);
            Assert.That(game.Phase, Is.EqualTo(TriviaPhase.Explaining));
            Assert.That(game.ChosenAnswer, Is.EqualTo(-1));
            Assert.That(game.WasRight, Is.False);
            Assert.That(game.Answer(game.RightAnswer), Is.False, "too late");
            game.Tick(100.0);
            game.Next();
            Assert.That(game.Index, Is.EqualTo(1));
            Assert.That(game.SecondsLeft, Is.EqualTo(TriviaGame.SecondsFor(1, game.Count)).And.EqualTo(game.SecondsAllowed));

            TriviaGame relaxed = new TriviaGame(Draw(2), false, 2);
            relaxed.Tick(1000.0);
            Assert.That(relaxed.Phase, Is.EqualTo(TriviaPhase.Asking));
        }

        [Test]
        public void AQuestionCannotBeSkippedNorAnsweredTwice()
        {
            TriviaGame game = new TriviaGame(Draw(3), true, 3);
            game.Next();
            Assert.That(game.Index, Is.Zero);
            Assert.That(game.Answer((game.RightAnswer + 1) % 4));
            Assert.That(game.Answer(game.RightAnswer), Is.False);
            Assert.That(game.Score, Is.Zero);
        }

        [Test]
        public void RecordsKeepBothClocksApartAndCountSubjects()
        {
            TriviaRecords records = new TriviaRecords();
            TriviaGame half = new TriviaGame(FixedGame(), true, 4);
            AnswerAll(half, i => i % 2 == 0);
            Assert.That(records.Register(half), Is.EqualTo(TriviaRecordKind.None), "the first one is the baseline");
            TriviaGame perfect = new TriviaGame(FixedGame(), true, 5);
            AnswerAll(perfect, _ => true);
            Assert.That(records.Register(perfect), Is.EqualTo(TriviaRecordKind.Score | TriviaRecordKind.Streak));
            Assert.That(records.Register(half), Is.EqualTo(TriviaRecordKind.None));
            Assert.That(records.bestTimedScore, Is.EqualTo(1750));
            Assert.That(records.bestRelaxedScore, Is.Zero);
            Assert.That(records.asked.Sum(), Is.EqualTo(30));
            Assert.That(records.hits.Sum(), Is.EqualTo(20));
            Assert.That(records.gamesPlayed, Is.EqualTo(3));
        }

        // ---- Helps ---------------------------------------------------------------------------

        private static readonly TriviaHelp[] Helps = { TriviaHelp.Half, TriviaHelp.Swap, TriviaHelp.SecondChance, TriviaHelp.Double };

        private static TriviaGame Deal(int seed, bool timed = true, int practice = -1)
        {
            TriviaHand hand = TriviaDraw.Deal(Bank(), new string[0], new Random(seed));
            return new TriviaGame(hand.Questions, timed, seed, hand.Spares, practice);
        }

        /// <summary>Gets to a question with everything right, opening always the first book.</summary>
        private static void ReachQuestion(TriviaGame game, int index)
        {
            while (game.Index < index || game.Phase == TriviaPhase.Choosing)
            {
                if (game.Phase == TriviaPhase.Choosing) { game.OpenBook(0); continue; }
                game.Answer(game.RightAnswer);
                game.Next();
            }
        }

        private static int Wrong(TriviaGame game) => Enumerable.Range(0, 4).First(i => i != game.RightAnswer && !game.IsRemoved(i));
        private static int Left(TriviaGame game) => Enumerable.Range(0, 4).Count(i => !game.IsRemoved(i));

        [Test]
        public void EachHelpCanBeUsedOnlyOnce()
        {
            for (int seed = 0; seed < 60; seed++)
            {
                TriviaGame game = Deal(seed);
                Random random = new Random(seed);
                int[] used = new int[TriviaGame.HelpCount];
                while (game.Phase != TriviaPhase.Finished)
                {
                    if (game.Phase == TriviaPhase.Choosing) { game.OpenBook(random.Next(2)); continue; }
                    foreach (TriviaHelp help in Helps.OrderBy(_ => random.Next()))
                    {
                        bool could = game.CanUse(help);
                        Assert.That(game.Use(help), Is.EqualTo(could));
                        if (could) used[(int)help]++;
                        Assert.That(game.Use(help), Is.False, "twice in a row");
                    }
                    game.Answer(game.RightAnswer);
                    Assert.That(Helps.Any(game.CanUse), Is.False, "nothing can be used once it is answered");
                    game.Next();
                }
                Assert.That(used, Is.EqualTo(new[] { 1, 1, 1, 1 }));
                Assert.That(Helps.Select(game.StateOf), Is.All.EqualTo(TriviaHelpState.Spent));
                Assert.That(game.HelpsLeft, Is.Zero);
            }
        }

        [Test]
        public void HalfTakesTwoWrongAnswersAndNeverTheRightOne()
        {
            int[] gone = new int[4];
            for (int seed = 0; seed < 300; seed++)
            {
                TriviaGame game = Deal(seed);
                int right = game.RightAnswer;
                Assert.That(game.Use(TriviaHelp.Half));
                Assert.That(Left(game), Is.EqualTo(2));
                Assert.That(game.RightAnswer, Is.EqualTo(right));
                Assert.That(game.IsRemoved(right), Is.False);
                int removed = Enumerable.Range(0, 4).First(game.IsRemoved);
                Assert.That(game.Answer(removed), Is.False, "what is not there cannot be chosen");
                Assert.That(game.Phase, Is.EqualTo(TriviaPhase.Asking));
                for (int i = 0; i < 4; i++) if (game.IsRemoved(i)) gone[i]++;
                Assert.That(game.Answer(right) && game.WasRight);
                Assert.That(game.LastPoints, Is.EqualTo(TriviaGame.PointsFor(game.Question.difficulty)), "the help does not take points away");
                game.Next();
                Assert.That(Left(game), Is.EqualTo(4), "the next question has its four answers");
            }
            Assert.That(gone.Min(), Is.GreaterThan(100), "any of the places");
        }

        [Test]
        public void AQuestionIsChangedForAnotherOfItsLevelThatHasNotComeOut()
        {
            int sameSubject = 0;
            for (int seed = 0; seed < 200; seed++)
            {
                TriviaHand hand = TriviaDraw.Deal(Bank(), new string[0], new Random(seed));
                TriviaGame game = new TriviaGame(hand.Questions, true, seed, hand.Spares);
                ReachQuestion(game, seed % 10);
                TriviaQuestion old = game.Question;
                string[] before = game.Questions.Select(q => q.id).ToArray();
                if (!game.CanUse(TriviaHelp.Swap))
                {
                    Assert.That(hand.Spares.Count(q => q.difficulty == old.difficulty && !before.Contains(q.id)), Is.Zero, "only when there is no other");
                    continue;
                }
                game.Tick(5.0);
                Assert.That(game.Use(TriviaHelp.Swap));
                Assert.That(game.Phase, Is.EqualTo(TriviaPhase.Asking));
                Assert.That(before, Does.Not.Contain(game.Question.id));
                Assert.That(game.Question.difficulty, Is.EqualTo(old.difficulty));
                Assert.That(game.SecondsLeft, Is.EqualTo(game.SecondsAllowed), "there is a new text to read");
                Assert.That(game.Answers[game.RightAnswer], Is.EqualTo("bien"));
                if (game.Question.category == old.category) sameSubject++;
                Assert.That(game.Seen.Select(q => q.id), Does.Contain(old.id));
                AnswerWhatIsLeft(game);
                Assert.That(game.Questions.Select(q => q.id).Distinct().Count(), Is.EqualTo(10));
                Assert.That(game.Questions, Does.Not.Contain(old));
                Assert.That(Enumerable.Range(0, TriviaCategories.Count).Sum(game.AskedIn), Is.EqualTo(10), "the changed one does not count in its subject");
            }
            Assert.That(sameSubject, Is.GreaterThan(60), "the same subject is preferred");
        }

        private static void AnswerWhatIsLeft(TriviaGame game)
        {
            while (game.Phase != TriviaPhase.Finished)
            {
                if (game.Phase == TriviaPhase.Choosing) game.OpenBook(1);
                game.Answer(game.RightAnswer);
                game.Next();
            }
        }

        [Test]
        public void TheSecondChanceForgivesOneMistake()
        {
            TriviaGame game = Deal(3);
            game.Answer(game.RightAnswer);
            game.Next();
            int score = game.Score, worth = game.Worth;
            Assert.That(game.Use(TriviaHelp.SecondChance));
            Assert.That(game.StateOf(TriviaHelp.SecondChance), Is.EqualTo(TriviaHelpState.Active));
            game.Tick(game.SecondsLeft - 1.0);
            int miss = Wrong(game);
            Assert.That(game.Answer(miss));
            Assert.That(game.Phase, Is.EqualTo(TriviaPhase.Asking));
            Assert.That((game.HasMissed, game.MissedAnswer, game.IsRemoved(miss)), Is.EqualTo((true, miss, true)));
            Assert.That(game.SecondsLeft, Is.EqualTo(TriviaGame.SecondsAfterMiss));
            Assert.That(game.Answer(miss), Is.False);
            Assert.That(game.CanUse(TriviaHelp.Swap), Is.False, "a question that was failed does not disappear");
            Assert.That(game.Worth, Is.EqualTo(worth / 2));
            game.Answer(game.RightAnswer);
            Assert.That(game.WasRight);
            Assert.That(game.MarkOf(1), Is.EqualTo(TriviaMark.RightAtSecond));
            Assert.That(game.Score, Is.EqualTo(score + worth / 2));
            Assert.That((game.Streak, game.BestStreak, game.Hits), Is.EqualTo((1, 1, 2)), "the streak is kept, but it does not grow");

            TriviaGame twice = Deal(4);
            twice.Use(TriviaHelp.SecondChance);
            twice.Answer(Wrong(twice));
            twice.Answer(Wrong(twice));
            Assert.That(twice.Phase, Is.EqualTo(TriviaPhase.Explaining));
            Assert.That((twice.WasRight, twice.Score, twice.MarkOf(0)), Is.EqualTo((false, 0, TriviaMark.Wrong)), "only the first one is forgiven");
        }

        [Test]
        public void TheSecondChanceIsForOneQuestionAndAlsoForTheClock()
        {
            TriviaGame game = Deal(5);
            game.Use(TriviaHelp.SecondChance);
            game.Answer(game.RightAnswer);
            Assert.That(game.LastPoints, Is.EqualTo(100), "without a mistake it is worth the same");
            Assert.That(game.StateOf(TriviaHelp.SecondChance), Is.EqualTo(TriviaHelpState.Spent));
            game.Next();
            game.Answer(Wrong(game));
            Assert.That(game.Phase, Is.EqualTo(TriviaPhase.Explaining));

            TriviaGame slow = Deal(6);
            slow.Use(TriviaHelp.SecondChance);
            slow.Tick(100.0);
            Assert.That(slow.Phase, Is.EqualTo(TriviaPhase.Asking));
            Assert.That((slow.SecondsLeft, slow.MissedAnswer, Left(slow)), Is.EqualTo((TriviaGame.SecondsAfterMiss, -1, 4)));
            slow.Tick(100.0);
            Assert.That(slow.Phase, Is.EqualTo(TriviaPhase.Explaining));
        }

        [Test]
        public void HalfAfterAMistakeStillLeavesTwoAnswers()
        {
            for (int seed = 0; seed < 100; seed++)
            {
                TriviaGame game = Deal(seed);
                game.Use(TriviaHelp.SecondChance);
                game.Answer(Wrong(game));
                Assert.That(game.Use(TriviaHelp.Half));
                Assert.That(Left(game), Is.EqualTo(2));
                Assert.That(game.IsRemoved(game.RightAnswer), Is.False);
            }
        }

        [Test]
        public void DoubleIsEarnedWithAStreakAndDoublesOnlyOneQuestion()
        {
            TriviaGame game = Deal(7);
            Assert.That(game.StateOf(TriviaHelp.Double), Is.EqualTo(TriviaHelpState.Locked));
            Assert.That(game.Use(TriviaHelp.Double), Is.False);
            game.Answer(game.RightAnswer); game.Next();
            game.Answer(game.RightAnswer); game.Next();
            Assert.That(game.HasJustEarned, Is.False);
            game.Answer(game.RightAnswer);
            Assert.That(game.HasJustEarned);
            game.Next();
            if (game.Phase == TriviaPhase.Choosing) game.OpenBook(0);
            Assert.That(game.HasJustEarned, Is.False);
            int worth = game.Worth;
            Assert.That(game.Use(TriviaHelp.Double));
            Assert.That(game.Worth, Is.EqualTo(worth * 2));
            game.Answer(game.RightAnswer);
            Assert.That((game.LastPoints, game.LastStreakPoints), Is.EqualTo((worth * 2 + 30, 30)), "the streak is not doubled");
            game.Next();
            Assert.That(game.Worth, Is.EqualTo(TriviaGame.PointsFor(game.Question.difficulty)));
            game.Answer(Wrong(game)); game.Next();
            for (int i = 0; i < 4 && game.Phase != TriviaPhase.Finished; i++)
            {
                if (game.Phase == TriviaPhase.Choosing) game.OpenBook(0);
                game.Answer(game.RightAnswer);
                Assert.That(game.HasJustEarned, Is.False, "one per game");
                game.Next();
            }
            Assert.That(game.StateOf(TriviaHelp.Double), Is.EqualTo(TriviaHelpState.Spent));
        }

        [Test]
        public void AMistakeNeverTakesPointsAway()
        {
            for (int seed = 0; seed < 100; seed++)
            {
                TriviaGame game = Deal(seed, true, seed % 7);
                Random random = new Random(seed);
                int score = 0;
                while (game.Phase != TriviaPhase.Finished)
                {
                    if (game.Phase == TriviaPhase.Choosing) game.OpenBook(random.Next(2));
                    foreach (TriviaHelp help in Helps) if (random.Next(4) == 0) game.Use(help);
                    game.Answer(random.Next(4));
                    Assert.That(game.Score, Is.GreaterThanOrEqualTo(score));
                    Assert.That(game.Score - score, Is.EqualTo(game.Phase == TriviaPhase.Explaining ? game.LastPoints : 0));
                    score = game.Score;
                    game.Next();
                }
                Assert.That(Enumerable.Range(0, 10).Count(i => game.MarkOf(i) == TriviaMark.Right || game.MarkOf(i) == TriviaMark.RightAtSecond), Is.EqualTo(game.Hits));
            }
        }

        // ---- Books ---------------------------------------------------------------------------

        [Test]
        public void TheBooksComeThreeTimesWithDifferentSubjectsAndTheOtherOneIsHarderIfItCan()
        {
            int harder = 0, easier = 0, books = 0;
            for (int seed = 0; seed < 100; seed++)
            {
                TriviaGame game = Deal(seed);
                List<int> places = new List<int>();
                while (game.Phase != TriviaPhase.Finished)
                {
                    if (game.Phase == TriviaPhase.Choosing)
                    {
                        places.Add(game.Index);
                        TriviaQuestion coming = game.Question, a = game.Book(0), b = game.Book(1), other = a == coming ? b : a;
                        Assert.That(new[] { a, b }, Does.Contain(coming));
                        Assert.That(a.category, Is.Not.EqualTo(b.category));
                        Assert.That(other.difficulty, Is.InRange(coming.difficulty - 1, coming.difficulty + 1));
                        books++;
                        if (other.difficulty > coming.difficulty) harder++;
                        else if (other.difficulty < coming.difficulty) easier++;
                        double left = game.SecondsLeft;
                        game.Tick(100.0);
                        Assert.That(game.SecondsLeft, Is.EqualTo(left), "nobody is hurried to choose");
                        Assert.That(game.Answer(0) || Helps.Any(game.Use), Is.False);
                        int side = seed % 2;
                        TriviaQuestion chosen = game.Book(side);
                        Assert.That(game.OpenBook(side));
                        Assert.That(game.Question, Is.EqualTo(chosen));
                        Assert.That(game.SecondsLeft, Is.EqualTo(game.SecondsAllowed));
                        Assert.That(game.OpenBook(1 - side), Is.False);
                    }
                    game.Answer(game.RightAnswer);
                    game.Next();
                }
                Assert.That(places, Is.EqualTo(new[] { 3, 6, 9 }));
                Assert.That(game.Questions.Select(q => q.id).Distinct().Count(), Is.EqualTo(10));
            }
            Assert.That(harder, Is.GreaterThan(books / 2));
            Assert.That(easier, Is.LessThan(books / 20), "only when no other hard one is left");
        }

        [Test]
        public void TheSubjectToPractiseGivesMoreInItsBook()
        {
            int offered = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                TriviaGame game = Deal(seed, false, 3);
                while (game.Phase != TriviaPhase.Finished)
                {
                    if (game.Phase == TriviaPhase.Choosing)
                    {
                        int side = game.IsPractice(0) ? 0 : 1;
                        bool isPractice = game.Book(side).category == "historia";
                        Assert.That(game.IsPractice(side), Is.EqualTo(isPractice));
                        int told = game.BookPoints(side);
                        Assert.That(told, Is.EqualTo(TriviaGame.PointsFor(game.Book(side).difficulty) + (isPractice ? TriviaGame.PracticePoints : 0)));
                        game.OpenBook(side);
                        Assert.That(game.Worth, Is.EqualTo(told), "what the book said");
                        if (isPractice) offered++;
                    }
                    else if (game.Question.category == "historia") Assert.That(game.Worth, Is.EqualTo(TriviaGame.PointsFor(game.Question.difficulty)).Or.EqualTo(TriviaGame.PointsFor(game.Question.difficulty) + 50));
                    game.Answer(game.RightAnswer);
                    game.Next();
                }
            }
            Assert.That(offered, Is.GreaterThan(50), "at least once in almost every game");
        }

        [Test]
        public void WithTheSameSeedTheGameIsTheSame()
        {
            string Play(int seed)
            {
                TriviaGame game = Deal(seed);
                Random random = new Random(1);
                string told = string.Empty;
                while (game.Phase != TriviaPhase.Finished)
                {
                    if (game.Phase == TriviaPhase.Choosing)
                    {
                        told += "[" + game.Book(0).id + "|" + game.Book(1).id + "]";
                        game.OpenBook(random.Next(2));
                    }
                    foreach (TriviaHelp help in Helps) if (random.Next(3) == 0) game.Use(help);
                    told += game.Question.id + ":" + string.Join(",", game.Answers) + ":" + string.Concat(Enumerable.Range(0, 4).Select(i => game.IsRemoved(i) ? "x" : "o")) + ";";
                    game.Answer(random.Next(4));
                    if (game.Phase == TriviaPhase.Asking) game.Answer(game.RightAnswer);
                    game.Next();
                }
                return told + game.Score;
            }
            Assert.That(Play(11), Is.EqualTo(Play(11)));
            Assert.That(Play(11), Is.Not.EqualTo(Play(12)));
        }

        // ---- What is kept --------------------------------------------------------------------

        [Test]
        public void WithChangesAndBooksNothingComesBackInTheNextTwoGames()
        {
            for (int seed = 0; seed < 60; seed++)
            {
                TriviaRecords records = new TriviaRecords();
                Random random = new Random(seed);
                List<HashSet<string>> games = new List<HashSet<string>>();
                for (int n = 0; n < 10; n++)
                {
                    TriviaHand hand = TriviaDraw.Deal(Bank(), records.recent, random);
                    records.Remember(hand.Questions);
                    TriviaGame game = new TriviaGame(hand.Questions, true, seed, hand.Spares);
                    HashSet<string> read = new HashSet<string>();
                    while (game.Phase != TriviaPhase.Finished)
                    {
                        if (game.Phase == TriviaPhase.Choosing) game.OpenBook(random.Next(2));
                        read.Add(game.Question.id);
                        if (random.Next(5) == 0) game.Use(TriviaHelp.Swap);
                        read.Add(game.Question.id);
                        records.RememberAgain(game.Seen);
                        game.Answer(game.RightAnswer);
                        game.Next();
                    }
                    foreach (HashSet<string> earlier in games.Skip(Math.Max(0, games.Count - 2))) Assert.That(read.Overlaps(earlier), Is.False);
                    Assert.That(records.recent, Is.SupersetOf(read));
                    Assert.That(records.recent.Count, Is.LessThanOrEqualTo(TriviaDraw.MostSeenPerGame * 2));
                    games.Add(read);
                    records.Check();
                }
            }
        }

        [Test]
        public void ASmallBankHasNothingToChangeForButStillPlays()
        {
            List<TriviaQuestion> small = Bank().Take(30).ToList();
            TriviaHand hand = TriviaDraw.Deal(small, new string[0], new Random(1));
            Assert.That(hand.Spares, Is.Empty);
            TriviaGame game = new TriviaGame(hand.Questions, true, 1, hand.Spares);
            Assert.That(game.CanUse(TriviaHelp.Swap), Is.False);
            AnswerAll(game, _ => true);
            Assert.That(game.Hits, Is.EqualTo(10), "without books on the way");

            // An update took five questions away, and what is remembered is more than what the bank can spare.
            string[] recent = small.Take(22).Select(q => q.id).ToArray();
            List<string> drawn = TriviaDraw.Draw(small, recent, new Random(2)).Select(q => q.id).ToList();
            Assert.That(drawn.Distinct().Count(), Is.EqualTo(10));
            Assert.That(drawn.Intersect(recent), Is.EquivalentTo(recent.Take(2)), "the oldest ones come back first");
        }

        [Test]
        public void RightAnswersWithHelpAreCountedApart()
        {
            TriviaRecords records = new TriviaRecords();
            TriviaGame game = Deal(8);
            game.Use(TriviaHelp.Half);
            game.Answer(game.RightAnswer);
            int first = TriviaCategories.IndexOf(game.Question.category);
            Assert.That((game.HitsIn(first), game.HelpedIn(first)), Is.EqualTo((1, 1)));
            game.Next();
            AnswerWhatIsLeft(game);
            records.Register(game);
            Assert.That(records.hits.Sum(), Is.EqualTo(10), "they are right answers like the others");
            Assert.That(records.helped.Sum(), Is.EqualTo(1));
        }

        [Test]
        public void TheSubjectToPractiseIsTheOneThatIsKnownWorst()
        {
            TriviaRecords records = new TriviaRecords();
            Assert.That(records.SubjectToPractise(), Is.EqualTo(-1));
            records.asked = new[] { 10, 2, 10, 10, 0, 0, 0 };
            records.hits = new[] { 9, 0, 8, 8, 0, 0, 0 };
            Assert.That(records.SubjectToPractise(), Is.EqualTo(-1), "two questions say nothing, and the rest are well known");
            records.helped = new[] { 0, 0, 0, 4, 0, 0, 0 };
            Assert.That(records.SubjectToPractise(), Is.EqualTo(3), "the help is not knowledge");
            records.hits[0] = 1;
            Assert.That(records.SubjectToPractise(), Is.Zero);
        }

        [Test]
        public void OldRecordsStillLoadAndDamagedOnesAreCapped()
        {
            TriviaRecords old = new TriviaRecords { gamesPlayed = 4, bestTimedScore = 900, hits = new[] { 5, 0, 0, 0, 0, 0, 0 }, asked = new[] { 9, 0, 0, 0, 0, 0, 0 }, helped = null, recent = Bank().Take(20).Select(q => q.id).ToList() };
            old.Check();
            Assert.That((old.gamesPlayed, old.bestTimedScore, old.hits[0], old.asked[0], old.helped.Sum()), Is.EqualTo((4, 900, 5, 9, 0)));
            Assert.That(old.recent.Count, Is.EqualTo(20));
            old.Remember(Bank().Skip(20).Take(10));
            Assert.That(old.recent, Is.EqualTo(Bank().Skip(10).Take(20).Select(q => q.id)));

            TriviaRecords damaged = new TriviaRecords { hits = new[] { 3 }, asked = new[] { 5 }, helped = new[] { 9, 9 }, lastGame = int.MaxValue, recent = Enumerable.Range(0, 90).Select(i => "q" + i).ToList() };
            damaged.Check();
            Assert.That(damaged.helped, Is.EqualTo(new[] { 3, 0, 0, 0, 0, 0, 0 }));
            Assert.That((damaged.recent.Count, damaged.lastGame), Is.EqualTo((22, 11)));
            damaged.recent.Clear();
            damaged.RememberAgain(Bank().Take(10));
            Assert.That(damaged.recent.Count, Is.EqualTo(10));
        }

        // ---- What the results say ------------------------------------------------------------

        [Test]
        public void TheAdviceSaysWhatCouldGoBetter()
        {
            TriviaGame perfect = new TriviaGame(FixedGame(), true, 1);
            AnswerAll(perfect, _ => true);
            Assert.That(TriviaAdvice.For(perfect, 0, -1).Select(a => a.Kind), Is.EqualTo(new[] { TriviaAdviceKind.PerfectAlone }));

            TriviaGame helped = new TriviaGame(FixedGame(), true, 1);
            helped.Use(TriviaHelp.Half);
            AnswerAll(helped, _ => true);
            TriviaAdvice all = TriviaAdvice.For(helped, 0, -1)[0];
            Assert.That((all.Kind, all.Number), Is.EqualTo((TriviaAdviceKind.Perfect, 1)));

            // The sixth one fails: five in a row before it and four after it.
            TriviaGame cut = new TriviaGame(FixedGame(), true, 1);
            AnswerAll(cut, i => i != 5);
            List<TriviaAdvice> advice = TriviaAdvice.For(cut, cut.Score + 120, -1);
            Assert.That(advice.Select(a => (a.Kind, a.Number)), Is.EqualTo(new[] { (TriviaAdviceKind.NearRecord, 120), (TriviaAdviceKind.HelpsLeft, 3) }), "the two most useful, without the change that had nothing to change for");
            foreach (TriviaHelp help in Helps) Assert.That(cut.Use(help), Is.False, "the game is over");
            Assert.That(TriviaAdvice.For(cut, cut.Score + TriviaAdvice.Near + 1, 2).Select(a => a.Kind), Is.EqualTo(new[] { TriviaAdviceKind.HelpsLeft, TriviaAdviceKind.Practice }));

            TriviaGame spent = new TriviaGame(FixedGame(), true, 1);
            spent.Use(TriviaHelp.Half);
            spent.Use(TriviaHelp.SecondChance);
            for (; spent.Phase != TriviaPhase.Finished; spent.Next())
            {
                spent.Use(TriviaHelp.Double);
                spent.Answer(spent.Index == 5 ? Wrong(spent) : spent.RightAnswer);
            }
            List<TriviaAdvice> last = TriviaAdvice.For(spent, 0, -1);
            Assert.That(last.Last().Kind, Is.EqualTo(TriviaAdviceKind.BrokenStreak));
            Assert.That(last.Last().Number, Is.EqualTo(6));
        }
    }
}
