using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace EduGallery.Tests
{
    /// <summary>The touch controls of the phone, with simulated fingers, and a PC that knows nothing about them.</summary>
    public class TouchTest
    {
        private Touchscreen screen;
        private InputSettings.BackgroundBehavior background;
        private InputSettings.EditorInputBehaviorInPlayMode editorInput;

        [SetUp]
        public void SetUp()
        {
            TestData.UseTemporaryFolder();
            // The window of a test run never has the focus.
            background = InputSystem.settings.backgroundBehavior;
            editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            screen = InputSystem.AddDevice<Touchscreen>();
        }

        [TearDown]
        public void TearDown()
        {
            TouchControls.Simulated = false;
            Time.timeScale = 1f;
            Application.targetFrameRate = -1;
            InputSystem.RemoveDevice(screen);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
            TestData.RemoveTemporaryFolder();
        }

        private void Finger(int id, TouchPhase phase, Vector2 position) =>
            InputSystem.QueueStateEvent(screen, new TouchState { touchId = id, phase = phase, position = position });

        private IEnumerator Tap(int id, Vector2 position)
        {
            Finger(id, TouchPhase.Began, position);
            yield return null;
            Finger(id, TouchPhase.Ended, position);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator OnAPhone_FingersWalkLookTakeAndPause()
        {
            TouchControls.Simulated = true;
            SceneManager.LoadScene("Museum");
            yield return null;
            yield return null;
            var player = (DesktopPlayer)PlayerRig.Current;
            Assert.IsNotNull(player.GetComponent<TouchControls>(), "A phone has the touch controls.");
            GameManager.Instance.StartNewGame();
            yield return new WaitForSeconds(0.3f);
            Camera eyes = player.Head.GetComponent<Camera>();

            // Left thumb forward: walk.
            Vector3 before = player.transform.position;
            var thumb = new Vector2(Screen.width * 0.2f, Screen.height * 0.3f);
            Finger(1, TouchPhase.Began, thumb);
            yield return null;
            Finger(1, TouchPhase.Moved, thumb + Vector2.up * 80f);
            yield return new WaitForSeconds(0.4f);
            Finger(1, TouchPhase.Ended, thumb + Vector2.up * 80f);
            yield return null;
            Vector3 walked = player.transform.position - before;
            Assert.Greater(Vector3.Dot(walked, player.transform.forward), 0.3f, "The left thumb walks.");

            // Right thumb to the right: look to the right.
            float yaw = player.transform.eulerAngles.y;
            var right = new Vector2(Screen.width * 0.6f, Screen.height * 0.3f);
            Finger(2, TouchPhase.Began, right);
            yield return null;
            Finger(2, TouchPhase.Moved, right + Vector2.right * 50f);
            yield return null;
            Finger(2, TouchPhase.Ended, right + Vector2.right * 50f);
            yield return null;
            Assert.Greater(Mathf.DeltaAngle(yaw, player.transform.eulerAngles.y), 5f, "The right thumb looks around.");
            Assert.IsNull(player.Held);

            // Tap the key of the tutorial, not in the middle of the screen, then tap its cushion.
            Grabbable key = Object.FindObjectsByType<Grabbable>().First(g => g.id == "key");
            player.TeleportTo(key.transform.position + new Vector3(0f, 0f, -1.1f), Quaternion.identity);
            player.LookAt(key.transform.position + Vector3.right * 0.25f);
            yield return null;
            yield return Tap(3, eyes.WorldToScreenPoint(key.transform.position));
            Assert.AreEqual(key, player.Held, "A tap on an object takes it.");
            SnapSocket cushion = Object.FindObjectsByType<SnapSocket>().First(s => s.Accepts(key));
            Vector3 place = cushion.GetComponent<Collider>().bounds.center;
            player.LookAt(place + Vector3.right * 0.1f);
            yield return null;
            yield return Tap(4, eyes.WorldToScreenPoint(place));
            Assert.IsNull(player.Held, "A tap on its place puts it there.");

            // The pause button and a button of the menu.
            Rect safe = Screen.safeArea;
            yield return Tap(5, new Vector2(safe.xMax - 40f * TouchControls.Scale, safe.yMax - 36f * TouchControls.Scale));
            Assert.IsTrue(PauseMenu.IsOpen, "The button in the corner pauses the game.");
            MenuButton resume = Object.FindObjectsByType<MenuButton>().First(b => b.name == "Resume");
            yield return Tap(6, eyes.WorldToScreenPoint(resume.transform.position));
            Assert.IsFalse(PauseMenu.IsOpen, "A tap on Resume goes back to the game.");
        }

        [UnityTest]
        public IEnumerator OnAPC_NothingChanges()
        {
            SceneManager.LoadScene("Museum");
            yield return null;
            yield return null;
            Assert.IsInstanceOf<DesktopPlayer>(PlayerRig.Current);
            Assert.IsFalse(TouchControls.Active);
            Assert.AreEqual(1f, TouchControls.Scale);
            Assert.IsNull(Object.FindAnyObjectByType<TouchControls>(FindObjectsInactive.Include));
            Assert.IsNull(Object.FindAnyObjectByType<FrameRateLabel>(FindObjectsInactive.Include));
            StringAssert.Contains("Mouse", Object.FindAnyObjectByType<ControlsBoard>().label.text);

            // Fingers on a PC with a touch screen do nothing.
            GameManager.Instance.StartNewGame();
            yield return new WaitForSeconds(0.3f);
            Vector3 before = PlayerRig.Current.transform.position;
            Finger(1, TouchPhase.Began, new Vector2(100f, 100f));
            yield return null;
            Finger(1, TouchPhase.Moved, new Vector2(100f, 200f));
            yield return new WaitForSeconds(0.3f);
            Finger(1, TouchPhase.Ended, new Vector2(100f, 200f));
            yield return null;
            Vector3 moved = PlayerRig.Current.transform.position - before;
            moved.y = 0f;   // the player settles on the floor when the game starts
            Assert.Less(moved.magnitude, 0.001f, "A finger does not walk on a PC.");
        }
    }
}
