# MathSafari — Full Project Documentation

> Unity 2D · Single-scene architecture · Preschool math game (ages 3–6)  
> Grades: PRE_K · KINDERGARTEN · GRADE_1  
> 22 units · 2,126 activities · 28 topics · 13 template types

---

## Table of Contents

1. [Architecture Overview](#1-architecture-overview)
2. [Folder Structure](#2-folder-structure)
3. [Boot Sequence](#3-boot-sequence)
4. [Core Systems](#4-core-systems)
5. [Template System](#5-template-system)
6. [Screen System](#6-screen-system)
7. [Progress & Persistence](#7-progress--persistence)
8. [Data Schemas](#8-data-schemas)
9. [Audio](#9-audio)
10. [UI Components](#10-ui-components)
11. [Editor Tools](#11-editor-tools)
12. [External Tools](#12-external-tools)
13. [How To: Add a New Template](#13-how-to-add-a-new-template)
14. [How To: Add a New Screen](#14-how-to-add-a-new-screen)
15. [How To: Add a New Topic](#15-how-to-add-a-new-topic)
16. [Not Yet Implemented](#16-not-yet-implemented)

---

## 1. Architecture Overview

MathSafari runs in a **single Unity scene** (`Assets/MathSafari/Scenes/Main.unity`). There are no scene loads at runtime — all navigation is done by swapping screen prefabs inside a root `RectTransform`.

```
Main.unity
├── GameManager (persistent, DontDestroyOnLoad-like singleton)
│   ├── CurriculumManager    — loads curriculum.json, tracks current unit/activity
│   ├── TopicManager         — loads topics.json, resolves topic → activity lists
│   ├── LearningPathManager  — builds the linear guided path, handles star gates
│   ├── ProgressManager      — local JSON save + event journal, backend-agnostic
│   ├── ActivityLoader       — instantiates template prefabs, routes completion
│   ├── AudioManager         — plays music, narration, SFX from Resources/Audio/
│   ├── ScreenManager        — swaps screen prefabs in/out of ScreenRoot
│   └── (AppBootstrap)       — holds the loading overlay until ready
└── Canvas
    └── ScreenRoot           ← ScreenManager mounts screen prefabs here
```

**Key design principles:**
- Everything the game needs at runtime is a `MonoBehaviour` component on the `GameManager` object, accessible via `GameManager.Instance.<Manager>`.
- Screens are prefabs, not scenes. Switching screens destroys the old prefab and instantiates the new one.
- Activity templates are prefabs loaded from `Resources/Prefabs/Templates/`. The game never hardcodes which template to show — it reads `templateType` from JSON.
- All game data lives in `Resources/Data/` as `TextAsset` JSON files — no `StreamingAssets`, no `File.ReadAllText`. This works on all platforms including iOS and Android.

---

## 2. Folder Structure

```
Assets/MathSafari/
├── Editor/
│   ├── LittleMathsSetup.cs        — builds all template prefabs from code
│   ├── SpriteImportProcessor.cs   — auto-reimports sprites on file change
│   └── TemplateTestRunner.cs      — test individual templates from Unity menu
│
├── Resources/                     ← Unity loads these at runtime via Resources.Load<>
│   ├── Data/
│   │   ├── curriculum.json        — all 22 units + 2,126 activities
│   │   └── topics.json            — 28 topics with source filters per grade
│   ├── Prefabs/
│   │   ├── Screens/
│   │   │   ├── Screen_MainMenu.prefab
│   │   │   ├── Screen_Topics.prefab
│   │   │   ├── Screen_UnitMap.prefab
│   │   │   └── Screen_Game.prefab
│   │   └── Templates/
│   │       ├── Template_NUMBER_INTRO.prefab
│   │       ├── Template_COUNT_AND_TAP.prefab
│   │       └── ... (one prefab per template type)
│   ├── Sprites/
│   │   └── topic_cards/           — AI-generated topic card images (topicId.png)
│   └── Audio/
│       └── ... (narration, music, sfx clips)
│
├── Scenes/
│   └── Main.unity                 — the only scene
│
└── Scripts/
    ├── Core/                      — managers and bootstrap
    ├── Data/                      — data model classes
    ├── Net/                       — progress backend interface + implementations
    ├── Templates/                 — one .cs per template type
    ├── ThirdParty/                — LeanTween helpers
    └── UI/                        — shared UI components

Tools/ai_sprites/                  ← Python scripts for sprite generation (outside Assets)
├── generate.py                    — AI sprite generation via API
├── build_cards.py                 — builds topic card images from topics.json
└── extract_cards.py               — extracts/crops card images
```

**Runtime data written by the game:**
```
Application.persistentDataPath/
├── progress_local.json            — full ProfileProgress snapshot (fast read on launch)
└── progress_events.ndjson        — append-only event journal (used for backend migration)
```

---

## 3. Boot Sequence

```
AppBootstrap.Start()
  ↓ GameManager.Awake() → InitManagers()
      ↓ Progress.LoadProgress()          — loads progress_local.json (or migrates PlayerPrefs)
      ↓ Curriculum.LoadCurriculum()      — parses curriculum.json
      ↓ WaitUntil(Curriculum.IsLoaded)
      ↓ Topics.LoadCatalog(Curriculum)   — parses topics.json, resolves topic filters
      ↓ Path.BuildPath(Curriculum)       — flattens all activities into linear path
  ↓ AppBootstrap hides loading overlay
  ↓ Screens.Show("MainMenu")
```

If `curriculum.json` fails to load, the loading overlay stays up and nothing is shown. All other failures are logged but non-fatal.

---

## 4. Core Systems

### GameManager

**File:** `Scripts/Core/GameManager.cs`  
Singleton. Holds references to every other manager. All game code accesses managers through `GameManager.Instance.*`.

```csharp
GameManager.Instance.Curriculum   // CurriculumManager
GameManager.Instance.Topics       // TopicManager
GameManager.Instance.Path         // LearningPathManager
GameManager.Instance.Progress     // ProgressManager
GameManager.Instance.Loader       // ActivityLoader
GameManager.Instance.Audio        // AudioManager
GameManager.Instance.Screens      // ScreenManager
```

---

### ScreenManager

**File:** `Scripts/Core/ScreenManager.cs`  
Loads screen prefabs from `Resources/Prefabs/Screens/Screen_<name>.prefab`. Destroys the current screen before instantiating the next one. Managers and data survive between screens.

```csharp
GameManager.Instance.Screens.Show("MainMenu");  // → Screen_MainMenu.prefab
GameManager.Instance.Screens.Show("Topics");    // → Screen_Topics.prefab
GameManager.Instance.Screens.Show("UnitMap");   // → Screen_UnitMap.prefab
GameManager.Instance.Screens.Show("Game");      // → Screen_Game.prefab
```

**Available screens:**

| Name | Prefab | Controller Script |
|---|---|---|
| `MainMenu` | `Screen_MainMenu.prefab` | `MainMenuController.cs` |
| `Topics` | `Screen_Topics.prefab` | `TopicListController.cs` |
| `UnitMap` | `Screen_UnitMap.prefab` | `UnitMapController.cs` |
| `Game` | `Screen_Game.prefab` | `GameScreenController.cs` |

---

### CurriculumManager

**File:** `Scripts/Core/CurriculumManager.cs`  
Loads `curriculum.json` once. Tracks which unit and activity are currently selected. Unit unlock logic lives here.

```csharp
Curriculum.GetUnit("unit_01")                        // → UnitData
Curriculum.IsUnitUnlocked(unit)                      // checks unlockRequirement.minStars
Curriculum.SetActivity("unit_01", "u01_a016")        // sets CurrentUnit + CurrentActivity
Curriculum.SetFirstActivityInUnit("unit_02")
Curriculum.GetNextActivity()                         // next sequential activity in CurrentUnit
Curriculum.CurrentUnit     // UnitData
Curriculum.CurrentActivity // ActivityData
```

**Unit unlock rule:**  
Each unit has an optional `unlockRequirement: { unitId, minStars }`. The child must earn at least `minStars` total stars in the required unit before the next unit unlocks. First unit has no requirement.

**Star gate within a unit:**  
Each activity has `starsRequired`. `GetNextActivity()` checks the child's cumulative unit stars against `starsRequired` before returning the next activity.

---

### TopicManager

**File:** `Scripts/Core/TopicManager.cs`  
Loads `topics.json`. Each topic is a **filter** over the curriculum (by unitId + templateTypes), not a flat list. Resolves filters to concrete `ActivityRef` lists at load time and caches them.

```csharp
Topics.GetTopicsForGrade("PRE_K")                    // → List<TopicData>
Topics.GetActivities("t01")                          // → List<ActivityRef> (resolved)
Topics.GetTopicProgress("t01", progress)             // → (completed, total, stars)
Topics.GetNextActivityInTopic("t01", progress)       // → first ActivityRef with 0 stars
```

**ActivityRef:**
```csharp
public class ActivityRef {
    public string unitId;
    public ActivityData activity;
}
```

---

### LearningPathManager

**File:** `Scripts/Core/LearningPathManager.cs`  
Flattens every unit's activities (in `activityOrder`) into a single ordered list — the guided path. "Continue" on the main menu always picks up at the right spot.

```csharp
Path.GetNextActivity()           // first unplayed activity in the first unlocked unit
Path.GetSessionQueue(10)         // next 10 activities from the resume point
Path.GetPathProgress()           // → (completed, total)
```

**Priority logic in `GetNextActivity()`:**
1. First unplayed activity (stars == 0) in an unlocked unit → play forward
2. If the next unplayed activity is in a locked unit → send child back to earn more stars (returns lowest-starred activity from unlocked units)
3. Everything done → replay the lowest-starred activity (mastery mode)

---

### ActivityLoader

**File:** `Scripts/Core/ActivityLoader.cs`  
Loads a template prefab, calls `Populate()`, listens for `OnComplete`, records the result, and advances the `PlaySession` queue.

**Flow for each activity:**
```
LoadActivity(ActivityData)
  → loads Resources/Prefabs/Templates/Template_<type>.prefab
  → Instantiate under _templateParent (set by GameScreenController)
  → template.Populate(templateData JToken, ActivityData meta)
  → starts timer, plays narration + music

OnComplete(starsEarned) fires from the template
  → Progress.RecordCompletion(activity, unitId, stars, wrongAnswers, duration, topicId)
  → Progress.SavePathPosition() if in Path mode
  → shows StarRewardUI
  → AdvanceToNext() → next in PlaySession queue, or returns to the source screen
```

---

### PlaySession

**File:** `Scripts/Core/PlaySession.cs`  
Static class holding the current activity queue. Set up by whichever screen starts play; consumed by `ActivityLoader`.

```csharp
PlaySession.StartPath(queue)           // guided learning path (returns to MainMenu)
PlaySession.StartTopic(topicId, queue) // topic mode (returns to Topics screen)
PlaySession.StartUnit(unitId, queue)   // unit mode (returns to UnitMap)

PlaySession.Current    // current ActivityRef
PlaySession.HasNext    // whether more remain
PlaySession.Advance()  // moves to next, returns it
PlaySession.Clear()    // resets
PlaySession.CurrentMode  // Mode.Path | Mode.Topic | Mode.Unit | Mode.None
PlaySession.SourceId     // topicId or unitId (for Mode.Topic / Mode.Unit)
PlaySession.ReturnScene  // screen name to show when queue is exhausted
```

---

## 5. Template System

### Interface

**File:** `Scripts/Core/IActivityTemplate.cs`
```csharp
public interface IActivityTemplate {
    void Populate(JToken templateData, ActivityData activityMeta);
    event Action<int> OnComplete;   // fires with starsEarned (0–3)
    void OnExit();
}
```

### BaseTemplate

**File:** `Scripts/Templates/BaseTemplate.cs`  
Abstract MonoBehaviour all templates extend. Handles star calculation and the `Complete()` call.

```csharp
protected abstract void OnPopulate(JToken data);
protected void Complete(bool allCorrect);          // fires OnComplete with calculated stars
protected virtual int CalculateStars(bool allCorrect);
// Stars: 0 wrong = max stars, 1 wrong = max-1, 2+ wrong = 1
// max is activityMeta.starsAvailable (usually 3)
```

### All Template Types

| Enum Value | Prefab | Script | Data Class |
|---|---|---|---|
| `NUMBER_INTRO` | `Template_NUMBER_INTRO` | `NumberIntroTemplate.cs` | `NumberIntroData` |
| `COUNT_AND_TAP` | `Template_COUNT_AND_TAP` | `CountAndTapTemplate.cs` | `CountAndTapData` |
| `DRAG_TO_COUNT` | `Template_DRAG_TO_COUNT` | `DragToCountTemplate.cs` | `DragToCountData` |
| `MATCH_NUMBER_TO_GROUP` | `Template_MATCH_NUMBER_TO_GROUP` | `MatchNumberToGroupTemplate.cs` | `MatchNumberToGroupData` |
| `COMPARE_GROUPS` | `Template_COMPARE_GROUPS` | `CompareGroupsTemplate.cs` | `CompareGroupsData` |
| `QUIZ_MULTIPLE_CHOICE` | `Template_QUIZ_MULTIPLE_CHOICE` | `QuizMultipleChoiceTemplate.cs` | `QuizMultipleChoiceData` |
| `NUMBER_ORDER` | `Template_NUMBER_ORDER` | `NumberOrderTemplate.cs` | `NumberOrderData` |
| `FILL_IN_THE_BLANK` | `Template_FILL_IN_THE_BLANK` | `FillInTheBlankTemplate.cs` | `FillInTheBlankData` |
| `NUMBER_LINE` | `Template_NUMBER_LINE` | `NumberLineTemplate.cs` | `NumberLineData` |
| `ADDITION_VISUAL` | `Template_ADDITION_VISUAL` | `AdditionVisualTemplate.cs` | `AdditionVisualData` |
| `SHAPE_INTRO` | `Template_SHAPE_INTRO` | `ShapeIntroTemplate.cs` | `ShapeIntroData` |
| `IDENTIFY_SHAPE` | `Template_IDENTIFY_SHAPE` | `IdentifyShapeTemplate.cs` | `IdentifyShapeData` |
| `SORT_AND_CLASSIFY` | `Template_SORT_AND_CLASSIFY` | `SortAndClassifyTemplate.cs` | `SortAndClassifyData` |

### Template Data Flow

Activity JSON in `curriculum.json`:
```json
{
  "activityId": "u01_a016",
  "templateType": "DRAG_TO_COUNT",
  "starsAvailable": 3,
  "templateData": {
    "question": "Drag 4 apples into the basket",
    "targetCount": 4,
    ...
  }
}
```

The `templateData` block is an opaque `JToken` in `ActivityData.extraFields["templateData"]`. Each template's `OnPopulate()` deserializes it to its specific data class:
```csharp
protected override void OnPopulate(JToken data) {
    var d = data.ToObject<DragToCountData>();
    // use d.targetCount, d.draggableSprite, etc.
}
```

### ShapeIntro — important note

`ShapeIntroTemplate.cs` uses **direct field references** (not a ScrollRect/page system). Fields are assigned in the prefab inspector:
- `_shapeImage`, `_nameText`, `_sidesText`, `_descText`, `_pageIndicator`
- `_nextButton`, `_nextButtonLabel`

Tapping Next advances `_current` index and calls `ShowShape(_current)`. On the last shape, calls `Complete(true)`. The Next button label auto-changes to "Done!" on the last shape.

---

## 6. Screen System

### MainMenu (`Screen_MainMenu.prefab` / `MainMenuController.cs`)

**Buttons:**
- **Continue** → `Path.GetSessionQueue(10)` → `PlaySession.StartPath()` → Show "Game"
- **Topics** → Show "Topics"
- **Worlds** → Show "UnitMap"
- **Settings** → not yet implemented

**Progress text:** shows `done/total activities • X stars` from `LearningPathManager` and `ProgressManager`.

---

### Topics (`Screen_Topics.prefab` / `TopicListController.cs`)

Grade tabs (All / PRE_K / KINDERGARTEN / GRADE_1) filter the topic grid.  
Each topic card shows `completed/total` progress from `TopicManager.GetTopicProgress()`.  
Tapping a card: queues all unplayed activities in the topic → `PlaySession.StartTopic()` → Show "Game".  
If everything in a topic is done, the full list is queued for replay.

---

### UnitMap (`Screen_UnitMap.prefab` / `UnitMapController.cs`)

Shows all units as cards. Locked units are visually dimmed. Tapping an unlocked unit shows its activities (`ActivityListPanel`).

---

### Game (`Screen_Game.prefab` / `GameScreenController.cs`)

On `Start()`: sets `ActivityLoader._templateParent` to this screen's `_templateParent` RectTransform, then calls `Loader.LoadActivity(Curriculum.CurrentActivity)`.

The template is instantiated as a child of `_templateParent`. When it completes, `ActivityLoader` either advances the `PlaySession` queue or navigates back to the return screen.

---

## 7. Progress & Persistence

### Data Model

**File:** `Scripts/Data/ProgressData.cs`

```csharp
ProfileProgress {
    string profileId          // "local" by default; set to server UUID when API is live
    string displayName        // child's name
    string gradeId            // PRE_K | KINDERGARTEN | GRADE_1
    Dictionary<string, ActivityRecord> activities  // activityId → record
    string pathUnitId         // resume point unit
    string pathActivityId     // resume point activity
    int    currentStreakDays
    string lastPlayedUtc
    int    totalSessions
    long   revision           // increments on every save
}

ActivityRecord {
    int    stars              // best result, 0–3. NEVER decremented.
    int    attempts           // total plays (including replays)
    int    wrongAnswers       // cumulative across all attempts
    string firstCompletedUtc
    string lastPlayedUtc
}

ProgressEvent {
    string eventId            // GUID — idempotency key for backend
    string profileId
    string activityId
    string unitId
    string topicId            // null if played from path/unit mode (not topic mode)
    string templateType
    int    starsEarned        // this attempt's stars
    int    wrongAnswers
    float  durationSeconds
    string completedUtc
}
```

### ProgressManager

**File:** `Scripts/Core/ProgressManager.cs`

**Load on startup:**
```csharp
Progress.LoadProgress()
// reads persistentDataPath/progress_local.json
// migrates old PlayerPrefs["progress"] data if no file found
```

**Record a completion:**
```csharp
Progress.RecordCompletion(
    activity,       // ActivityData
    unitId,         // string
    stars,          // int 0-3
    wrongAnswers,   // int (default 0)
    durationSeconds,// float (default 0)
    topicId         // string (default null — set when playing from Topic mode)
);
// → updates local activities dict (max stars rule)
// → writes progress_local.json
// → appends event to progress_events.ndjson
// → calls backend.PushEvent()
// → fires OnProgressChanged event
```

**Save learning path position:**
```csharp
Progress.SavePathPosition(unitId, activityId);
```

**Query progress:**
```csharp
Progress.GetActivityStars("u01_a016")  // → int 0–3
Progress.GetUnitStars("unit_01")       // → sum of all activity stars in unit
Progress.GetTotalStars()               // → sum across all activities
```

### Star Calculation

```csharp
// In BaseTemplate.CalculateStars():
0 wrong answers  → starsAvailable (usually 3)
1 wrong answer   → max(1, starsAvailable - 1)
2+ wrong answers → 1
allCorrect=false → 0
```

Stars in `ActivityRecord` only ever increase (`if (stars > rec.stars) rec.stars = stars`).

### Backend Interface

**File:** `Scripts/Net/IProgressBackend.cs`
```csharp
public interface IProgressBackend {
    IEnumerator PushEvent(ProgressEvent evt, Action<bool> done);
    IEnumerator FetchProfile(string profileId, Action<ProfileProgress> done);
    IEnumerator PushSnapshot(ProfileProgress data, Action<bool> done);
}
```

**Implementations:**

| Class | File | What it does |
|---|---|---|
| `LocalProgressBackend` | `Net/LocalProgressBackend.cs` | Appends events to `progress_events.ndjson`. FetchProfile returns null (local file is authoritative). |
| `RestProgressBackend` | `Net/RestProgressBackend.cs` | Calls `POST /v1/progress/{id}/activity`. FetchProfile calls `GET /v1/progress/{id}`. |

**Switching to REST** (one line change in `GameManager` or `AppBootstrap`):
```csharp
Progress.SetBackend(new RestProgressBackend("https://api.mathsafari.io", token));
```

**Migration from local → backend:**  
Every event in `progress_events.ndjson` is a complete `ProgressEvent` JSON object on its own line. Replay all lines to `POST /v1/progress/{id}/activity` to hydrate the server. Server deduplicates on `eventId` — safe to retry.

---

## 8. Data Schemas

### curriculum.json

Located at `Resources/Data/curriculum.json`. Loaded by `CurriculumManager`.

```json
{
  "curriculum": {
    "id": "mathsafari_v1",
    "totalUnits": 22,
    "totalActivities": 2126,
    "units": [
      {
        "unitId": "unit_01",
        "unitTitle": "Counting 1–5",
        "unitOrder": 1,
        "unlockRequirement": null,
        "theme": "forest",
        "totalActivities": 96,
        "activities": [
          {
            "activityId": "u01_a001",
            "activityOrder": 1,
            "title": "Meet the Number 1",
            "templateType": "NUMBER_INTRO",
            "starsRequired": 0,
            "starsAvailable": 3,
            "audio": {
              "narration": "audio/narration/u01_a001.mp3",
              "bgMusic": "audio/music/forest_theme.mp3",
              "sfxSuccess": "audio/sfx/chime.mp3",
              "sfxFail": "audio/sfx/oops.mp3"
            },
            "templateData": {
              "number": 1,
              "numberWord": "one",
              ...
            }
          }
        ]
      }
    ]
  }
}
```

**C# classes:** `CurriculumRoot` → `CurriculumData` → `UnitData` → `ActivityData`  
`ActivityData.extraFields["templateData"]` holds the template-specific payload as a `JToken`.

---

### topics.json

Located at `Resources/Data/topics.json`. Loaded by `TopicManager`.

```json
{
  "version": "1.0",
  "grades": [
    { "gradeId": "PRE_K", "label": "Pre-K", "ageRange": "3–4" },
    { "gradeId": "KINDERGARTEN", "label": "Kindergarten", "ageRange": "4–5" },
    { "gradeId": "GRADE_1", "label": "Grade 1", "ageRange": "5–6" }
  ],
  "topics": [
    {
      "topicId": "t01",
      "title": "Counting 1–5",
      "gradeId": "PRE_K",
      "icon": "🔢",
      "description": "Learn to count objects up to 5",
      "accent": "#4A90D9",
      "sources": [
        {
          "unitId": "unit_01",
          "templateTypes": ["NUMBER_INTRO", "COUNT_AND_TAP", "DRAG_TO_COUNT"]
        }
      ]
    }
  ]
}
```

**How topics resolve to activities:**  
`TopicManager.ResolveTopic()` iterates each `source`, finds the unit in curriculum, filters activities by `templateTypes` (empty = all). The result is a cached `List<ActivityRef>` per topicId.

**Pedagogical design:**  
Each topic follows a Concrete → Connect → Reason → Apply → Check arc using 3–5 template types. Template variety prevents repetition across a topic's activities.

---

### Progress Save File

Located at `Application.persistentDataPath/progress_local.json`:

```json
{
  "schemaVersion": 1,
  "profileId": "local",
  "displayName": "Little Star",
  "gradeId": "PRE_K",
  "activities": {
    "u01_a001": {
      "stars": 3,
      "attempts": 2,
      "wrongAnswers": 1,
      "firstCompletedUtc": "2026-07-01T10:00:00Z",
      "lastPlayedUtc": "2026-07-01T10:05:12Z"
    }
  },
  "pathUnitId": "unit_01",
  "pathActivityId": "u01_a016",
  "currentStreakDays": 5,
  "lastPlayedUtc": "2026-07-05T09:12:34Z",
  "totalSessions": 23,
  "revision": 47
}
```

### Event Journal

Located at `Application.persistentDataPath/progress_events.ndjson`:

Each line is one JSON object:
```json
{"eventId":"b9e1...","profileId":"local","activityId":"u01_a016","unitId":"unit_01","topicId":"t02","templateType":"DRAG_TO_COUNT","starsEarned":3,"wrongAnswers":0,"durationSeconds":45.2,"completedUtc":"2026-07-05T09:12:34Z"}
```

---

## 9. Audio

**File:** `Scripts/Core/AudioManager.cs`  
Three `AudioSource` components: music (looping), narration (voice), SFX (one-shot).

Audio clips are loaded from `Resources/Audio/<filename-without-extension>` and cached in a dictionary.

```csharp
Audio.PlayMusic("audio/music/forest_theme.mp3")
Audio.PlayNarration("audio/narration/u01_a001.mp3")
Audio.PlaySFX("audio/sfx/chime.mp3")
Audio.StopMusic()
Audio.StopNarration()
```

Paths in JSON can include directory and extension — the `AudioManager` strips them to match the Resources path. Place files at `Assets/MathSafari/Resources/Audio/` (subdirectories are fine).

---

## 10. UI Components

### SpriteLoader (`Scripts/UI/SpriteLoader.cs`)
Loads sprites from `Resources/Sprites/` asynchronously. Caches loaded sprites.
```csharp
SpriteLoader.Load("sprites/topic_cards/t01.png", sprite => image.sprite = sprite);
```

### StarRewardUI (`Scripts/UI/StarRewardUI.cs`)
Full-screen star animation shown after each activity. `Show(starsEarned, maxStars, onContinue)` displays the result, then calls `onContinue` when dismissed.

### HUD (`Scripts/UI/HUD.cs`)
In-game heads-up display shown during activity play. `Refresh()` updates it from `CurriculumManager.CurrentActivity`. Called by `ActivityLoader` when loading each new activity.

### TopicCard (`Scripts/UI/TopicCard.cs`)
Card prefab used in the Topics screen grid.
```csharp
card.Setup(topic, completed, total, onPlayCallback);
// Shows: title (accent-colored), description, progress bar + "X/Y" text, illustrated card background
```
Card background sprite loaded from `Resources/Sprites/topic_cards/<topicId>.png`.

### TopicListController (`Scripts/UI/TopicListController.cs`)
Controls the Topics screen. Builds grade tabs and topic card grid. Handles topic → play routing.

### ActivityListPanel (`Scripts/UI/ActivityListPanel.cs`)
Panel inside UnitMap showing individual activities for a selected unit.

### GroupPanel / DragDropUtil / TapCard
Shared utility components used across multiple templates:
- `GroupPanel` — renders a group of object sprites in a grid
- `DragDropUtil` — generic drag-and-drop logic used by `DragToCountTemplate`
- `TapCard` — tappable object card used by `CountAndTapTemplate`

### SafeAreaPanel (`Scripts/UI/SafeAreaPanel.cs`)
Adjusts a RectTransform to the device's safe area (notches, home bars). Attach to root panels.

---

## 11. Editor Tools

### LittleMathsSetup (`Editor/LittleMathsSetup.cs`)

Menu: `Little Math Stars → Setup`

| Menu Item | Action |
|---|---|
| 1. Build All | Runs all builders below |
| 2. Ensure Folders | Creates all required folder structure |
| 3–7. Build [TemplateName] | Builds one specific template prefab |
| 8a. Build Screens | Builds all 4 screen prefabs |
| 8b. Force Rebuild All Template Prefabs | Rebuilds every template from scratch |

Prefab paths:
- Templates → `Assets/MathSafari/Resources/Prefabs/Templates/Template_<TYPE>.prefab`
- Screens → `Assets/MathSafari/Resources/Prefabs/Screens/Screen_<NAME>.prefab`

**After modifying a template script**, run **8b. Force Rebuild All Template Prefabs** from the Unity menu to regenerate the prefab with the updated component layout.

### TemplateTestRunner (`Editor/TemplateTestRunner.cs`)

Menu: `Little Math Stars → Test Templates → [TemplateName]`

Loads `Main.unity`, sets up a test activity using sample data, and runs it directly — without going through the normal boot sequence.

### SpriteImportProcessor (`Editor/SpriteImportProcessor.cs`)

Runs automatically when assets are imported into `Assets/MathSafari/Resources/Sprites/`. Sets the correct import settings (sprite mode, pixels-per-unit, texture type) so sprites don't need manual configuration.

---

## 12. External Tools

Located in `Tools/ai_sprites/` (outside the Unity `Assets` folder).

### generate.py
Calls an AI image API to generate sprites. Outputs to `../../Assets/MathSafari/Resources/Sprites/`.

### build_cards.py
Reads `../../Assets/MathSafari/Resources/Data/topics.json`, generates topic card images, outputs to `../../Assets/MathSafari/Resources/Sprites/topic_cards/`.

### extract_cards.py
Crops/extracts card images. Output path is absolute (points into MathSafari Resources).

### intake.py
Asset intake utility — handles bringing external images into the project.

---

## 13. How To: Add a New Template

**Step 1 — Define the data class** in `Scripts/Data/CurriculumData.cs`:
```csharp
[Serializable]
public class MyNewData {
    public string question;
    public int correctAnswer;
    // ... fields matching your JSON templateData block
}
```

**Step 2 — Add the enum value** in `Scripts/Data/CurriculumData.cs`:
```csharp
public enum TemplateType {
    // ... existing values ...
    MY_NEW_TEMPLATE
}
```

**Step 3 — Create the template script** in `Scripts/Templates/MyNewTemplate.cs`:
```csharp
public class MyNewTemplate : BaseTemplate {
    [SerializeField] private TMP_Text _questionText;
    // ... serialized fields

    protected override void OnPopulate(JToken data) {
        var d = data.ToObject<MyNewData>();
        _questionText.text = d.question;
        // populate UI
    }

    // Call this when the activity is complete:
    // Complete(true)  → stars based on wrong answer count
    // Complete(false) → 0 stars
}
```

**Step 4 — Add the builder in `LittleMathsSetup.cs`**:
```csharp
// Add to the Build All method and create a new dedicated menu item
[MenuItem("Little Math Stars/Setup/Build MY_NEW_TEMPLATE")]
public static void BuildMyNewTemplate() {
    DoBuildTemplate("MY_NEW_TEMPLATE", BuildMyNew);
}

private static void BuildMyNew(GameObject root) {
    // Add UI elements to root using Unity editor API
    // Example: var text = AddText(root, "QuestionText", ...);
}
```

**Step 5 — Build the prefab**: Run `Little Math Stars → Setup → 8b. Force Rebuild All Template Prefabs` in Unity.

**Step 6 — Add activities to `curriculum.json`** using the new `templateType` and `templateData` structure matching `MyNewData`.

---

## 14. How To: Add a New Screen

**Step 1 — Create the screen prefab** via `LittleMathsSetup.cs` builder, or duplicate an existing screen prefab in `Resources/Prefabs/Screens/`. Name it `Screen_<YourName>.prefab`.

**Step 2 — Create a controller script** `Scripts/Core/YourScreenController.cs`:
```csharp
public class YourScreenController : MonoBehaviour {
    void Start() {
        // Wait for managers if needed
        // Set up buttons etc.
    }
    private void GoBack() => GameManager.Instance.Screens.Show("MainMenu");
}
```

**Step 3 — Navigate to it**:
```csharp
GameManager.Instance.Screens.Show("YourName");  // loads Screen_YourName.prefab
```

That's it — no scene changes, no additional registration needed.

---

## 15. How To: Add a New Topic

**Edit `Resources/Data/topics.json`:**

```json
{
  "topicId": "t27",
  "title": "My New Topic",
  "gradeId": "KINDERGARTEN",
  "icon": "🎯",
  "description": "Short description shown on the topic card",
  "accent": "#E85D5D",
  "sources": [
    {
      "unitId": "unit_05",
      "templateTypes": ["COUNT_AND_TAP", "DRAG_TO_COUNT"]
    },
    {
      "unitId": "unit_06",
      "templateTypes": []
    }
  ]
}
```

- `templateTypes: []` means all templates in that unit are included.
- A topic can span multiple units — just add multiple `sources` entries.
- `accent` is the hex color used for the title and progress text on the card.
- Add a matching card image at `Resources/Sprites/topic_cards/t27.png` (generated by `build_cards.py` or added manually).

No code changes needed — `TopicManager` picks it up automatically on next load.

---

## 16. Not Yet Implemented

| Feature | Notes |
|---|---|
| **Settings screen** | `MainMenuController.OnSettings()` logs a placeholder. No settings UI exists. |
| **World Map / Unit Map** | `UnitMapController.cs` exists but the map layout is minimal. |
| **Backend progress sync** | `RestProgressBackend.cs` is complete and wired. Just needs a server URL + token. Migration via event journal is ready. |
| **Parent dashboard** | No parent view, login, or multi-profile support. |
| **Streak UI** | `currentStreakDays` is calculated and saved but not shown in any UI. |
| **Audio assets** | `AudioManager` is wired; narration/music paths in JSON reference files that may not yet exist in Resources/Audio/. |
| **Push notifications** | Not implemented. |
| **Accessibility / font scaling** | Not implemented. |
| **Localization** | All strings are hardcoded in English. |

---

*MathSafari · Project Documentation · Last updated July 2026*
