using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;

namespace EduGallery
{
    /// <summary>
    /// The pause menu. It opens in front of the player from anywhere in the museum:
    /// VR: the menu button of the left controller (≡). Desktop: Esc.
    /// The game stops (time, puzzles, Marcus, the score clock) and the world goes darker behind the menu.
    ///
    /// Resume · Restart this room · Restart the game · Bring back lost objects · Options · Main menu · Quit
    /// Options: music, effects and voice volume, subtitles, and in VR the way of turning and moving.
    ///
    /// It is created by itself in every scene with a <see cref="GameManager"/>, so no scene has to change.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        public static PauseMenu Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance.open;

        [SerializeField] private float distance = 1.0f;
        [SerializeField] private float scale = 0.00075f;      // metres per canvas pixel
        [Tooltip("When the player turns farther than this from the menu, it moves back in front of them.")]
        [SerializeField] private float followAngle = 50f;

        private const float PanelWidth = 860f, PanelHeight = 1140f;
        private const float ButtonWidth = 620f, ButtonHeight = 80f, ButtonGap = 16f;
        private const float RowStep = 80f;   // options page: distance between two rows

        private MenuStyle style;
        private CanvasGroup group;
        private Transform panel;
        private GameObject mainPage, optionsPage;
        private TMP_Text info, footer;
        private MenuButton restartRoomButton, restartGameButton, recoverButton, mainMenuButton;
        private readonly List<MenuButton> buttons = new List<MenuButton>();
        private readonly List<Behaviour> frozen = new List<Behaviour>();
        private readonly Dictionary<string, Image[]> bars = new Dictionary<string, Image[]>();
        private MenuButton subtitlesButton, turnButton, moveButton;
        private GameObject turnRow, moveRow, vignetteRow, heightRow;
        private MenuButton vignetteButton, heightButton, languageButton;
        // Fixed labels (title, names of the options) with their English text, written again when the language changes.
        private readonly List<(TMP_Text label, string english)> fixedLabels = new List<(TMP_Text, string)>();
        private string footerEnglish = "";
        private MenuButton backButton;

        private InputAction toggleAction;
        private bool open;
        private bool vr;
        private float appear;
        private string message;
        private float messageUntil;

