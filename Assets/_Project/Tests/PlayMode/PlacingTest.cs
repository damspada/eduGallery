using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EduGallery.Tests
{
    /// <summary>An object goes exactly in the place the player points at, or in the nearest one, and it never stays crooked.</summary>
    public class PlacingTest
    {
        private DesktopPlayer player;

        [UnitySetUp]
        public IEnumerator StartGame()
        {
            TestData.UseTemporaryFolder();
            SceneManager.LoadScene("Museum");
            yield return null;
            yield return null;
            GameManager.Instance.StartNewGame();
            yield return null;
            player = (DesktopPlayer)PlayerRig.Current;
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureDeltaTime = 0f;
            TestData.RemoveTemporaryFolder();
        }

        /// <summary>A puzzle of any room, with its room switched on.</summary>
        private static SocketMatchPuzzle Puzzle(string id)
        {
            SocketMatchPuzzle puzzle = Object.FindObjectsByType<SocketMatchPuzzle>(FindObjectsInactive.Include).First(p => p.puzzleId == id);
            foreach (Transform parent in puzzle.GetComponentsInParent<Transform>(true)) parent.gameObject.SetActive(true);
            return puzzle;
        }

        private static Grabbable Piece(string id) => Object.FindObjectsByType<Grabbable>().First(g => g.id == id);

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        private static void AssertExactly(SnapSocket socket, Grabbable piece, string when)
        {
            Assert.AreEqual(piece, socket.Occupant, when);
            Assert.Less(Vector3.Distance(piece.transform.position, socket.transform.position), 0.001f, when + ": position");
            Assert.Less(Quaternion.Angle(piece.transform.rotation, socket.transform.rotation), 0.2f, when + ": rotation");
        }

        /// <summary>
        /// At 60 (PC) and 72 (Quest) frames per second the physics steps fall between the frames: the pieces used
        /// to stop on the way, crooked in front of their place.
        /// </summary>
        [UnityTest]
        public IEnumerator Pieces_AreNeverCrooked([Values(60, 72)] int framesPerSecond)
        {
            Time.captureDeltaTime = 1f / framesPerSecond;
            foreach (string id in new[] { "Venus jigsaw", "Art timeline", "Final word" })
            {
                SocketMatchPuzzle puzzle = Puzzle(id);
                for (int i = 0; i < 16; i++)
                {
                    SnapSocket socket = puzzle.sockets[i % puzzle.sockets.Length];
                    Grabbable piece = Piece(puzzle.sockets[(i + 1) % puzzle.sockets.Length].expectedId);
                    Vector3 home = piece.transform.position;
                    piece.NotifyGrabbed();
                    piece.Body.isKinematic = true;
                    piece.transform.SetPositionAndRotation(socket.transform.position + new Vector3(0.3f, 0.2f, -0.5f), Quaternion.Euler(20f, 35f, 50f));
                    yield return Frames(1 + i % 4);
                    piece.NotifyReleased();
                    Assert.IsTrue(socket.TryPlace(piece));
                    yield return Frames(20);
                    AssertExactly(socket, piece, $"{id}, piece {piece.id}");
                    socket.Eject();
                    yield return Frames(5);
                    Assert.Less(Vector3.Distance(home, piece.transform.position), 0.001f, $"{piece.id} goes back exactly to its start.");
                }
            }
        }

        [UnityTest]
        public IEnumerator Pointing_PutsThePieceInThatPlace_AndNeverInTheOneNextToIt()
        {
            SocketMatchPuzzle puzzle = Puzzle("Venus jigsaw");
            Grabbable first = Piece("venus_0_0"), second = Piece("venus_1_1");
            yield return Take(first);
            Vector3 board = puzzle.sockets[1].transform.position;
            foreach (SnapSocket socket in puzzle.sockets)
            {
                yield return StandAndPoint(board, socket);
                player.Click();
                yield return new WaitForSeconds(0.3f);
                AssertExactly(socket, first, $"Pointing at {socket.name}");
                player.UpdateAim();
                player.Click();
                Assert.AreEqual(first, player.Held, "The piece can be taken out again.");
            }

            // The last place is taken by the first piece: the second one stays in the hand.
            SnapSocket taken = puzzle.sockets[4];
            yield return StandAndPoint(board, taken);
            player.Click();
            yield return new WaitForSeconds(0.3f);
            yield return Take(second);
            yield return StandAndPoint(board, taken);
            player.Click();
            Assert.AreEqual(second, player.Held, "A taken place does not send the piece to its neighbour.");
            Assert.AreEqual(1, puzzle.sockets.Count(s => s.Occupant != null));
        }

        [UnityTest]
        public IEnumerator VRHand_PieceOverTwoPlaces_GoesToTheNearest()
        {
            SocketMatchPuzzle puzzle = Puzzle("Venus jigsaw");
            Grabbable piece = Piece("venus_0_0");
            SnapSocket left = puzzle.sockets[0], right = puzzle.sockets[1];
            foreach (float part in new[] { 0.3f, 0.7f, 0.4f, 0.6f })
            {
                SnapSocket nearest = part < 0.5f ? left : right;
                piece.NotifyGrabbed();   // like the hand does: no pointer
                piece.Body.isKinematic = true;
                piece.transform.SetPositionAndRotation(
                    Vector3.Lerp(left.transform.position, right.transform.position, part) + Vector3.back * 0.1f, Quaternion.identity);
                yield return new WaitForSeconds(0.1f);
                piece.Body.isKinematic = false;
                piece.NotifyReleased();
                yield return new WaitForSeconds(0.4f);
                AssertExactly(nearest, piece, $"Let go at {part:0.0} of the way");
                nearest.Eject();
                yield return null;
            }
        }

        [Test]
        public void OnlyTheObjectsOfAPuzzle_FitInItsPlaces()
        {
            Puzzle("Art timeline");
            Puzzle("Venus jigsaw");
            Puzzle("Final word");
            SnapSocket[] sockets = Object.FindObjectsByType<SnapSocket>(FindObjectsInactive.Include);
            foreach (string stranger in new[] { "uv_flashlight", "bronze_horse", "brush", "paint_ball" })
            {
                Grabbable thing = Object.FindObjectsByType<Grabbable>(FindObjectsInactive.Include).First(g => g.id == stranger);
                Assert.IsEmpty(sockets.Where(s => s.Fits(thing)).Select(s => s.name), $"{stranger} does not belong in a puzzle.");
            }
            foreach (SnapSocket socket in sockets)
            {
                Grabbable right = Object.FindObjectsByType<Grabbable>(FindObjectsInactive.Include).First(g => g.id == socket.expectedId);
                Assert.IsTrue(socket.Fits(right), $"{socket.expectedId} fits in {socket.name}");
            }
        }

        private IEnumerator Take(Grabbable piece)
        {
            Vector3 middle = piece.GetComponentInChildren<Renderer>().bounds.center;
            Assert.IsTrue(RoomArea.TryGet(piece.HomeRoom, out Bounds room));
            Vector3 towardsRoom = Vector3.ProjectOnPlane(room.center - middle, Vector3.up).normalized;
            player.TeleportTo(new Vector3(middle.x, 0.1f, middle.z) + towardsRoom * 1.2f, Quaternion.identity);
            yield return new WaitForSeconds(0.1f);
            player.LookAt(middle);
            player.UpdateAim();
            player.Click();
            Assert.AreEqual(piece, player.Held, $"The player takes {piece.id}.");
        }

        /// <summary>In front of the board, always from the same point: the places are seen at an angle too.</summary>
        private IEnumerator StandAndPoint(Vector3 board, SnapSocket socket)
        {
            player.TeleportToKeepingTheObject(new Vector3(board.x, player.transform.position.y, board.z - 1.6f));
            yield return null;
            player.LookAt(socket.GetComponent<Collider>().bounds.center);
            player.UpdateAim();
        }
    }

    internal static class PlayerTestTools
    {
        /// <summary>TeleportTo lets go of the object in the hand: here it is kept.</summary>
        public static void TeleportToKeepingTheObject(this DesktopPlayer player, Vector3 position)
        {
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.transform.position = position;
            body.enabled = true;
        }
    }
}
