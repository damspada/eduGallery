using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EduGallery.Tests
{
    /// <summary>
    /// Plays the whole game automatically: tutorial, four rooms, final screen.
    /// It checks that every puzzle can be solved and that the game loop reaches the end.
    /// Run it from Window > General > Test Runner > PlayMode.
    /// </summary>
    public class FullGameTest
    {
        [SetUp]
        public void UseTemporarySaveFolder() => TestData.UseTemporaryFolder();

        [TearDown]
        public void RemoveTemporarySaveFolder() => TestData.RemoveTemporaryFolder();

        private const float StepTimeout = 20f;

        [UnityTest]
        public IEnumerator Game_CanBeCompletedFromMenuToFinalScreen()
        {
            SceneManager.LoadScene("Museum");
            yield return null;
            yield return null;
            Time.timeScale = 4f;

            GameManager game = GameManager.Instance;
            Assert.AreEqual(GameState.MainMenu, game.State, "The game starts in the main menu.");

            game.StartNewGame();
            yield return null;
            Assert.AreEqual(GameState.Playing, game.State);

            int lastPlayableRoom = game.rooms.Length - 2;
            for (int index = 0; index <= lastPlayableRoom; index++)
            {
                RoomManager room = game.CurrentRoom;
                Assert.AreEqual(game.rooms[index], room, "The player is in the expected room.");

                foreach (PuzzleBase puzzle in room.puzzles)
                {
                    yield return Solve(puzzle);
                    yield return WaitUntil(() => puzzle.IsSolved, $"Puzzle '{puzzle.puzzleId}' is solved");
                }

                Assert.IsTrue(room.IsCompleted, $"Room '{room.roomName}' is completed.");
                Assert.IsTrue(room.door.IsOpen, $"The door of '{room.roomName}' is open.");

                // Walk through the open door.
                int expectedNext = index + 1;
                yield return WaitUntil(() =>
                {
                    if (game.CurrentRoomIndex == expectedNext) return true;
                    PlayerRig.Current.TeleportTo(room.door.transform.position, Quaternion.identity);
                    return false;
                }, $"The player moves from room {index} to room {expectedNext}");
            }

            // The final lock: the golden letters of the four rooms.
            Assert.AreEqual(game.rooms.Length - 1, game.CurrentRoomIndex, "The player is in the final hall.");
            foreach (RoomManager room in game.rooms.Skip(1).Take(game.rooms.Length - 2))
                Assert.IsTrue(room.revealWhenCompleted == null || room.revealWhenCompleted.activeSelf,
                    $"The golden letter of '{room.roomName}' is shown.");
            // The lectern has just appeared: physics needs a moment before its tiles can be moved.
            yield return new WaitForSeconds(0.5f);
            foreach (PuzzleBase puzzle in game.CurrentRoom.puzzles)
            {
                yield return Solve(puzzle);
                yield return WaitUntil(() => puzzle.IsSolved, $"Puzzle '{puzzle.puzzleId}' is solved");
            }
            yield return WaitUntil(() => game.State == GameState.Finished, "The game ends when the final lock opens");

            Assert.AreEqual(GameState.Finished, game.State, "The game ends in the final hall.");
            Assert.Greater(ScoreManager.Instance.Score, 0, "The player has a score.");
            int scoredPuzzles = game.rooms.SelectMany(r => r.puzzles).Count(p => p.countsForScore);
            Assert.AreEqual(scoredPuzzles, SessionTracker.Instance.CurrentRun.puzzles.Count,
                "Every scored puzzle is in the session record.");
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator TutorialSolvedBeforeStart_DoesNotBreakTheDoor()
        {
            SceneManager.LoadScene("Museum");
            yield return null;
            yield return null;
            Time.timeScale = 4f;

            GameManager game = GameManager.Instance;
            RoomManager lobby = game.rooms[0];
            yield return Solve(lobby.puzzles[0]);
            yield return WaitUntil(() => lobby.puzzles[0].IsSolved, "The tutorial is solved in the main menu");

            // In the menu, standing at the door must not send the player anywhere.
            PlayerRig.Current.TeleportTo(lobby.door.transform.position, Quaternion.identity);
            yield return new WaitForSeconds(3f);
            Assert.AreEqual(GameState.MainMenu, game.State);
            Assert.AreEqual(0, game.CurrentRoomIndex, "The player is still in the lobby.");

            // After START the same door works.
            game.StartNewGame();
            yield return WaitUntil(() =>
            {
                if (game.CurrentRoomIndex == 1) return true;
                PlayerRig.Current.TeleportTo(lobby.door.transform.position, Quaternion.identity);
                return false;
            }, "The player goes from the lobby to the first room");

            // The key is fixed on the plate: a solved puzzle cannot be taken apart.
            Grabbable key = Object.FindObjectsByType<Grabbable>().First(g => g.id == "key");
            Assert.IsFalse(key.CanBeGrabbed, "The key of the solved tutorial cannot be grabbed.");
            Time.timeScale = 1f;
        }

        /// <summary>
        /// The desktop player works by pointing and clicking. This test uses the same two calls as the
        /// mouse (aim, click): take the key from very close, put it on the cushion, then mix a colour with the brush.
        /// </summary>
        [UnityTest]
        public IEnumerator DesktopPlayer_GrabsPlacesAndUsesToolsWithPointAndClick()
        {
            SceneManager.LoadScene("Museum");
            yield return null;
            yield return null;

            GameManager game = GameManager.Instance;
            game.StartNewGame();
            yield return null;
            var player = (DesktopPlayer)PlayerRig.Current;

            // Standing right over the key: it must be possible to take it from there.
            Grabbable key = Object.FindObjectsByType<Grabbable>().First(g => g.id == "key");
            SnapSocket cushion = ((SocketMatchPuzzle)game.rooms[0].puzzles[0]).sockets[0];
            Vector3 beside = key.transform.position + (game.rooms[0].transform.position - key.transform.position).normalized * 0.45f;
            yield return PointAt(player, new Vector3(beside.x, 0f, beside.z), key.transform.position);
            player.Click();
            Assert.AreEqual(key, player.Held, "The key is taken from very close.");

            // The held object follows the view without shaking or falling.
            yield return new WaitForSeconds(0.5f);
            Assert.Less(Vector3.Distance(key.transform.position, player.Head.position), 1.2f, "The key stays in the hand.");

            yield return PointAt(player, player.transform.position, cushion.transform.position);
            player.Click();
            Assert.IsNull(player.Held);
            yield return WaitUntil(() => cushion.Occupant == key, "The key goes on the cushion with one click");

            // Colour mixing: dip the brush in red and yellow, then paint the orange patch.
            var mix = Object.FindObjectsByType<ColorMixPuzzle>().First();
            mix.Activate();
            Grabbable brush = Object.FindObjectsByType<Grabbable>().First(g => g.id == "brush");
            PaintPot[] pots = Object.FindObjectsByType<PaintPot>();
            PaintPatch orange = mix.patches.First(p => p.required == (Pigment.Red | Pigment.Yellow));
            Vector3 roomCentre = mix.transform.position;

            Vector3 nearBrush = brush.transform.position + (roomCentre - brush.transform.position).normalized * 1.2f;
            roomCentre = new Vector3(nearBrush.x, roomCentre.y, nearBrush.z);
            yield return PointAt(player, roomCentre, brush.transform.position);
            player.Click();
            Assert.AreEqual(brush, player.Held, "The brush is in the hand.");
            foreach (Pigment pigment in new[] { Pigment.Red, Pigment.Yellow })
            {
                yield return PointAt(player, roomCentre, pots.First(p => p.pigment == pigment).transform.position);
                player.Click();
                yield return new WaitForSeconds(0.3f);
            }
            yield return PointAt(player, roomCentre, orange.transform.position);
            player.Click();
            yield return null;
            Assert.IsTrue(orange.IsPainted, "The orange patch is painted with the mouse.");
            Assert.AreEqual(brush, player.Held, "The brush stays in the hand after painting.");
        }

        /// <summary>Moves the player to a place and points the view at a target, like the mouse does.</summary>
        internal static IEnumerator PointAt(DesktopPlayer player, Vector3 standPoint, Vector3 target)
        {
            // Moved directly, not with TeleportTo: a teleport makes the player drop what is in the hand.
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.transform.position = standPoint;
            body.enabled = true;
            player.LookAt(target);
            yield return new WaitForFixedUpdate();
            yield return null;
            player.LookAt(target);
            player.UpdateAim();
        }

        [UnityTest]
        public IEnumerator WrongAnswer_LowersTheScoreAndCountsAnAttempt()
        {
            SceneManager.LoadScene("Museum");
            yield return null;
            yield return null;
            Time.timeScale = 4f;

            GameManager game = GameManager.Instance;
            game.StartNewGame();
            yield return null;
            var codePuzzle = Object.FindObjectsByType<UVCodePuzzle>().First();
            codePuzzle.Activate();
            ScoreManager.Instance.SetScore(100);

            foreach (char digit in "0000") codePuzzle.digitKeys[digit - '0'].Interact();
            yield return null;

            Assert.AreEqual(1, codePuzzle.Attempts);
            Assert.IsFalse(codePuzzle.IsSolved);
            Assert.Less(ScoreManager.Instance.Score, 100);
            Time.timeScale = 1f;
        }

        // ------------------------------------------------------------------
        // One solver per puzzle type. They use the same actions as a player.
        // ------------------------------------------------------------------

        internal static IEnumerator Solve(PuzzleBase puzzle)
        {
            switch (puzzle)
            {
                case WordTilePuzzle word:
                    yield return Place(word.correctWord, word.socket);
                    break;
                case SocketMatchPuzzle match:
                    foreach (SnapSocket socket in match.sockets) yield return Place(socket.expectedId, socket);
                    break;
                case UVCodePuzzle code:
                    foreach (char digit in code.code) code.digitKeys[digit - '0'].Interact();
                    break;
                case ColorMixPuzzle mix:
                    foreach (PaintPatch patch in mix.patches)
                    {
                        foreach (Pigment pigment in new[] { Pigment.Red, Pigment.Yellow, Pigment.Blue })
                            if (patch.required.HasFlag(pigment)) mix.Dip(pigment);
                        mix.PaintOn(patch);
                    }
                    break;
                case GazeSearchPuzzle gaze:
                    // The player walks to the middle of the room: the details are too far from the door.
                    PlayerRig.Current.TeleportTo(gaze.transform.position, Quaternion.identity);
                    for (int i = 0; i < gaze.details.Length; i++)
                    {
                        Transform detail = gaze.details[i];
                        GameObject marker = gaze.markers[i];
                        yield return WaitUntil(() =>
                        {
                            ((DesktopPlayer)PlayerRig.Current).LookAt(detail.position);
                            return marker.activeSelf;
                        }, $"Detail {i} is found by looking at it");
                    }
                    break;
                case RotatingTilesPuzzle tiles:
                    foreach (Clickable tile in tiles.tiles)
                    {
                        for (int turn = 0; turn < 3 && !IsUpright(tile.transform); turn++) tile.Interact();
                    }
                    break;
                case PaintThrowPuzzle paintThrow:
                    foreach (ThrowTarget target in paintThrow.targets) paintThrow.TargetHit(target, Color.red);
                    break;
                default:
                    Assert.Fail($"No solver for puzzle type {puzzle.GetType().Name}");
                    break;
            }
        }

        private static bool IsUpright(Transform tile)
        {
            return Quaternion.Angle(tile.localRotation, Quaternion.identity) < 1f;
        }

        /// <summary>Grabs the object with this id, carries it to the socket and releases it.</summary>
        private static IEnumerator Place(string grabbableId, SnapSocket socket)
        {
            Grabbable grabbable = Object.FindObjectsByType<Grabbable>()
                .First(g => g.id == grabbableId);
            grabbable.Body.isKinematic = true;
            grabbable.NotifyGrabbed();
            grabbable.transform.position = socket.transform.position;
            yield return new WaitForFixedUpdate();
            grabbable.NotifyReleased();
            yield return WaitUntil(() => socket.Occupant == grabbable, $"'{grabbableId}' snaps into its socket");
        }

        internal static IEnumerator WaitUntil(System.Func<bool> condition, string description)
        {
            float start = Time.realtimeSinceStartup;
            while (!condition())
            {
                if (Time.realtimeSinceStartup - start > StepTimeout) Assert.Fail($"Timed out: {description}");
                yield return null;
            }
        }
    }
}