        // ------------------------------------------------------------------
        // Created by itself
        // ------------------------------------------------------------------

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void HookSceneLoad()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (Instance != null || FindAnyObjectByType<GameManager>() == null) return;
            new GameObject("PauseMenu").AddComponent<PauseMenu>();
        }

        private void Awake()
        {
            Instance = this;
            style = MenuStyle.Load();
            Build();
            panel.gameObject.SetActive(false);

            toggleAction = new InputAction("Pause", InputActionType.Button);
            toggleAction.AddBinding("<XRController>{LeftHand}/{MenuButton}");
            toggleAction.AddBinding("<Keyboard>/escape");
            toggleAction.AddBinding("<Gamepad>/start");
        }

        private void Start()
        {
            vr = PlayerRig.Current is VRPlayer;
            if (vr) foreach (MenuButton button in buttons) button.EnableVR();
            turnRow.SetActive(vr);
            moveRow.SetActive(vr);
            vignetteRow.SetActive(vr);
            heightRow.SetActive(vr);
            // Below the last row: the VR rows are only there in VR.
            ((RectTransform)backButton.transform).anchoredPosition = new Vector2(0f, vr ? -440f : -125f);
            footerEnglish = vr ? "Press the menu button on the left controller to go back to the game"
                               : "Press Esc to go back to the game";
            TranslateLabels();
        }

        private void OnEnable()
        {
            toggleAction.Enable();
            GameSettings.Changed += OnSettingsChanged;
        }

        private void OnDisable()
        {
            toggleAction.Disable();
            GameSettings.Changed -= OnSettingsChanged;
        }

        private void OnDestroy()
        {
            if (open) SetPaused(false);
            toggleAction.Dispose();
            if (Instance == this) Instance = null;
        }

        // ------------------------------------------------------------------
        // Open and close
        // ------------------------------------------------------------------

        private void Update()
        {
            if (toggleAction.WasPressedThisFrame()) Toggle();
            if (!open) return;

            // VR: the trigger presses the button the controller points at (the grip works too).
            if (VRTriggers.WasPressedThisFrame(InteractorHandedness.Left)) PressHovered(InteractorHandedness.Left);
            if (VRTriggers.WasPressedThisFrame(InteractorHandedness.Right)) PressHovered(InteractorHandedness.Right);

            appear = Mathf.MoveTowards(appear, 1f, Time.unscaledDeltaTime / 0.18f);
            float eased = Mathf.SmoothStep(0f, 1f, appear);
            group.alpha = eased;
            panel.localScale = Vector3.one * (0.92f + 0.08f * eased);
            FollowTheHead();
            info.text = Time.unscaledTime < messageUntil ? message : Status();
        }

        public void Toggle()
        {
            if (open) Close();
            else Open();
        }

        public void Open()
        {
            if (open || PlayerRig.Current == null) return;
            open = true;
            appear = 0f;
            ShowPage(main: true);
            RefreshButtons();
            PlaceInFrontOfPlayer(snap: true);
            panel.gameObject.SetActive(true);
            SetPaused(true);
            GameEvents.RaiseSound(Sounds.MenuOpen, panel.position);
        }

        public void Close()
        {
            if (!open) return;
            open = false;
            panel.gameObject.SetActive(false);
            MenuButton.DesktopHovered = null;
            SetPaused(false);
            GameEvents.RaiseSound(Sounds.MenuClose, panel.position);
        }

        /// <summary>
        /// Stops the game: time, sounds of the world, walking and turning. In VR the objects of the world cannot be
        /// grabbed while the menu is open (an object already in the hand stays there).
        /// </summary>
        private void SetPaused(bool paused)
        {
            Time.timeScale = paused ? 0f : 1f;
            AudioListener.pause = paused;
            if (paused)
            {
                frozen.Clear();
                foreach (LocomotionProvider provider in FindObjectsByType<LocomotionProvider>(FindObjectsSortMode.None))
                    Freeze(provider);
                foreach (XRBaseInteractable interactable in FindObjectsByType<XRBaseInteractable>(FindObjectsSortMode.None))
                {
                    if (interactable.isSelected || interactable.transform.IsChildOf(transform)) continue;
                    Freeze(interactable);
                }
            }
            else
            {
                foreach (Behaviour behaviour in frozen)
                    if (behaviour != null) behaviour.enabled = true;
                frozen.Clear();
            }
            GameEvents.RaisePauseChanged(paused);
        }

        private void Freeze(Behaviour behaviour)
        {
            if (!behaviour.enabled) return;
            behaviour.enabled = false;
            frozen.Add(behaviour);
        }

        private void PressHovered(InteractorHandedness hand)
        {
            foreach (MenuButton button in buttons)
            {
                if (!button.isActiveAndEnabled || !button.IsHoveredBy(hand)) continue;
                button.Interact();
                return;
            }
        }

        // ------------------------------------------------------------------
        // Where the menu is
        // ------------------------------------------------------------------

        /// <summary>In front of the eyes, a little lower, never inside a wall.</summary>
        private void PlaceInFrontOfPlayer(bool snap)
        {
            Transform head = PlayerRig.Current.Head;
            Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.ProjectOnPlane(head.up, Vector3.up);
            forward.Normalize();

            float wanted = distance;
            foreach (RaycastHit hit in Physics.RaycastAll(head.position, forward, distance + 0.15f,
                         Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(transform)) continue;
                wanted = Mathf.Min(wanted, Mathf.Max(0.45f, hit.distance - 0.15f));
            }

            // On the small screen of a phone the menu fills the height of the screen.
            bool phone = TouchControls.Active;
            Vector3 position = head.position + forward * wanted + (phone ? Vector3.zero : Vector3.down * 0.08f);
            Quaternion rotation = Quaternion.LookRotation(forward, Vector3.up);
            // Closer to a wall the menu gets smaller, so it looks the same size.
            Vector3 size = Vector3.one * (wanted / distance) * (phone ? 1.55f : 1f);
            if (snap)
            {
                transform.SetPositionAndRotation(position, rotation);
                transform.localScale = size;
            }
            else
            {
                float t = 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime);
                transform.SetPositionAndRotation(Vector3.Lerp(transform.position, position, t),
                    Quaternion.Slerp(transform.rotation, rotation, t));
                transform.localScale = Vector3.Lerp(transform.localScale, size, t);
            }
        }

        private bool following;

        /// <summary>The menu stays still, but comes back in front of the player who turned away from it.</summary>
        private void FollowTheHead()
        {
            Transform head = PlayerRig.Current != null ? PlayerRig.Current.Head : null;
            if (head == null) return;
            Vector3 look = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            Vector3 toMenu = Vector3.ProjectOnPlane(transform.position - head.position, Vector3.up);
            float angle = Vector3.Angle(look, toMenu);
            if (angle > followAngle || toMenu.magnitude > distance * 1.8f) following = true;
            if (!following) return;
            PlaceInFrontOfPlayer(snap: false);
            if (angle < 5f) following = false;
        }

        // ------------------------------------------------------------------
        // Actions
        // ------------------------------------------------------------------

        private void RefreshButtons()
        {
            GameManager game = GameManager.Instance;
            bool playing = game != null && game.State == GameState.Playing;
            bool started = game != null && game.State != GameState.MainMenu;
            restartRoomButton.gameObject.SetActive(game != null && game.CanRestartRoom);
            restartGameButton.gameObject.SetActive(started);
            recoverButton.gameObject.SetActive(playing && game.CurrentRoom.puzzles.Length > 0);
            mainMenuButton.gameObject.SetActive(started);
            LayoutColumn(mainPage.transform, -40f);
            messageUntil = 0f;
        }

        private string Status()
        {
            GameManager game = GameManager.Instance;
            if (game == null || game.State == GameState.MainMenu) return Localization.T("Welcome to EduGallery");
            string room = Localization.T(game.CurrentRoom.roomName);
            string score = ScoreManager.Instance != null
                ? "   ·   " + Localization.F("Score {0}", ScoreManager.Instance.Score)
                : "";
            return $"{room}   ·   {TimeFormat.Clock(game.ElapsedSeconds)}{score}";
        }

        private void ShowMessage(string text)
        {
            message = text;
            messageUntil = Time.unscaledTime + 3f;
        }

        private void RecoverLostObjects()
        {
            int count = Grabbable.RecoverAllIn(GameManager.Instance.CurrentRoom);
            if (count == 0)
            {
                ShowMessage(Localization.T("Nothing is lost in this room"));
                return;
            }
            // Close the menu so the player sees the objects come back.
            Close();
        }

        private static void ReloadWith(System.Action action)
        {
            if (Instance != null && Instance.open) Instance.Close();
            action();
        }

        // ------------------------------------------------------------------
        // Options
        // ------------------------------------------------------------------

        private void TranslateLabels()
        {
            foreach ((TMP_Text label, string english) in fixedLabels) label.text = Localization.T(english);
            footer.text = Localization.T(footerEnglish);
        }

        private void OnSettingsChanged()
        {
            UpdateBar("music", GameSettings.MusicVolume);
            UpdateBar("effects", GameSettings.EffectsVolume);
            UpdateBar("voice", GameSettings.VoiceVolume);
            subtitlesButton.SetText(GameSettings.Subtitles ? "On" : "Off");
            turnButton.SetText(GameSettings.SmoothTurn ? "Smooth" : "In steps");
            moveButton.SetText(GameSettings.SmoothMove ? "Walk" : "Teleport");
            vignetteButton.SetText(GameSettings.ComfortVignette ? "On" : "Off");
            heightButton.SetText(GameSettings.HeightBoost == 0
                ? "Real height"
                : Localization.F("+{0} cm taller", GameSettings.HeightBoost));
            languageButton.SetText(Localization.NameOf(GameSettings.Language));
            TranslateLabels();
        }

        private static float Step(float value, int direction) => Mathf.Clamp01(Mathf.Round(value * 10f + direction) / 10f);

        // ------------------------------------------------------------------
        // Building the menu (world-space canvas)
        // ------------------------------------------------------------------

        private void ShowPage(bool main)
        {
            mainPage.SetActive(main);
            optionsPage.SetActive(!main);
            MenuButton.DesktopHovered = null;
            if (!main) OnSettingsChanged();
        }

        private void Build()
        {
            var canvasObject = new GameObject("Canvas", typeof(RectTransform));
            canvasObject.transform.SetParent(transform, false);
            panel = canvasObject.transform;
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 100;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1;   // for TextMesh Pro
            group = canvasObject.AddComponent<CanvasGroup>();
            var rect = (RectTransform)panel;
            rect.sizeDelta = new Vector2(PanelWidth, PanelHeight);
            panel.localScale = Vector3.one;
            rect.localScale = Vector3.one * scale;
            // The canvas is scaled: everything below is in pixels. The real scale of the panel animates on "panel".
            var content = new GameObject("Content", typeof(RectTransform)).transform;
            content.SetParent(panel, false);
            panel = content;

            // The world behind the menu gets darker.
            Box("Dim", content, Vector2.zero, new Vector2(9000f, 7000f), new Color(0f, 0f, 0f, style.dimBehind));
            Box("Frame", content, Vector2.zero, new Vector2(PanelWidth, PanelHeight), style.frameColor);
            var paper = new GameObject("Parchment", typeof(RectTransform)).AddComponent<RawImage>();
            paper.transform.SetParent(content, false);
            paper.rectTransform.sizeDelta = new Vector2(PanelWidth - 20f, PanelHeight - 20f);
            paper.texture = style.panelTexture;
            paper.color = style.panelTint;

            Fixed(Label("Title", content, new Vector2(0f, 470f), new Vector2(760f, 110f), "Paused", style.headingFont, 84,
                style.accentColor));
            info = Label("Info", content, new Vector2(0f, 392f), new Vector2(780f, 50f), "", style.bodyFont, 34,
                style.textColor);
            Box("Line", content, new Vector2(0f, 352f), new Vector2(560f, 3f), style.frameColor);
            footer = Label("Footer", content, new Vector2(0f, -522f), new Vector2(780f, 50f), "", style.bodyFont, 26,
                style.textColor);

            BuildMainPage(content);
            BuildOptionsPage(content);
        }

        private void BuildMainPage(Transform content)
        {
            mainPage = Page("Main", content);
            Button(mainPage.transform, "Resume", Close);
            restartRoomButton = Button(mainPage.transform, "Restart this room",
                () => ReloadWith(GameManager.Instance.RestartRoom), confirm: true);
            restartGameButton = Button(mainPage.transform, "Restart the game",
                () => ReloadWith(GameManager.Instance.RestartFromScratch), confirm: true);
            recoverButton = Button(mainPage.transform, "Bring back lost objects", RecoverLostObjects);
            Button(mainPage.transform, "Options", () => ShowPage(main: false));
            mainMenuButton = Button(mainPage.transform, "Main menu",
                () => ReloadWith(GameManager.Instance.ReturnToMainMenu), confirm: true);
            Button(mainPage.transform, "Quit", () => ReloadWith(GameManager.Instance.QuitGame), confirm: true);
        }

        private void BuildOptionsPage(Transform content)
        {
            optionsPage = Page("Options", content);
            Transform page = optionsPage.transform;
            float y = 295f;
            VolumeRow(page, "music", "Music", ref y, () => GameSettings.MusicVolume, v => GameSettings.MusicVolume = v);
            VolumeRow(page, "effects", "Sounds", ref y, () => GameSettings.EffectsVolume, v => GameSettings.EffectsVolume = v);
            VolumeRow(page, "voice", "Marcus's voice", ref y, () => GameSettings.VoiceVolume, v => GameSettings.VoiceVolume = v);
            subtitlesButton = ChoiceRow(page, "Subtitles", ref y, () => GameSettings.Subtitles = !GameSettings.Subtitles).button;
            languageButton = ChoiceRow(page, "Language", ref y, () => GameSettings.Language =
                GameSettings.Language == Language.English ? Language.French : Language.English).button;
            var turn = ChoiceRow(page, "Turning", ref y, () => GameSettings.SmoothTurn = !GameSettings.SmoothTurn);
            turnButton = turn.button;
            turnRow = turn.row;
            var move = ChoiceRow(page, "Left stick", ref y, () => GameSettings.SmoothMove = !GameSettings.SmoothMove);
            moveButton = move.button;
            moveRow = move.row;
            var comfort = ChoiceRow(page, "Comfort mode", ref y,
                () => GameSettings.ComfortVignette = !GameSettings.ComfortVignette);
            vignetteButton = comfort.button;
            vignetteRow = comfort.row;
            var height = ChoiceRow(page, "My height", ref y, () =>
                GameSettings.HeightBoost = GameSettings.HeightBoost >= GameSettings.MaxHeightBoost
                    ? 0 : GameSettings.HeightBoost + 10);
            heightButton = height.button;
            heightRow = height.row;
            backButton = Button(page, "Back", () => ShowPage(main: true));
        }

        private void VolumeRow(Transform page, string key, string title, ref float y,
            System.Func<float> get, System.Action<float> set)
        {
            Transform row = Row(page, title, y);
            MenuButton minus = SmallButton(row, "−", new Vector2(75f, 0f), () => set(Step(get(), -1)));
            MenuButton plus = SmallButton(row, "+", new Vector2(335f, 0f), () => set(Step(get(), +1)));
            var segments = new Image[10];
            for (int i = 0; i < segments.Length; i++)
                segments[i] = Box("Bar" + i, row, new Vector2(124f + i * 18f, 0f), new Vector2(13f, 44f), style.frameColor);
            bars[key] = segments;
            buttons.Add(minus);
            buttons.Add(plus);
            y -= RowStep;
        }

        private (GameObject row, MenuButton button) ChoiceRow(Transform page, string title, ref float y, System.Action toggle)
        {
            Transform row = Row(page, title, y);
            MenuButton choice = Button(row, "", toggle);
            Resize(choice, new Vector2(330f, 70f));
            ((RectTransform)choice.transform).anchoredPosition = new Vector2(205f, 0f);
            y -= RowStep;
            return (row.gameObject, choice);
        }

        private Transform Row(Transform page, string title, float y)
        {
            var row = new GameObject(title, typeof(RectTransform)).transform;
            row.SetParent(page, false);
            ((RectTransform)row).anchoredPosition = new Vector2(0f, y);
            Fixed(Label(title + "Label", row, new Vector2(-200f, 0f), new Vector2(300f, 70f), title, style.bodyFont, 38,
                style.textColor, TextAlignmentOptions.Left));
            return row;
        }

        private void UpdateBar(string key, float value)
        {
            if (!bars.TryGetValue(key, out Image[] segments)) return;
            int lit = Mathf.RoundToInt(value * segments.Length);
            for (int i = 0; i < segments.Length; i++)
                segments[i].color = i < lit ? style.accentColor : new Color(style.frameColor.r, style.frameColor.g,
                    style.frameColor.b, 0.25f);
        }

        private static GameObject Page(string pageName, Transform parent)
        {
            var page = new GameObject(pageName, typeof(RectTransform));
            page.transform.SetParent(parent, false);
            return page;
        }

        /// <summary>Stacks the visible buttons of a page from the top.</summary>
        private static void LayoutColumn(Transform page, float top)
        {
            var visible = new List<RectTransform>();
            foreach (Transform child in page)
                if (child.gameObject.activeSelf) visible.Add((RectTransform)child);
            float height = visible.Count * ButtonHeight + (visible.Count - 1) * ButtonGap;
            float y = top + height / 2f - ButtonHeight / 2f;
            foreach (RectTransform child in visible)
            {
                child.anchoredPosition = new Vector2(0f, y);
                y -= ButtonHeight + ButtonGap;
            }
        }

        private MenuButton Button(Transform parent, string text, System.Action action, bool confirm = false)
        {
            var root = new GameObject(text.Length > 0 ? text : "Choice", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            ((RectTransform)root.transform).sizeDelta = new Vector2(ButtonWidth, ButtonHeight);
            var frame = Box("Frame", root.transform, Vector2.zero, new Vector2(ButtonWidth + 8f, ButtonHeight + 8f),
                style.buttonFrameColor);
            Image background = Box("Background", frame.transform, Vector2.zero, new Vector2(ButtonWidth, ButtonHeight),
                style.buttonColor);
            background.rectTransform.anchorMin = background.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            TMP_Text label = Label("Label", root.transform, Vector2.zero, new Vector2(ButtonWidth - 20f, ButtonHeight),
                text, style.buttonFont, 36, style.buttonTextColor);

            // The collider makes the button found by the desktop pointer and by the VR controllers.
            root.AddComponent<BoxCollider>().size = new Vector3(ButtonWidth, ButtonHeight, 20f);
            var button = root.AddComponent<MenuButton>();
            button.background = background;
            button.label = label;
            button.style = style;
            button.needsConfirmation = confirm;
            button.Pressed = action;
            button.SetText(text);
            buttons.Add(button);
            return button;
        }

        private MenuButton SmallButton(Transform parent, string text, Vector2 position, System.Action action)
        {
            MenuButton button = Button(parent, text, action);
            buttons.Remove(button);
            Resize(button, new Vector2(70f, 70f));
            ((RectTransform)button.transform).anchoredPosition = position;
            button.label.fontSize = 44;
            return button;
        }

        private static void Resize(MenuButton button, Vector2 size)
        {
            ((RectTransform)button.transform).sizeDelta = size;
            ((RectTransform)button.background.transform.parent).sizeDelta = size + new Vector2(8f, 8f);
            button.background.rectTransform.sizeDelta = size;
            button.label.rectTransform.sizeDelta = size;
            button.GetComponent<BoxCollider>().size = new Vector3(size.x, size.y, 20f);
        }

        private static Image Box(string boxName, Transform parent, Vector2 position, Vector2 size, Color color)
        {
            var image = new GameObject(boxName, typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(parent, false);
            image.rectTransform.sizeDelta = size;
            image.rectTransform.anchoredPosition = position;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private TMP_Text Fixed(TMP_Text label)
        {
            fixedLabels.Add((label, label.text));
            return label;
        }

        private static TMP_Text Label(string labelName, Transform parent, Vector2 position, Vector2 size, string text,
            TMP_FontAsset font, int fontSize, Color color, TextAlignmentOptions anchor = TextAlignmentOptions.Center)
        {
            var label = new GameObject(labelName, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            label.transform.SetParent(parent, false);
            label.rectTransform.sizeDelta = size;
            label.rectTransform.anchoredPosition = position;
            label.font = font;
            label.fontSize = fontSize;
            label.color = color;
            label.alignment = anchor;
            label.text = text;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
            return label;
        }
    }
}
