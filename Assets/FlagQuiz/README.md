# Axis

A flag, country and capital quiz.

## New Game, Load Game and tutorial

- The title screen has **New Game**, **Load Game** and **Tutorial**.
- There are 3 save slots. New Game on a used slot asks before it erases the save.
- A new game starts with the tutorial. Load Game goes straight to the mode menu.
- Load Game has a **Delete** button for each save. It asks before it deletes.
- Load Game also has a **Rename** button for each save. `Enter` or **Save** keeps the new name.
  `Esc` or **Cancel** leaves it unchanged.
- The tutorial is a practice game on the real board: one question for each mode, with a coach
  box beside it. **Skip** or `Esc` leaves it. Nothing from it is saved.
- Progress from before save slots is copied into Slot 1 on the first run.

## Controls and effects

- Click a mode to enter it. There is no Play button.
- Mouse or touch: pick buttons. Drag empty space to spin the Earth. Click it for a ripple.
- Keyboard: `1`-`4` answer (top left, top right, bottom left, bottom right). `Esc` goes back.
- Buttons grow on hover and shrink on press. A locked stage shakes when clicked.
- A right answer pops and shows the points. A wrong answer shakes.
- The timer bar throbs in the last 5 seconds. Stars and the final score animate.

## Star Wars theme

- Yellow small capitals, blue reading text and black panels.
- Buttons have no box. A lightsaber line ignites under them on hover and stays on the chosen mode.
- Right and wrong answers still flash green and red.
- **Skip** (tutorial and credits) is an icon.
- The look is applied at run time by `Scripts/StarWarsTheme.cs`. No scene rebuild is needed.

### Star Wars font

Put Star Jedi (by Boba Fonts) at `Assets/Resources/Fonts/StarJedi-DGRW.ttf`. The game uses it for
titles, buttons and labels. Check the font's license before any commercial release.

## Credits

- The title screen has a **Credits** button.
- The credits also play by themselves after you clear World Mix, the last level.
- They crawl like a space opera opening. Hold or `Space` speeds up, drag or the mouse wheel
  moves through them, a click makes stars, and `Esc` or **Skip** closes them.
- Names and roles are in `Scripts/CreditsScreen.cs`. No scene rebuild is needed.

## 1. Project and scene setup

### Build the scene

1. Use a Unity 2D project (URP or Built-in). These files were written in Unity 6000.5.9f1.
2. If Unity asks for TMP Essentials, use **Window > TextMeshPro > Import TMP Essential Resources**.
3. Run **Tools > Flag Quiz > Build Scene**.
4. Open `Assets/FlagQuiz/FlagQuiz.unity` and press **Play**.

The builder also puts this scene first in the build scene list.
If you run it again, it replaces the scene, so your manual changes to the scene are lost.

### Scene hierarchy

```
Main Camera            (Camera: orthographic, AudioListener)
EventSystem            (EventSystem, InputSystemUIInputModule)
AudioManager           (AudioSource, AudioManager)
GameManager            (GameManager)
Canvas                 (Screen Space - Overlay, CanvasScaler 1920x1080, match 0.5)
  EarthBackground      (first child: Image, EarthBackground)
  TitlePanel           NewGameButton, LoadGameButton, TutorialButton
  SlotPanel            (SlotMenu) Slot0-2, BackButton, Confirm, NameEntry
  MainMenuPanel        SlotName, TitleButton, TitlePlate, Title, Subtitle, ModeHeader, Mode0-2, Hint
  StageSelectPanel     Title, Stage_Asia ... Stage_WorldMix, BackButton
  GameplayPanel
    ContinentName, QuestionCounter, Score, Streak, QuitButton
    TimerBar
      Fill
    Instruction, PromptText
    PromptFlag
      PlaceholderLabel
    Answer0 ... Answer3   (each has a Flag image and a Label)
    PointsPopup           (FloatingText, starts disabled)
    Coach                 (TutorialScreen, starts disabled)
  SummaryPanel         Title, Star0..Star2, FinalScore, Accuracy, NextStageButton, MainMenuButton
```

