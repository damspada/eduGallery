# EduGallery

A VR escape room for Meta Quest 3 set in an art-history museum. Students aged 10–15 explore galleries from the Renaissance to Modern Art, solve puzzles about the artworks and unlock the next era. Marcus, a talking marble bust, guides them through the museum.

Team Arcadia (Team 2) · IG.3504 3D and Immersive Reality · ISEP 2026 · [Miro board](https://miro.com/app/board/uXjVERl2Llg=/)

## Play it

**On the Meta Quest 3 (standalone)**

1. Turn on Developer Mode for the headset (Meta Horizon app on the phone → headset → Headset settings → Developer mode).
2. Connect the headset with a USB-C data cable, put it on and accept "Allow USB debugging".
3. Install the build: `adb install -r EduGallery.apk`, or in Unity: *File → Build Profiles → Meta Quest → Build And Run*.
4. On the headset: *Library → Unknown sources → EduGallery*.

**On an Android phone (this branch only, to try the game without a headset)**

This branch is `main` plus touch controls: left thumb walks, right thumb looks, a tap takes, presses and puts down. Close the project and build the app with:

`Unity -batchmode -projectPath . -buildTarget Android -executeMethod PhoneBuild.Build`

The app is `Builds/EduGallery-phone.apk`. The script changes the project settings (no OpenXR, another app name): do not commit those changes. The version for the headset is on `main`.

**On a computer (Unity editor)**

Open `Assets/_Project/Scenes/Museum.unity` and press Play. The `PlatformSwitcher` object starts the VR player when a headset is running and the desktop player otherwise (set its *Mode* to force one).

## Controls

| Action | Quest controllers | Quest hands | Desktop |
|---|---|---|---|
| Move | Push a stick forward, aim at the floor, let go (teleport). Walking is an option. | Palm up, thumb and index open, then pinch | W A S D or arrows |
| Turn / look | Right stick left or right | Turn your body | Mouse |
| Take and let go | Grip (side button) | Pinch, and open the fingers | Left click |
| Press a button, read a plaque | Trigger (or grip) | Point and pinch | Left click |
| Turn the object you hold | Turn your hand | Turn your hand | R + mouse |
| Pause menu: restart, options, bring back lost objects | Left palm towards you, pinch | Esc |

The controllers are the main way to play. Put them down and the headset switches to the hands (hand tracking must be on in the headset settings).

The lobby has a "How to play" board with the controls of the platform in use, and Marcus explains them at the start.

Comfort options (pause menu → Options): teleport or walk, turning in steps or smooth, a comfort vignette while moving, a height boost for short players, volumes, subtitles and the language (English or French).

## Game flow

1. **Lobby**: press START, Marcus wakes up; tutorial (put the golden key on the cushion).
2. **Renaissance**: rebuild *The Birth of Venus*, find the material of David.
3. **Romanticism**: hang the timeline in order, find the secret code with the UV flashlight.
4. **Impressionism**: rebuild *The Thinker*, mix colours for the *Water Lilies*, find the details of *Impression, Sunrise*.
5. **Modern Art**: fix the Cubist portrait, hit the targets with paint balls (action painting).
6. **Hall of Fame**: back in the lobby, the last lock. Every room completed showed a golden letter above its door: put the four letters in order on the lectern to spell the word of the museum. Then the results: score, time, a medal for each puzzle and one piece of advice.

Hints appear after a while or after mistakes (Marcus says them). The game saves a checkpoint at every door: CONTINUE restarts from the last room.

## Project structure

```
Assets/_Project/
  Scenes/Museum.unity        the only scene: the rooms are prefab instances
  Prefabs/Rooms/             one prefab per room (walls, artworks, puzzles)
  Prefabs/                   Marcus, the solve sparkles
  Scripts/
    Core/        GameManager (game loop), RoomManager, GameEvents (event hub), ScoreManager,
                 SessionTracker, SaveSystem, AudioManager, GameSettings
    Puzzles/     PuzzleBase and the puzzle types
    Interaction/ Grabbable, SnapSocket, Clickable, Highlightable
    Player/      PlayerRig (shared), DesktopPlayer
    XR/          VRPlayer, PlatformSwitcher, bridges from XRI to the game, haptics
    Guide/       MuseumGuide (Marcus)
    UI/          room boards, pause menu, results, controls board
  ScriptableObjects/Artworks/  data of every artwork (title, artist, year, text)
  Resources/Audio, Resources/Voice   music, ambience, effects, Marcus's voice
  Tests/EditMode, Tests/PlayMode     automated tests
```

The systems do not call each other: they raise and listen to events in `GameEvents` (puzzle solved, wrong answer, hint shown, room entered...). Score, sounds, Marcus, haptics and the results all react to the same events. The desktop and VR players share the `PlayerRig` base class, so the game does not know which one is in use.

## Tests

*Window → General → Test Runner*:

- **EditMode**: rules without a scene (points, medals, colour mixing, save file, CSV), the French texts and the letters of the fonts.
- **PlayMode**: plays the whole game from the menu to the results, the pause menu, restarting a room, continuing a saved game, lost objects coming back, every voice and sound file present, and the VR rig (controllers and hands) without a headset.

The tests save into a temporary folder, so they never change the real save file or the play-test data.

## Player data

Each finished game is added to `edugallery_sessions.csv` (one row per puzzle: time, mistakes, hint) next to `edugallery_save.json`, in `Application.persistentDataPath`. On the Quest: `adb pull /sdcard/Android/data/com.arcadia.edugallery/files/edugallery_sessions.csv`.

## Development setup

1. Install Unity **6000.6.0f1** from Unity Hub (add **Android Build Support** to build for the Quest).
2. Install Git LFS: `brew install git-lfs` (macOS) or `sudo apt install git-lfs` (Linux), then `git lfs install`.
3. Clone: `git clone git@github.com:damspada/eduGallery.git`
4. Open the folder with Unity Hub → *Add project from disk*.

**Merging scenes and prefabs.** `.gitattributes` uses Unity's Smart Merge for `.unity` and `.prefab` files. Tell Git where it is, once per machine:

```
git config --global merge.unityyamlmerge.name "Unity SmartMerge"
git config --global merge.unityyamlmerge.driver '"<Unity install>/Editor/Data/Tools/UnityYAMLMerge" merge -p %O %B %A %A'
```

## Rules

- Work on your own branch (`feature/<name>`), never directly on `main`. Every pull request gets a short description and a review from another member.
- Edit a room by opening its prefab (`Prefabs/Rooms`), so two people working on different rooms never change the same file.
- Commit `.meta` files with their assets. Write commit messages in English.
- Add external assets to [CREDITS.md](CREDITS.md).
- Update your tasks on the Miro board.

## Team

| System | Member |
|---|---|
| 1. Environment (room, lighting, door) | Minju Kim |
| 2. Artworks & Data | Sounika |
| 3. Puzzles | Naomie Marday (content) · Damiano Spadaccini (logic) |
| 4. Player (desktop) | Isaac Lee |
| 5. Game Logic | Ange Nolwen Djuissi K. |
| 6. UI & VR | Nicolò Romanelli |
| 7. Score & Audio | Damiano Spadaccini |

## Known limitations

- Hand tracking and foveated rendering are set up but have not been tried on the headset yet.
- After moving walls, lamps or furniture, bake the lights again: *Window → Rendering → Lighting → Generate Lighting* (about 5 minutes).
