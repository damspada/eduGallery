using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace EduGallery.Tests
{
    /// <summary>
    /// Fast tests of the game rules, without a scene: points, medals, colours, names of files, time format.
    /// Run them from Window > General > Test Runner > EditMode.
    /// </summary>
    public class RulesTest
    {
        [Test]
        public void PointsForSolving_FastIsWorthMoreThanSlow()
        {
            Assert.AreEqual(150, ScoreManager.PointsForSolving(0f, 100, 50, 90f), "Solved at once: full bonus.");
            Assert.AreEqual(125, ScoreManager.PointsForSolving(45f, 100, 50, 90f), "Half the time: half the bonus.");
            Assert.AreEqual(100, ScoreManager.PointsForSolving(300f, 100, 50, 90f), "Very slow: no bonus, never less.");
        }

        [Test]
        public void Medal_DependsOnHintsAndMistakes()
        {
            Assert.AreEqual(ResultsBoard.Medal.Gold, ResultsBoard.MedalFor(new PuzzleRecord { attempts = 1 }));
            Assert.AreEqual(ResultsBoard.Medal.Silver, ResultsBoard.MedalFor(new PuzzleRecord { attempts = 0, hintUsed = true }));
            Assert.AreEqual(ResultsBoard.Medal.Silver, ResultsBoard.MedalFor(new PuzzleRecord { attempts = 3 }));
            Assert.AreEqual(ResultsBoard.Medal.Bronze, ResultsBoard.MedalFor(new PuzzleRecord { attempts = 4, hintUsed = true }));
        }

        [Test]
        public void ColourMixing_FollowsThePrimaryColours()
        {
            Color orange = ColorMixPuzzle.ColorOf(Pigment.Red | Pigment.Yellow);
            Color green = ColorMixPuzzle.ColorOf(Pigment.Yellow | Pigment.Blue);
            Color violet = ColorMixPuzzle.ColorOf(Pigment.Red | Pigment.Blue);
            Assert.Greater(orange.r, orange.b, "Orange is red and yellow, not blue.");
            Assert.Greater(green.g, green.r, "Green is mostly green.");
            Assert.Greater(violet.b, violet.g, "Violet has blue, not green.");
            Assert.AreNotEqual(orange, green);
        }

        [Test]
        public void Slug_MakesFileNames()
        {
            Assert.AreEqual("modern_art", Sounds.Slug("Modern Art"));
            Assert.AreEqual("david_s_material", Sounds.Slug("David's material"));
            Assert.AreEqual("", Sounds.Slug(null));
        }

        [Test]
        public void Clock_ShowsMinutesAndSeconds()
        {
            Assert.AreEqual("00:00", TimeFormat.Clock(0f));
            Assert.AreEqual("01:05", TimeFormat.Clock(65.9f));
            Assert.AreEqual("12:00", TimeFormat.Clock(720f));
        }
    }

    /// <summary>The save file and the CSV of the sessions, in a temporary folder.</summary>
    public class SaveSystemTest
    {
        [SetUp]
        public void SetUp() => TestData.UseTemporaryFolder();

        [TearDown]
        public void TearDown() => TestData.RemoveTemporaryFolder();

        [Test]
        public void Checkpoint_IsSavedAndCleared()
        {
            SaveSystem.SaveCheckpoint(2, 340, 125f, new RunRecord { artworkIds = { "MonaLisa" } });
            SaveData data = SaveSystem.Load();
            Assert.IsTrue(data.hasCheckpoint);
            Assert.AreEqual(2, data.checkpointRoom);
            Assert.AreEqual(340, data.checkpointScore);
            CollectionAssert.AreEqual(new[] { "MonaLisa" }, data.checkpointRun.artworkIds);

            SaveSystem.ClearCheckpoint();
            Assert.IsFalse(SaveSystem.Load().hasCheckpoint);
        }

        [Test]
        public void FinishedRun_UpdatesTheRecordsAndTheCsv()
        {
            var run = new RunRecord { date = "2026-12-18 10:00", score = 900, seconds = 600f };
            run.puzzles.Add(new PuzzleRecord { puzzleId = "Venus jigsaw", room = "Renaissance", attempts = 1, seconds = 40f });
            SaveSystem.SaveRun(run);
            SaveSystem.SaveRun(new RunRecord { date = "2026-12-18 11:00", score = 700, seconds = 500f });

            SaveData data = SaveSystem.Load();
            Assert.AreEqual(2, data.runs.Count);
            Assert.AreEqual(900, data.bestScore, "The best score is the highest one.");
            Assert.AreEqual(500f, data.bestSeconds, "The best time is the shortest one.");
            string[] csv = File.ReadAllLines(SaveSystem.CsvPath);
            Assert.AreEqual("date,score,total_seconds,artworks_read,puzzle,room,attempts,hint_used,puzzle_seconds", csv[0]);
            StringAssert.Contains("Venus jigsaw,Renaissance,1,0,40.0", csv[1]);
        }

        [Test]
        public void BrokenSaveFile_StartsFresh()
        {
            File.WriteAllText(Path.Combine(SaveSystem.Folder, "edugallery_save.json"), "{ this is not json");
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("could not be read"));
            SaveData data = SaveSystem.Load();
            Assert.IsNotNull(data);
            Assert.AreEqual(0, data.runs.Count);
        }
    }
}
