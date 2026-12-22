using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EduGallery.Tests
{
    /// <summary>Pause menu, lost objects, restarting a room, and the sound and voice files.</summary>
    public class PolishTest
    {
        [SetUp]
        public void UseTemporarySaveFolder() => TestData.UseTemporaryFolder();

        [TearDown]
        public void RemoveTemporarySaveFolder() => TestData.RemoveTemporaryFolder();

        private static IEnumerator LoadMuseum()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("Museum");
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator PauseMenu_StopsAndResumesTheGame()
        {
            yield return LoadMuseum();
            GameManager.Instance.StartNewGame();
            yield return null;

            Assert.IsNotNull(PauseMenu.Instance, "The pause menu is created by itself.");
            PauseMenu.Instance.Open();
            yield return null;
            Assert.IsTrue(PauseMenu.IsOpen);
            Assert.AreEqual(0f, Time.timeScale, "The game stops while the menu is open.");
            Assert.IsTrue(AudioListener.pause, "The sounds of the world stop.");
            float clock = GameManager.Instance.ElapsedSeconds;
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(clock, GameManager.Instance.ElapsedSeconds, "The clock of the score does not run.");

            PauseMenu.Instance.Close();
            yield return null;
            Assert.IsFalse(PauseMenu.IsOpen);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(AudioListener.pause);
        }

        [UnityTest]
        public IEnumerator EveryGrabbableKnowsItsRoom_AndComesBackWhenLost()
        {
            yield return LoadMuseum();
            GameManager.Instance.StartNewGame();
            yield return null;

            Grabbable[] all = Object.FindObjectsByType<Grabbable>(FindObjectsSortMode.None);
            Assert.IsNotEmpty(all);
            string[] homeless = all.Where(g => g.HomeRoom == null).Select(g => g.name).ToArray();
            Assert.IsEmpty(homeless, "Objects outside every room: " + string.Join(", ", homeless));
            Assert.IsFalse(all.Any(g => g.IsLost()), "No object is lost at the start.");

            // The golden key of the tutorial is dropped behind the wall of the lobby.
            RoomManager lobby = GameManager.Instance.rooms[0];
            Grabbable key = all.First(g => g.HomeRoom == lobby && g.CanBeGrabbed);
            Vector3 home = key.transform.position;
            Assert.IsTrue(RoomArea.TryGet(lobby, out Bounds inside));
            bool recovered = false;
            void OnRecovered(Grabbable g) => recovered |= g == key;
            GameEvents.ObjectRecovered += OnRecovered;
            key.Body.isKinematic = true;
            key.transform.position = new Vector3(inside.center.x, inside.min.y + 1f, inside.max.z + 0.6f);

            float waited = 0f;
            while (!recovered && waited < 5f)
            {
                waited += Time.deltaTime;
                yield return null;
            }
            GameEvents.ObjectRecovered -= OnRecovered;
            Assert.IsTrue(recovered, "The lost key came back by itself.");
            Assert.Less(Vector3.Distance(home, key.transform.position), 0.01f, "The key is in its place again.");
        }

        [UnityTest]
        public IEnumerator RestartRoom_PlaysTheSameRoomAgain()
        {
            yield return LoadMuseum();
            GameManager game = GameManager.Instance;
            game.StartNewGame();
            yield return null;
            game.GoToNextRoom();
            yield return null;
            Assert.AreEqual(1, game.CurrentRoomIndex);

            game.RestartRoom();
            yield return null;
            yield return null;
            yield return null;
            Assert.AreNotSame(game, GameManager.Instance, "The scene was loaded again.");
            Assert.AreEqual(GameState.Playing, GameManager.Instance.State);
            Assert.AreEqual(1, GameManager.Instance.CurrentRoomIndex, "The player is back at the start of the room.");
            SaveSystem.ClearCheckpoint();
        }

        [UnityTest]
        public IEnumerator ContinuedGame_DoesNotCountAnArtworkTwice()
        {
            yield return LoadMuseum();
            GameManager game = GameManager.Instance;
            game.StartNewGame();
            yield return null;
            game.GoToNextRoom();
            yield return null;
            ArtworkDisplay display = Object.FindObjectsByType<ArtworkDisplay>(FindObjectsSortMode.None)
                .First(d => d.artwork != null);
            display.Interact();
            int scoreAfterReading = ScoreManager.Instance.Score;
            display.Interact();
            game.GoToNextRoom();   // checkpoint at the door of the next room
            yield return null;

            game.RestartRoom();     // loads the scene again and continues from the checkpoint
            yield return null;
            yield return null;
            yield return null;
            Assert.AreEqual(scoreAfterReading, ScoreManager.Instance.Score, "The checkpoint kept the score.");
            ArtworkDisplay again = Object.FindObjectsByType<ArtworkDisplay>(FindObjectsSortMode.None)
                .First(d => d.artwork == display.artwork);
            again.Interact();
            Assert.AreEqual(scoreAfterReading, ScoreManager.Instance.Score, "An artwork read before gives no points again.");
            Assert.AreEqual(1, SessionTracker.Instance.Snapshot().artworksRead, "The artwork is counted once.");
            SaveSystem.ClearCheckpoint();
        }

        [UnityTest]
        public IEnumerator PaintBall_WeakThrowTowardsTheCanvas_HitsATarget()
        {
            yield return LoadMuseum();
            GameManager.Instance.StartNewGame();
            yield return null;
            var puzzle = Object.FindAnyObjectByType<PaintThrowPuzzle>();
            puzzle.Activate();
            PaintBall ball = Object.FindObjectsByType<PaintBall>(FindObjectsSortMode.None).First();
            var grabbable = ball.GetComponent<Grabbable>();

            // A weak, slightly crooked throw, like a hand that lets go too early: on its own it would fall short.
            grabbable.NotifyGrabbed();
            grabbable.NotifyReleased();
            Vector3 toCanvas = puzzle.CanvasCenter - grabbable.Body.position;
            toCanvas.y = 0f;
            grabbable.Body.linearVelocity = Quaternion.Euler(0f, 15f, 0f) * toCanvas.normalized * 3f + Vector3.up;

            float waited = 0f;
            while (!puzzle.targets.Any(t => t.IsHit) && waited < 3f)
            {
                waited += Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(puzzle.targets.Any(t => t.IsHit), "The throw assist guides the ball onto a target.");
        }

        [UnityTest]
        public IEnumerator EveryVoiceLine_HasItsFile()
        {
            yield return LoadMuseum();
            var missing = new List<string>();
            foreach (RoomManager room in GameManager.Instance.rooms)
            {
                CheckVoice(MuseumGuide.RoomLineId(room), missing);
                foreach (PuzzleBase puzzle in room.puzzles)
                {
                    CheckVoice(MuseumGuide.PuzzleLineId(puzzle), missing);
                    CheckVoice(MuseumGuide.HintLineId(puzzle), missing);
                    if (!string.IsNullOrWhiteSpace(puzzle.vrHint)) CheckVoice(MuseumGuide.HintLineId(puzzle) + "_vr", missing);
                }
            }
            foreach (ArtworkDisplay display in Object.FindObjectsByType<ArtworkDisplay>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                CheckVoice(MuseumGuide.ArtworkLineId(display.artwork), missing);
            CheckVoice(MuseumGuide.DoorOpenLineId, missing);
            CheckVoice(MuseumGuide.ItemReturnedLineId, missing);
            CheckVoice(MuseumGuide.ControlsVRLineId, missing);
            CheckVoice(MuseumGuide.ControlsDesktopLineId, missing);
            foreach (RoomManager room in GameManager.Instance.rooms)
                if (!string.IsNullOrWhiteSpace(room.completedLine)) CheckVoice(MuseumGuide.LetterLineId(room), missing);
            Assert.IsEmpty(missing, "Missing voice files: " + string.Join(", ", missing));

            // Marcus speaks French too: every English file has its French twin.
            var missingFrench = new List<string>();
            foreach (AudioClip clip in Resources.LoadAll<AudioClip>(MuseumGuide.VoiceFolder))
                if (Resources.Load<AudioClip>("Voice/fr/" + clip.name) == null) missingFrench.Add(clip.name);
            Assert.IsEmpty(missingFrench, "Missing French voice files: " + string.Join(", ", missingFrench));
        }

        [UnityTest]
        public IEnumerator EverySound_HasItsFile()
        {
            yield return LoadMuseum();
            var missing = new List<string>();
            foreach (var field in typeof(Sounds).GetFields())
            {
                if (!field.IsLiteral) continue;
                string id = (string)field.GetValue(null);
                if (id == Sounds.MuseumAmbience) { if (Sounds.Ambience(id) == null) missing.Add("ambience " + id); }
                else if (Sounds.Effect(id) == null) missing.Add("sfx " + id);
            }
            foreach (RoomManager room in GameManager.Instance.rooms)
                if (Sounds.Music(room.roomName) == null) missing.Add("music " + Sounds.Slug(room.roomName));
            Assert.IsEmpty(missing, "Missing audio files: " + string.Join(", ", missing));
        }

        private static void CheckVoice(string id, List<string> missing)
        {
            if (Resources.Load<AudioClip>($"{MuseumGuide.VoiceFolder}/{id}") == null) missing.Add("voice " + id);
        }
    }
}
