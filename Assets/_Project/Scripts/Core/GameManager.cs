using UnityEngine;
using UnityEngine.SceneManagement;

namespace EduGallery
{
    /// <summary>
    /// Controls the whole game loop: main menu, room after room, final screen.
    /// There is only one GameManager in the scene (singleton).
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Tooltip("Rooms in play order. The first is the lobby (tutorial), the last is the finale (back in the lobby).")]
        public RoomManager[] rooms;

        public GameState State { get; private set; } = GameState.MainMenu;
        public int CurrentRoomIndex { get; private set; }
        public RoomManager CurrentRoom => rooms[CurrentRoomIndex];
        public float ElapsedSeconds { get; private set; }

        /// <summary>What to do when the scene has loaded again (pause menu: restart the room or the game).</summary>
        private enum StartRequest { None, NewGame, Continue }
        private static StartRequest startOnLoad = StartRequest.None;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnEnable() => GameEvents.RoomCompleted += OnRoomCompleted;

        private void OnDisable() => GameEvents.RoomCompleted -= OnRoomCompleted;

        private void Start()
        {
            MovePlayerTo(rooms[0]);
            UpdateLights();
            SetState(GameState.MainMenu);

            StartRequest request = startOnLoad;
            startOnLoad = StartRequest.None;
            if (request == StartRequest.NewGame) StartNewGame();
            else if (request == StartRequest.Continue) ContinueGame();
        }

        private void Update()
        {
            if (State == GameState.Playing) ElapsedSeconds += Time.deltaTime;
        }

        public void StartNewGame()
        {
            SaveSystem.ClearCheckpoint();
            ElapsedSeconds = 0f;
            BeginAt(0);
        }

        public void ContinueGame()
        {
            SaveData save = SaveSystem.Load();
            if (!save.hasCheckpoint)
            {
                StartNewGame();
                return;
            }
            // A checkpoint is always in a room with puzzles: never the lobby, never the final hall.
            if (save.checkpointRoom < 1 || save.checkpointRoom > rooms.Length - 2)
            {
                StartNewGame();
                return;
            }
            ElapsedSeconds = save.checkpointSeconds;
            ScoreManager.Instance.SetScore(save.checkpointScore);
            if (SessionTracker.Instance != null) SessionTracker.Instance.Restore(save.checkpointRun);
            // The golden letters of the rooms finished before the checkpoint are needed for the final word.
            for (int i = 1; i < save.checkpointRoom; i++) rooms[i].ShowLetter();
            ScoreManager.Instance.RestoreReadArtworks(save.checkpointRun?.artworkIds);
            BeginAt(save.checkpointRoom);
        }

        private void BeginAt(int roomIndex)
        {
            SetState(GameState.Playing);
            // A new game starts where the player stands, in the lobby. A saved game starts inside its room.
            EnterRoom(roomIndex, roomIndex > 0);
        }

        /// <summary>Called by the exit door when the player walks through it.</summary>
        public void GoToNextRoom()
        {
            if (State != GameState.Playing) return;
            int next = CurrentRoomIndex + 1;
            // The player walks through the door: the rooms are next to each other.
            EnterRoom(next, false);
            bool isFinalHall = next == rooms.Length - 1;
            // The final hall has a last lock: the game ends when it is open.
            if (isFinalHall)
            {
                if (CurrentRoom.puzzles.Length == 0) SetState(GameState.Finished);
            }
            else
            {
                SaveSystem.SaveCheckpoint(next, ScoreManager.Instance.Score, ElapsedSeconds,
                    SessionTracker.Instance != null ? SessionTracker.Instance.Snapshot() : null);
            }
        }

        public void RestartGame() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

        /// <summary>True in a room with puzzles: it can be played again from its start.</summary>
        public bool CanRestartRoom =>
            State == GameState.Playing && CurrentRoomIndex >= 1 && CurrentRoomIndex <= rooms.Length - 2;

        /// <summary>
        /// Plays the current room again, from the moment the player came in: the checkpoint saved at the door
        /// has the score and the time of that moment. In the lobby it is the same as a new game.
        /// </summary>
        public void RestartRoom()
        {
            if (!CanRestartRoom || !SaveSystem.Load().hasCheckpoint)
            {
                RestartFromScratch();
                return;
            }
            startOnLoad = StartRequest.Continue;
            RestartGame();
        }

        /// <summary>A new game straight away, without going back to the start menu.</summary>
        public void RestartFromScratch()
        {
            SaveSystem.ClearCheckpoint();
            startOnLoad = StartRequest.NewGame;
            RestartGame();
        }

        /// <summary>Back to the start menu in the lobby. The checkpoint is kept: CONTINUE goes on from it.</summary>
        public void ReturnToMainMenu()
        {
            startOnLoad = StartRequest.None;
            RestartGame();
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void EnterRoom(int index, bool movePlayer)
        {
            CurrentRoomIndex = index;
            if (movePlayer) MovePlayerTo(CurrentRoom);
            UpdateLights();
            CurrentRoom.Enter();
        }

        private void MovePlayerTo(RoomManager room)
        {
            if (PlayerRig.Current == null) return;
            PlayerRig.Current.TeleportTo(room.spawnPoint.position, room.spawnPoint.rotation);
        }

        /// <summary>
        /// Lights the room of the player, the one before it, and the next one as soon as the door to it opens.
        /// The other rooms stay dark: nobody can see them.
        /// </summary>
        private void UpdateLights()
        {
            var lit = new System.Collections.Generic.HashSet<RoomManager> { CurrentRoom.Space };
            if (CurrentRoomIndex > 0) lit.Add(rooms[CurrentRoomIndex - 1].Space);
            if (CurrentRoom.IsCompleted && CurrentRoomIndex + 1 < rooms.Length) lit.Add(rooms[CurrentRoomIndex + 1].Space);
            foreach (RoomManager room in rooms) room.Space.SetLit(lit.Contains(room.Space));
        }

        private void OnRoomCompleted(RoomManager room)
        {
            UpdateLights();
            // A moment later: the score and the session record take the last puzzle first, and the player sees it open.
            if (room == rooms[rooms.Length - 1] && State == GameState.Playing) Invoke(nameof(FinishGame), 1.5f);
        }

        private void FinishGame()
        {
            if (State == GameState.Playing) SetState(GameState.Finished);
        }

        private void SetState(GameState state)
        {
            State = state;
            GameEvents.RaiseGameStateChanged(state);
        }
    }
}
