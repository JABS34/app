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

        [Test]
        public void EveryGameHasTheSameDifficultyAndAllTheSubjects()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                List<TriviaQuestion> drawn = Draw(seed);
                Assert.That(drawn.Select(q => q.difficulty), Is.EqualTo(new[] { 1, 1, 1, 1, 2, 2, 2, 2, 3, 3 }));
                Assert.That(drawn.Select(q => q.category).Distinct().Count(), Is.EqualTo(7));
            }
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
            Assert.That(TriviaDraw.IsEnough(Bank().Where(q => q.difficulty < 3).ToList()), Is.False);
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
            TriviaGame perfect = new TriviaGame(Draw(1), true, 1);
            AnswerAll(perfect, _ => true);
            // 4 × 100 + 4 × 150 + 2 × 200, and 10 + 20 + 30 + 40 + 5 × 50 for the streak.
            Assert.That(perfect.Score, Is.EqualTo(1750));
            Assert.That(perfect.BestStreak, Is.EqualTo(10));

            TriviaGame broken = new TriviaGame(Draw(1), true, 1);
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
            Assert.That(game.SecondsLeft, Is.EqualTo(20.0));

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
            TriviaGame half = new TriviaGame(Draw(4), true, 4);
            AnswerAll(half, i => i % 2 == 0);
            Assert.That(records.Register(half), Is.EqualTo(TriviaRecordKind.None), "the first one is the baseline");
            TriviaGame perfect = new TriviaGame(Draw(5), true, 5);
            AnswerAll(perfect, _ => true);
            Assert.That(records.Register(perfect), Is.EqualTo(TriviaRecordKind.Score | TriviaRecordKind.Streak));
            Assert.That(records.Register(half), Is.EqualTo(TriviaRecordKind.None));
            Assert.That(records.bestTimedScore, Is.EqualTo(1750));
            Assert.That(records.bestRelaxedScore, Is.Zero);
            Assert.That(records.asked.Sum(), Is.EqualTo(30));
            Assert.That(records.hits.Sum(), Is.EqualTo(20));
            Assert.That(records.gamesPlayed, Is.EqualTo(3));
        }
    }
}