### Manual setup (only if you do not want the builder)

1. Create a new scene. Keep the Main Camera and set it to orthographic.
2. Add **UI > Canvas**. Set CanvasScaler to *Scale With Screen Size*, 1920x1080, match 0.5.
3. If the EventSystem shows a "Replace with InputSystemUIInputModule" button, press it.
4. Create the four panels as full-stretch Images under the Canvas. Disable all except MainMenuPanel.
5. Add the children listed above. Use **UI > Button - TextMeshPro** and **UI > Text - TextMeshPro**.
6. For each Answer button, add a child Image named `Flag` (*Preserve Aspect* on, *Raycast Target* off).
   Put the Label below `Flag` in the Hierarchy so the text draws on top.
7. On each Button, set *Disabled Color* to white. Otherwise green and red look faded.
8. `Fill` must stretch over `TimerBar` with all offsets 0.
9. Create empty objects `GameManager` and `AudioManager` and add the matching scripts.
10. Drag every reference into the GameManager Inspector.
    - `Mode Buttons` order: Flag, Country, Capital.
    - `Stage Buttons`: 7 entries, each with its continent, button and label.
    - `Answer Buttons`: 4 entries, each with button, background (the button's Image), flag image and label.
11. Do not add On Click events in the Inspector. The code adds them.
12. Effects: make the first Canvas child a full-stretch Image with `EarthBackground`.
    Make the panel Images transparent with *Raycast Target* off, and add `PanelIntro`.
    Add `UIFeel` to buttons, stars, the prompt, score, streak and final score.
    Assign `Background` and `Points Popup` on the GameManager.
13. Sound window: add a last Canvas child with `SettingsMenu`, holding an open button and a
    disabled overlay with two sliders (0 to 1), two labels and a close button. Assign them,
    then assign `Settings` on the GameManager.
14. Title, save slots and tutorial: add the TitlePanel and SlotPanel (`SlotMenu`) panels,
    a Coach box (`TutorialScreen`) on GameplayPanel, a home button (with a child Image assigned to `Menu Back Icon`) and slot text on MainMenuPanel, and assign them all.
    `SlotMenu` also needs a hidden name box: overlay, `TMP_InputField`, Start and Cancel buttons.
    The speaker button needs a child Image assigned to `Open Icon` on `SettingsMenu`.

## 2. Data and flags

- Data file: `Assets/Resources/countries.json`.
- Flags: `Assets/Resources/Flags/<flagSpriteName>.png`, for example `Flags/ke.png`.
- The data holds 195 countries. File names are ISO 3166-1 alpha-2 codes in lower case.
- The 195 included flags are 640 px wide PNGs from `https://flagcdn.com/w640/<code>.png`.
  The provider, flagpedia.net, states that they are public domain and free for commercial use.
- Images placed in that folder are imported as sprites automatically.
- Use only flag images whose license allows your use.
- A missing PNG gives a colored placeholder with the country name on it.

## 3. Scripts

| File | Role |
| --- | --- |
| `Scripts/QuizDataModels.cs` | Enums and data classes |
| `Scripts/QuizDatabaseLoader.cs` | JSON loading, filtering, question and distractor generation, flag loading |
| `Scripts/SaveSystem.cs` | Save slots in `PlayerPrefs` |
| `Scripts/SlotMenu.cs` | New Game and Load Game slot picker |
| `Scripts/TutorialScreen.cs` | Tutorial coach box |
| `Scripts/GameManager.Tutorial.cs` | Practice game steps |
| `Scripts/GameManager.cs` | State, scoring, timer, unlocking, panels |
| `Scripts/GameManager.Challenge.cs` | Globe Challenge and run-time layout changes |
| `Scripts/GlobeData.cs` | Country borders and distances |
| `Scripts/GlobeView.cs` | Spinning globe with the highlighted country |
| `Scripts/AudioManager.cs` | Music, sound effects, saved volumes |
| `Scripts/SynthSounds.cs` | Sounds and music generated in code |
| `Scripts/SettingsMenu.cs` | Volume window |
| `Scripts/QuizSprites.cs` | Placeholder and star sprites made in code |
| `Scripts/EarthBackground.cs` | Stars and spinning Earth, drawn in code (rough outlines) |
| `Scripts/UIFeel.cs` | Hover, press, pop, shake |
| `Scripts/PanelIntro.cs` | Panel fade-in |
| `Scripts/FloatingText.cs` | Rising points text |
| `Editor/QuizSceneBuilder.cs` | Scene builder and flag import settings |
| `Editor/StoppedViewPreview.cs` | Shows the last run's title screen in the stopped Game view. Turn it off under **Tools > Flag Quiz > Show Latest Look When Stopped** to edit the title screen |

## Rules of the game

- Modes: *Guess the Flag* shows a name and 4 flags. *Guess the Country* shows a flag and 4 names.
  *Guess the Capital* shows a country and 4 capitals.
- Any country can be asked. A continent stage has 5 questions and World Mix has 10, picked
  at random. Playing a stage again asks new countries until all of them had a turn.
- Wrong answers come from the same continent as the right answer.
- *Globe Challenge* has 18 questions, 3 from each of the 6 continents, in random order. The
  globe spins, stops, zooms in and highlights a country. The wrong options are 3 of its 5
  nearest countries. There are 15 seconds per question after the globe stops. Very small
  countries are never asked, because they are too hard to see.
- Borders come from Natural Earth 1:50m (public domain), reduced to
  `Assets/Resources/country_shapes.json`.
- Points = (100 + time bonus up to 100) x streak multiplier (x1, x1.25, ... max x2).
- Stars: 50% = 1, 70% = 2, 90% = 3. Below 50% = 0.
- Levels, easiest first: 1 Asia, 2 Europe, 3 North America, 4 South America, 5 Africa,
  6 Oceania, 7 World Mix. The order is a judgement call. Change it in the `Continent` enum
  in `QuizDataModels.cs`, then rebuild the scene.
- Answer time per level: 20, 17, 15, 13, 11, 10, 8 seconds (**Seconds Per Level**).
- Level 1 is open. A level opens when every earlier level has at least 1 star.
- Stars and best scores are saved separately for each slot and mode in `PlayerPrefs`.

Change the numbers in the GameManager Inspector under **Rules**.

## 4. Testing and expansion

### Test with placeholders

A country with no PNG in `Resources/Flags` shows as a colored rectangle with the country name.
The name gives the answer away, which makes testing fast. It disappears for each flag as soon
as you add its PNG.

Checklist:

1. Play Asia in one mode. Check that Europe unlocks.
2. Let the timer run out. The right answer turns green.
3. Pick a wrong answer. It turns red and the streak resets.
4. Stop and press Play again. Stars and best score are still there.

To reset progress, right-click the **GameManager** component header and choose **Reset Progress**.

### Sound

Sound effects and the music loop are generated in code. To use your own, drag clips into the
fields of the AudioManager. The speaker icon (top right) opens two volume sliders, for
music and for effects. The game pauses while that window is open, and the volumes are saved.
If you hear nothing, check that **Mute Audio** is off in the Game view toolbar.

### Edit countries

`countries.json` has one line per country; each needs a PNG in `Resources/Flags`.
A continent needs at least 4 countries. A new country also needs borders in
`country_shapes.json` to appear in the Globe Challenge.
`continent` must be `Africa`, `Asia`, `Europe`, `North America`, `South America` or `Oceania`.
Where a country has several or disputed capitals, the file holds one pick. Change it if needed.
