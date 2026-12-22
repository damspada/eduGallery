using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace EduGallery
{
    /// <summary>
    /// Touch controls to try the game on an Android phone, without a headset. They only exist there: on a PC and on
    /// the Quest this component is never created and nothing changes.
    /// Left thumb: walk. Right thumb: look. Tap: what a click does. Buttons: pause, and with an object in the hand
    /// farther, closer and turn (drag from it).
    /// The <see cref="DesktopPlayer"/> reads the fingers once per frame and does the rest, so the game is the same.
    /// </summary>
    public class TouchControls : MonoBehaviour
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private const bool OnAndroid = true;
#else
        private const bool OnAndroid = false;
#endif
        /// <summary>For the tests: behaves like a phone in the Editor.</summary>
        public static bool Simulated { get; set; }

        /// <summary>True on an Android phone. False on a PC, and on a Quest (the player is the VR rig).</summary>
        public static bool Active => (Simulated || OnAndroid) && PlayerRig.Current is DesktopPlayer;

        /// <summary>Screen pixels for one pixel of the desktop HUD: phones have many more pixels per centimetre.</summary>
        public static float Scale => Active ? Mathf.Clamp(Screen.dpi / 160f, 1f, 4f) : 1f;

        // Sizes in the pixels of the HUD (see Scale).
        private const float StickRadius = 60f;
        private const float TapSlop = 12f;             // a finger that moves less than this is a tap
        private const float TapSeconds = 0.35f;
        private const float LookDegrees = 0.28f;       // per pixel
        private const float TurnDegrees = 0.8f;
        private const float RepeatSeconds = 0.15f;     // the closer / farther buttons, while pressed
        private const float WalkSide = 0.4f;           // the part of the screen, from the left, of the walking thumb

        private enum Role { None, Walk, Look, Turn, Farther, Closer }

        private struct Finger
        {
            public Role role;
            public Vector2 start, last;
            public float startTime, nextRepeat;
            public bool dragged;
        }

        private readonly Dictionary<int, Finger> fingers = new Dictionary<int, Finger>();
        private FrameRateLabel frameRate;
        private bool holding;

        /// <summary>The walking stick: x to the right, y forward, length 0 to 1.</summary>
        public Vector2 Walk { get; private set; }
        /// <summary>How much to look around in this frame, in degrees (x to the right, y up).</summary>
        public Vector2 Look { get; private set; }
        /// <summary>How much to turn the object in the hand in this frame, in degrees.</summary>
        public Vector2 Turn { get; private set; }
        /// <summary>The object in the hand: +1 one step farther, -1 one step closer.</summary>
        public int Step { get; private set; }
        public bool Tapped { get; private set; }
        public Vector2 TapPoint { get; private set; }

        private void Awake() => frameRate = gameObject.AddComponent<FrameRateLabel>();

        private void OnEnable() => EnhancedTouchSupport.Enable();

        private void OnDisable()
        {
            fingers.Clear();
            EnhancedTouchSupport.Disable();
        }

        /// <summary>Reads the fingers. Called by the player once per frame.</summary>
        public void Read(bool objectInHand)
        {
            holding = objectInHand;
            Walk = Look = Turn = Vector2.zero;
            Step = 0;
            Tapped = false;
            if (Touch.activeTouches.Count == 0) fingers.Clear();

            foreach (Touch touch in Touch.activeTouches)
            {
                Vector2 position = touch.screenPosition;
                if (!fingers.TryGetValue(touch.touchId, out Finger finger))
                {
                    finger = new Finger { start = touch.startScreenPosition, last = position, startTime = Time.unscaledTime };
                    finger.role = RoleAt(finger.start);
                }

                Vector2 moved = (position - finger.last) / Scale;
                Vector2 fromStart = (position - finger.start) / Scale;
                finger.last = position;
                finger.dragged |= fromStart.magnitude > TapSlop;
                switch (finger.role)
                {
                    case Role.Walk:
                        if (finger.dragged) Walk = Vector2.ClampMagnitude(fromStart / StickRadius, 1f);
                        break;
                    case Role.Look:
                        Look += moved * LookDegrees;
                        break;
                    case Role.Turn:
                        Turn += moved * TurnDegrees;
                        break;
                    case Role.Farther:
                    case Role.Closer:
                        if (Time.unscaledTime < finger.nextRepeat) break;
                        finger.nextRepeat = Time.unscaledTime + RepeatSeconds;
                        Step = finger.role == Role.Farther ? 1 : -1;
                        break;
                }

                if (touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled)
                {
                    fingers[touch.touchId] = finger;
                    continue;
                }
                fingers.Remove(touch.touchId);
                bool onTheWorld = finger.role == Role.Walk || finger.role == Role.Look;
                if (touch.phase != TouchPhase.Ended || !onTheWorld || finger.dragged) continue;
                if (Time.unscaledTime - finger.startTime > TapSeconds) continue;
                Tapped = true;
                TapPoint = position;
            }
        }

        /// <summary>What a finger that lands on this point of the screen does until it is lifted.</summary>
        private Role RoleAt(Vector2 screenPoint)
        {
            var point = new Vector2(screenPoint.x, Screen.height - screenPoint.y);   // the HUD counts from the top
            if (PauseButton.Contains(point))
            {
                if (PauseMenu.Instance != null) PauseMenu.Instance.Toggle();
                return Role.None;
            }
            if (frameRate.Area.Contains(point))
            {
                frameRate.ChangeLimit();
                return Role.None;
            }
            if (PauseMenu.IsOpen) return Role.Look;
            if (holding)
            {
                if (FartherButton.Contains(point)) return Role.Farther;
                if (TurnButton.Contains(point)) return Role.Turn;
                if (CloserButton.Contains(point)) return Role.Closer;
            }
            if (screenPoint.x > Screen.width * WalkSide) return Role.Look;
            foreach (Finger other in fingers.Values)
                if (other.role == Role.Walk) return Role.Look;
            return Role.Walk;
        }

        // ------------------------------------------------------------------
        // Drawing
        // ------------------------------------------------------------------

        private static readonly Color Idle = new Color(0f, 0f, 0f, 0.4f);
        private static readonly Color Pressed = new Color(0.6f, 0.45f, 0.15f, 0.7f);

        private GUIStyle buttonStyle;
        private Texture2D disc;

        private static Rect PauseButton => RightButton(12f, 48f);
        private static Rect FartherButton => RightButton(100f, 60f);
        private static Rect TurnButton => RightButton(170f, 60f);
        private static Rect CloserButton => RightButton(240f, 60f);

        /// <summary>A button on the right side of the screen, away from the camera hole and the round corners.</summary>
        private static Rect RightButton(float top, float size)
        {
            Rect safe = Screen.safeArea;
            float scale = Scale;
            return new Rect(safe.xMax - (size + 16f) * scale, Screen.height - safe.yMax + top * scale, size * scale, size * scale);
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            buttonStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            if (disc == null) disc = MakeDisc(128);

            DrawButton(PauseButton, PauseMenu.IsOpen ? "X" : "II", 20f, false);
            if (PauseMenu.IsOpen) return;
            if (holding)
            {
                DrawButton(FartherButton, "+", 28f, IsPressed(Role.Farther));
                DrawButton(TurnButton, Localization.T("Turn"), 14f, IsPressed(Role.Turn));
                DrawButton(CloserButton, "−", 28f, IsPressed(Role.Closer));
            }
            foreach (Finger finger in fingers.Values)
            {
                if (finger.role != Role.Walk) continue;
                Vector2 knob = finger.start + Vector2.ClampMagnitude(finger.last - finger.start, StickRadius * Scale);
                DrawDisc(finger.start, StickRadius, Idle);
                DrawDisc(knob, 26f, new Color(1f, 1f, 1f, 0.45f));
                return;
            }
            // Where the left thumb goes, while it is not on the screen.
            Vector2 rest = Screen.safeArea.min + new Vector2(100f, 90f) * Scale;
            DrawDisc(rest, StickRadius, new Color(0f, 0f, 0f, 0.18f));
            DrawDisc(rest, 26f, new Color(1f, 1f, 1f, 0.18f));
        }

        private bool IsPressed(Role role)
        {
            foreach (Finger finger in fingers.Values)
                if (finger.role == role) return true;
            return false;
        }

        private void DrawButton(Rect area, string text, float fontSize, bool pressed)
        {
            GUI.color = pressed ? Pressed : Idle;
            GUI.DrawTexture(area, disc);
            GUI.color = Color.white;
            buttonStyle.fontSize = Mathf.RoundToInt(fontSize * Scale);
            GUI.Label(area, text, buttonStyle);
        }

        private void DrawDisc(Vector2 screenPoint, float radius, Color color)
        {
            float size = radius * Scale;
            GUI.color = color;
            GUI.DrawTexture(new Rect(screenPoint.x - size, Screen.height - screenPoint.y - size, size * 2f, size * 2f), disc);
            GUI.color = Color.white;
        }

        private static Texture2D MakeDisc(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            float middle = (size - 1) / 2f;
            for (int i = 0; i < pixels.Length; i++)
            {
                float distance = new Vector2(i % size - middle, i / size - middle).magnitude;
                pixels[i] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(middle - distance)));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void OnDestroy()
        {
            if (disc != null) Destroy(disc);
        }
    }
}
