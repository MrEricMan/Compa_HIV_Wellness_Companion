# Current Plan Revision: Five-Resident Rooms, Minigames, RSVP and Potluck Progression

All earlier sections are historical context, not work to repeat. The active requested work is the **Five-Resident Campaign** extension at the end of this document: add Elena/Jamii/Adelina/Paco rooms, new dialogue minigames 4 and 5, paired English/Spanish content, scheduled room access with completed-room revisits, five-resident RSVP integration and final park access. Preserve the latest UI correction: NPC-only speech bubbles upper-right, player replies lower-right, and no X controls. Preserve Elena's gameplay and Jamii's existing minigame except explicitly necessary completion/content/localization integration. This revision requires approval before implementation.

# Project Overview
- **Game Title:** Compa HIV Wellness Companion — BubblePop train minigame (project name inferred from its folder; no renaming).
- **High-Level Concept:** Preserve the existing train-stopping minigame while replacing its geometric placeholders with the supplied train artwork. Players shoot webby gunk off the train before reaching the end of the track.
- **Players:** Single player.
- **Inspiration / Reference Games:** Existing BubblePop scene is the functional and composition reference; no new external reference required for this art-only task.
- **Tone / Art Direction:** Match the supplied TrainSprites images and retain the current NPC and interface.
- **Target Platform:** WebGL; Unity 6000.3.19f1.
- **Screen Orientation / Resolution:** Existing landscape layout; Train HUD reference resolution is 1280×720. Check other landscape aspect ratios without changing global display settings.
- **Render Pipeline:** URP, current PC_RPAsset; retain Sprite-Unlit-Default for gameplay sprites.

## Confirmed Scope
User selected:
1. WebbyGunk pieces are different static gunk variants, randomly chosen as bubble replacements, not animation frames.
2. Tile the existing Track.png; do not generate replacement rail art under this approval.
3. Use all five TrainSprites images, keeping the NPC, UI, shooting and game rules unchanged.

# Game Mechanics
## Core Gameplay Loop
Keep existing pointer aiming, leftward shots, randomly populated 8×4 target grid, round progression, inactivity fallback, distance-based loss, final clear-to-win condition and return/progress recording. Only target visuals become gunk variants.

Important actual scene settings override script defaults: track distance is 350, four rounds are configured, target spacing is 0.78, and adjacent popping is disabled. Preserve these serialized values, quotas, limits, intervals, projectile appearance and audio.

## Controls and Input Methods
Project supports both input backends. The active TrainMinigameController uses event-driven Input System mouse and touchscreen actions; preserve them and the existing UI hit blocking. Legacy BubbleShooterScript on NPC is disabled and must remain disabled. Do not add new controls or enable legacy spawning/shooting components.

# UI
No UI redesign or font changes. Keep pause/settings, distance bar, speed text and result/retry/return panels and bindings unchanged.

Composition reference (not a proposed UI replacement):
```text
+---------------------------------------------------+
| Existing title / distance / speed       Pause      |
|       Passing warning signs, away from HUD         |
| [Train + gunk target grid]      [NPC on handcar]    |
| ================= tiled railway ================= |
| Existing instructions                             |
+---------------------------------------------------+
```
Place signs so their embedded artwork is readable without masking targets, firing position or HUD. Remove/disable the duplicate world-space warning text only within the replaced signs if the supplied image already provides the message.

# Key Asset & Context
## Existing assets to modify
- `Assets/Scenes/BubblePopMinigameScene.unity`: replace visual placeholders and wire imported sprites; preserve gameplay and interface references.
- `Assets/Art Assets/TrainSprites/Train.png`: 1024×512, currently Default texture with no sprites. Import as Single sprite; use as the train body visual, removing/disabling the geometric body/roof/cab/window/wheels that it replaces.
- `Assets/Art Assets/TrainSprites/RailwayHandcar.png`: 512×256, currently Default. Import as Single; replace handcar deck/wheels while retaining NPC and firing transform.
- `Assets/Art Assets/TrainSprites/NoTrackAheadSign.png`: 256×256, currently Default. Import as Single; replace both passing warning boards and redundant text where appropriate.
- `Assets/Art Assets/TrainSprites/Track.png`: 512×128, currently Default. Import as Single, Full Rect mesh; repeat at uniform scale to avoid stretching the artwork.
- `Assets/Art Assets/TrainSprites/WebbyGunk.png`: 1024×256, currently Default. Import as Multiple and slice separate static variants. The image dimensions suggest four 256×256 cells, but the actual visible boundaries/transparent margins must be checked before committing those rectangles. Use deterministic names such as WebbyGunk_0… and centered pivots; do not invent additional variants.
- `Assets/Scripts/BubblePop/TrainMinigameController.cs`: only minimal presentation integration for tiled track motion/reset and, if necessary, consistent gunk sizing; retain mechanics and input.

## Proposed new asset
- `Assets/Scripts/BubblePop/TrainTrackScroller.cs`: dedicated tiled-track presentation component, only if existing passing-object movement cannot safely support seamless track wrapping. Tiles repeat at a shared world width; wrap span is tile-count × tile-width, distinct from the existing warning-sign wrap range.

## Important implementation context
- Active scene has geometric train, handcar, track, 22 passing sleepers and two signs. `_passingObjects` currently holds the sleepers and signs; update its bindings to remove retired sleepers and retain the signs.
- Active controller creates targets directly using `_bubbleSprites` in `SpawnRandomBubble()` and sizes them through `MakeSprite(...)`. Assign gunk to this scene array, NOT merely to the legacy Bubble prefab.
- Preserve `_projectileSprite` (BubbleSpriteSheet_26), NPC art (NpcIdle1.png.png), `_spriteMaterial`, grid location/hit behavior and world-space layer order unless a small visual alignment adjustment is necessary.
- Runtime target size uses sprite bounds; padded cells can make visible gunk too small. Verify visible content and fit it comfortably in each existing cell without changing hit radius or spacing.
- `Assets/Prefabs/BubblePopPrefabs/Bubble.prefab` and `Projectile.prefab`, original BubbleSpriteSheet and shared UI/pause prefabs are not in scope for edits.
- Read-only dependency inspection found no scene/prefab references to the five TrainSprites textures yet. TrainMinigameController is referenced by this minigame scene. Recheck impact before execution using the dependency tool if available, otherwise AssetDatabase dependency/dependent queries.
- No existing plan was found: `Assets/Plans/` did not exist during inspection.
- This is sprite-sheet slicing and direct sprite assignment, not a SpriteAtlas packaging change. No Addressables, atlas generator, new packages or packing settings are required.

# Implementation Steps
1. **Validate source art and impact.**
   - Inspect all five images visually, including alpha, orientation, actual gunk boundaries and Track.png edge continuity.
   - Recheck dependencies/dependents for all edited assets and scripts before modifications; preserve asset GUIDs by editing importers in place rather than replacing source files.
   - Confirm the loaded scene has no unrelated unsaved changes before saving.
   - **Dependencies:** Approval of this plan.

2. **Import the five images and slice gunk.**
   - Use TextureImporter settings for Single/Multiple sprites and Sprite Editor data-provider APIs for slicing when available; never hand-edit .meta files.
   - Set alpha handling appropriate to the supplied files, consistent filtering/PPU, and retain full source resolution without unnecessary CPU Read/Write access.
   - Verify whether 4×1 slicing matches actual content; create one sub-sprite per supplied design and stable names/IDs. If boundaries differ, use accurate rectangles rather than blind grid assumptions.
   - Reimport and confirm all resulting sprites are valid.
   - **Files:** Five TrainSprites PNG import settings/sub-sprite metadata only; no source image redraw.
   - **Dependencies:** Step 1.

3. **Replace train, handcar and signs in the scene.**
   - Use the train and handcar at uniform scale with wheels aligned to the track; reset placeholder-specific tints to white.
   - Disable/remove only the superseded geometric SpriteRenderers/visual children. Keep needed parent transforms and all controller/gameplay objects intact.
   - Maintain the train behind the gunk and handcar behind the NPC. Fit the visual train to the existing grid rather than rebalancing gameplay.
   - Replace both passing boards with NoTrackAheadSign.png, adjusting position/scale and hiding duplicate text when the image already contains it.
   - **Files:** BubblePopMinigameScene.unity.
   - **Dependencies:** Step 2.

4. **Build a repeating track from existing Track.png.**
   - Replace the stretched blank rail and individual placeholder sleepers with repeated full Track.png tiles at uniform scale.
   - Cover the orthographic camera view plus offscreen wrap padding; tile spacing must equal the sprite's world width. Check wheel baseline and seams.
   - Retain existing sign motion. Remove retired sleepers from `_passingObjects` so no missing references remain.
   - If needed, introduce TrainTrackScroller with a track-specific wrap span; call it from the active controller's existing unpaused Update using the same round train speed × scenery scale. Reset it from RestartGame. It must not independently move during pause/end or alter round speed.
   - Keep scrolling at all four configured round speeds. Do not reuse the fixed 22-unit sign wrap span unless it is mathematically compatible with the tile strip.
   - If Track.png has unavoidable artwork seams, report the issue for a separate art decision rather than silently remaking the rail.
   - **Files:** BubblePopMinigameScene.unity; optionally TrainTrackScroller.cs and minimal TrainMinigameController.cs integration.
   - **Dependencies:** Steps 2–3.

5. **Wire gunk into live target spawning.**
   - Set Train Challenge `_bubbleSprites` to all sliced WebbyGunk variant sprites in a stable order. Keep random variant selection and projectile sprite unchanged.
   - Check target visibility and bounds at 0.78 cell spacing, retaining existing hit testing and single-target popping.
   - Prefer import rectangles/pivots and scene assignments over controller changes. If source margins require a visual size adjustment, scope it to gunk targets only, not projectile scaling.
   - **Files:** BubblePopMinigameScene.unity; TrainMinigameController.cs only if unavoidable for presentation sizing.
   - **Dependencies:** Steps 2–4.

6. **Verify and save the integration.**
   - Run the checks below, inspect console, and compare serialized gameplay values with the pre-edit state.
   - Save only the intended scene/assets and report the actual changed files and any unresolved visual limitation.
   - **Dependencies:** Steps 3–5.

# Verification & Testing
## Asset/import checks
- All five supplied images are imported as usable sprites and appear in the minigame.
- Each gunk sub-sprite isolates one complete design, without clipping/neighbour bleed, with stable names and usable pivots.
- Train/handcar/signs are not distorted or accidentally tinted; no duplicated geometric placeholder art remains visible.
- Source PNGs/GUIDs remain intact; other scenes and legacy prefabs are unchanged.

## Scene/runtime checks
- Fresh start spawns visible random gunk variants, not the old bubbles; enough sampling demonstrates every supplied variant can spawn.
- NPC and firing point remain correctly aligned with the handcar; leftward projectiles still hit intended targets and UI clicks do not fire.
- Gunk stays readable on the train with correct draw order; signs do not obscure HUD or targets.
- Track is gap-free over multiple wraps at every round speed; tiles do not stretch, jump, overlap incorrectly or expose old sleepers.
- Pause freezes both track/sign motion and gameplay; resuming continues cleanly. Loss/win freezes scenery as before. Retry restores track and warning positions without drift/duplicate tiles.
- Preserve four rounds, track distance 350, spacing 0.78, adjacent popping disabled, inactivity fallback, quotas, audio, win recording and return behavior.
- Exercise lose/retry and win/return paths with existing controls; no console errors or missing references.

## Layout and WebGL checks
- Inspect Game view at 1280×720, 1920×1080 and a wider landscape aspect ratio; camera coverage and HUD/target readability remain acceptable.
- Perform a WebGL build/smoke test if the installed build support and environment allow it; otherwise explicitly report that browser verification remains pending.
- No unit-test framework installation is required for this visual integration. If an existing test setup is available, add targeted track-wrap/reset assertions; otherwise use deterministic manual wrap/reset checks.

---

# Lobby Day Progression — Active Implementation Extension

# Project Overview
- **Game Title:** Compa HIV Wellness Companion.
- **High-Level Concept:** On Day 1 an otherwise empty lobby introduces Kai's room visit through Compa. Winning Kai's train minigame and finishing the room follow-up begins Day 2 in the lobby, where Kai replaces Compa and can be spoken to through the existing dialogue presentation.
- **Players:** Single player.
- **Inspiration / Reference Games:** The project's existing NPCInteractionScene is the interaction/dialogue reference; no external redesign.
- **Tone / Art Direction:** Preserve lobby environment, existing Compa/Kai sprites, dialogue styling and friendly guidance.
- **Target Platform:** WebGL, including mouse and phone touch; Unity 6000.3.19f1.
- **Screen Orientation / Resolution:** Existing landscape layouts; validate 16:9 and wide-phone landscape aspect ratios.
- **Render Pipeline:** Existing URP PC_RPAsset; no rendering-pipeline changes.

## Confirmed Requirements
- Day 1: only the visible Compa world NPC is present; Kai and the already-hidden Companion/Player world objects remain absent. UI labels such as RSVP attendee names are not world NPCs and are not removed.
- Dialogue opens only by tapping/clicking the NPC, not automatically on lobby entry.
- Compa's exact Day 1 line: “It looks like no one is here! But I hear that Kai has something to say. Head to the elevator to go to their room.”
- Keep the route LobbyScene → Elevator → NPCInteractionScene → BubblePopMinigameScene → NPCInteractionScene post-win dialogue.
- Finish Kai's post-win dialogue, then advance to Day 2 and load LobbyScene.
- Day 2: Compa disappears, Kai appears. Kai's lobby lines are explicitly Inspector-editable placeholders.
- Session-only progression: no new local/cloud save, PlayerPrefs writes, persistence UI or reset menu.

# Game Mechanics
## Core Gameplay Loop
Enter the lobby → tap Compa for guidance → use the existing elevator and Kai room button → talk to Kai and play the existing train minigame → finish the post-win room conversation → return to the changed Day 2 lobby → tap Kai to read editable daily dialogue. Keep failure/retry and room invitation behavior intact. Narrative closure before the day change follows the user's selected approach and avoids losing the existing post-win beat.

## Controls and Input Methods
Use the active InputSystemUIInputModule and event-driven pointer events for both mouse and touch. Reuse the currently empty EventClick.cs as an opt-in world-NPC click adapter implementing IPointerClickHandler and exposing an Inspector UnityEvent. Configure sprite-aligned 3D BoxCollider hit targets and a PhysicsRaycaster on the actual lobby gameplay camera, because this is a 3D lobby with sprite NPCs. Do not use legacy OnMouseDown or polling. Inspect which camera renders the lobby before wiring its raycaster; two camera objects exist.

UI must take priority: clicking Continue/Close, pause, elevator or community-board controls must not also hit a world NPC. Gate opening during modal pause/settings/community panels and avoid duplicate input handling. Existing EventClick usages with an empty event remain inert.

# UI
Reuse the existing NPCInteractionScene dialogue hierarchy and art as a scene-local lobby copy. Do not build a new dialogue design or change shared pause/RSVP/Compa-button prefabs. Preserve the room UI and its callbacks.

```text
Lobby environment
  Day 1: [Compa clickable]              [Elevator]
  Day 2: [Kai clickable]                [Elevator]

On NPC tap:
+-----------------------------------------------+
| NPCName: COMPA or KAI                          |
| Dialogue text                                 |
|                                Continue  Close|
+-----------------------------------------------+
```
Use one shared lobby panel with source-specific dialogue data and an active-source router in LobbyDayController. Continue/Close forward to the selected DialogueTriggers source; selecting a different NPC closes the previous source first. Speaker label is refreshed when selecting Compa/Kai. Put source components and the day controller on always-active objects so hiding an NPC or dialogue panel does not disable the progression subscriptions or lose references.

# Key Asset & Context
## Verified existing systems
- `Assets/Scripts/GameProgressManager.cs`: session singleton initialized before scene load; CurrentDay starts at 1. RecordWin adds a pending follow-up without advancing the day. FinishFollowUp removes it, increments CurrentDay once and emits DayChanged. Reuse without save-system changes.
- `Assets/Scripts/DialogueTriggers.cs`: functional source/proxy conversation handling; PlayerClick, ContinueButton and ExitButton are public. DayDialogue exposes editable day/lines. Its current Day 1 branch always offers a minigame and its Start can auto-open a pending follow-up: lobby use therefore needs an explicit opt-in dialogue-only mode, not just assignment of the text field.
- `Assets/Scripts/EventClick.cs`: currently an empty component with UnityEngine.InputSystem imported. Extend as the configured click adapter rather than inventing another input framework.
- `Assets/Scenes/NPCInteractionScene.unity`: actual dialogue source has the current Kai invitation/post-win lines; `_nextDayScene` is currently APTCenterScene. Existing proxy components point at the source. Change only the source's serialized next-day destination to LobbyScene.
- `Assets/Scenes/LobbyScene.unity`: currently contains active world Compa and Kai, inactive Companion and Player, InputSystemUIInputModule, pause/community/RSVP UI, and an Elevator button. No lobby DialogueTriggers or NPC colliders are presently connected.
- `Assets/Scripts/ElevatorSceneChange.cs`, `ElevatorUIScript.cs`, `LobbyButtons.cs`: existing scene navigation wrappers. The lobby Elevator button routes to Elevator; the elevator KaiButton routes to NPCInteractionScene. Preserve these.
- All required route scenes are enabled in EditorBuildSettings; no build-list change is initially needed.
- Dependency/dependent checks were done through AssetDatabase because the dedicated dependency tool is unavailable in the current tool set. DialogueTriggers/EventClick currently have NPCInteractionScene as a scene dependent; check again before changing source code.

## Files to modify/create
1. `Assets/Scripts/DialogueTriggers.cs`: add a default-off serialized dialogue-only option. In this mode use the existing day/lines array even on Day 1, never auto-open a pending follow-up, never offer/launch a minigame and never consume/advance global progress. Preserve default room behavior and all existing public button signatures; add only any small API required for explicit close/source routing.
2. `Assets/Scripts/EventClick.cs`: add opt-in pointer callback and UnityEvent as described above; empty/unconfigured use does nothing. Do not silently activate any old room click component or replace its existing UI-button route.
3. **New:** `Assets/Scripts/LobbyDayController.cs`: serialized Compa/Kai roots, conversation sources, shared panel/speaker label and relevant modal references. Read CurrentDay on initialization and subscribe/unsubscribe DayChanged. Show Compa for day 1 and Kai for day 2 and later as a conservative fallback; additional future-day scheduling is outside scope. Public click handlers select/open the appropriate source, and Continue/Close route to it. Close stale dialogue on state change/scene exit. Validate references and prevent hidden NPCs from opening conversations.
4. `Assets/Scenes/LobbyScene.unity`: configure sources, reused dialogue UI, day visibility controller, NPC hit targets and click events, gameplay-camera raycaster, and scene-local UI forwarding.
5. `Assets/Scenes/NPCInteractionScene.unity`: set the current Kai source `_nextDayScene` to `LobbyScene`; retain invitation, post-win text, room day-dialogue data and proxy bindings.
6. Optional test files only if existing test tooling supports them; temporary runtime scripts/screenshots must be cleaned up after verification.

No edits to the train minigame, sprite images, elevator scripts, GameProgressManager or unrelated scenes are expected. If discovery reveals a required scope change, report it instead of silently redesigning those systems.

# Implementation Steps
1. **Snapshot actual state and impact.** Read modified source files afresh; inspect the actual room UI hierarchy and source/proxy buttons before copying; confirm lobby camera, visible NPC bounds, existing raycast layers, modal panels and UnityEvent targets. Check scene dirty state and dependencies/dependents before writes. Preserve GUIDs and all unrelated scene settings. **Dependencies:** Approval of this revised plan.
2. **Extend existing dialogue and pointer adapters.** Implement default-off dialogue-only behavior in DialogueTriggers without changing NPCInteractionScene's normal invitation/follow-up paths. Add opt-in EventClick pointer UnityEvent. Handle missing references/empty lines gracefully; closing ordinary lobby dialogue must never call FinishFollowUp or SceneManager.LoadScene. **Files:** DialogueTriggers.cs, EventClick.cs. **Dependencies:** Step 1.
3. **Add lobby day/router component.** Implement LobbyDayController with initialization, DayChanged lifecycle, visibility, selected-source routing, speaker label and modal gating. Keep progression centralized in GameProgressManager and avoid advancing the day here. **File:** LobbyDayController.cs. **Dependencies:** Steps 1–2.
4. **Configure Day 1/2 lobby presentation.** Make a scene-local copy of the existing dialogue UI, remove room-specific forwarding references from that copy and bind lobby Continue/Close. Configure dialogue-only source A with Day 1 Compa's exact line, source B with Day 2 placeholder line(s). Wire source-specific open handlers through EventClick and collider/raycaster setup. Set a safe authored Day 1 NPC state, with runtime controller applying the session state on every entry. Keep Companion/Player hidden; retain current environment, elevator, pause/community controls and existing Compa UI shortcut. **File:** LobbyScene.unity. **Dependencies:** Steps 2–3.
5. **Connect the selected next-day route.** Change the real Kai conversation source's `_nextDayScene` to LobbyScene, not every proxy/default and not the win-return scene. Winning still returns to NPCInteractionScene; closing its post-win panel early leaves the follow-up pending; final Continue advances once and returns to LobbyScene. **File:** NPCInteractionScene.unity. **Dependencies:** Steps 1 and 4.
6. **Verify and hand off.** Run the tests below, inspect console and render the dialogue in both lobby states. Save only intended files. Report where the editable Kai lobby lines live in the Inspector and any unverified physical-browser/touch tests. **Dependencies:** Steps 4–5.

# Verification & Testing
- Fresh session/open LobbyScene: CurrentDay=1, Compa active, Kai inactive, other world NPCs absent and dialogue closed.
- Mouse click and touchscreen tap on Compa both open the reused panel with the exact guidance and correct speaker. Continue on its last line closes only; repeated interactions do not replace guidance with the room invitation, launch a minigame, or advance a day.
- UI/modal tests: Continue/Close each process once; taps on dialogue/pause/settings/community/elevator controls do not trigger NPC interaction behind them. Pause/modal state cannot open lobby conversations.
- Existing route: Lobby Elevator → Elevator scene → KaiButton → NPCInteractionScene remains functional. Kai's invitation still starts BubblePop; loss/retry leaves Day 1 and does not reveal lobby Kai.
- Winning: RecordWin leaves Day 1 with a pending follow-up; return loads NPCInteractionScene and its current post-win conversation auto-opens as before.
- Early Close/reopen preserves pending follow-up. Final Continue calls FinishFollowUp once, makes CurrentDay=2, clears the pending follow-up and loads LobbyScene. Repeated completion cannot advance to Day 3.
- Day 2 entry: Compa inactive, Kai active, panel initially closed; click/tap Kai opens the configured editable placeholder without minigame invitation or automatic scene transition. Change the Inspector line and confirm displayed text matches it.
- Re-enter lobby during the same session: Day 2 visibility and dialogue still work. Restarting Play Mode or a fresh browser session returns to Day 1; no PlayerPrefs or cloud save changes occur.
- Null/empty dialogue data and missing setup references produce useful diagnostics, not null-reference cascades. A fresh scene opened directly in the Editor initializes the session manager correctly.
- Regression: room source/proxy callbacks still use the same conversation; minigame mechanics/presentation and unrelated pause/RSVP/shared prefab assets are unchanged.
- Visual checks: speaker/body/Continue/Close readable and unclipped at 16:9 and wide-phone landscape layouts, no duplicate panel, no invisible raycast overlay blocking world taps while the dialogue is closed.
- Run automated Play Mode scene-transition/input checks if runtime tooling is available, otherwise explicitly mark these manual checks pending. Never claim physical touchscreen or WebGL browser validation from EditMode-only evidence. Build smoke test only if installed WebGL support/environment allows it.

---

# Kai Bilingual Dialogue and Artwork UI — Active Implementation Extension

# Project Overview
- **Game Title:** Compa HIV Wellness Companion (existing project).
- **High-Level Concept:** Present Kai's introduction, HIV disclosure, and train analogy as a guided bilingual conversation. After completing the existing train minigame, Kai agrees to attend the potluck and discusses cooking on Day 2.
- **Players:** Single player.
- **Inspiration / Reference Games:** Existing room/lobby dialogue flow and supplied UI_UX artwork; no external reference game supplied or required.
- **Tone / Art Direction:** Friendly, supportive, readable wellness narrative; retain Kai character/environment and use existing illustrated dialogue/button art.
- **Target Platform:** Current Android target, Unity 6000.3.19f1. Historical WebGL references do not change the current build target.
- **Screen Orientation / Resolution:** Preserve existing landscape composition and current 800×600 CanvasScaler reference. Test 4:3, 16:9, and wide-phone landscape; do not change global orientation/resolution settings.
- **Render Pipeline:** Existing URP PC_RPAsset, unchanged.

## Confirmed Decisions
- Single contextual reply button, not multiple-choice branching. USER lines become clickable replies.
- Split progression, viral load, and AIDS explanation into three short steps.
- Next-day noodles dialogue appears in BOTH Kai's room and the Day 2 lobby.
- Apply UI_UX artwork to the Kai room and shared lobby dialogue panel only.
- Retain the shared session-only `DialogueLanguage.InSpanish` selection from the main menu; empty Spanish fields fall back to English.
- Supplied text remains editable and is copied as provided, including Spanish wording/grammar. Do not silently proofread or medically rewrite it. Outer quotation marks and section headings are transcript formatting, not dialogue content.
- Obsolete `DialogueButton0` and `DialogueButton2` remain disabled and are not revived as branching options.

# Game Mechanics
## Core Gameplay Loop
Tap Kai → read introduction/disclosure → choose the supplied single replies → read three short train-explanation steps → explicitly start BubblePopMinigameScene → complete the existing minigame → return to Kai's two post-win lines → complete follow-up once and enter Day 2 lobby → speak to Kai about noodles in the lobby or revisit the room. Guided replies preserve a clear educational learning path (MDA); short steps reduce cognitive load without inventing alternatives or scoring.

### Conversation presentation sequence
The reply label represents the player's next utterance; clicking it advances the conversation. It is not a quiz and does not change correctness or game outcomes.
1. Kai intro body; action **Next / Siguiente**.
2. Kai About HIV body; action is USER **“Yeah… Imagine yourself on a train track.” / “Sí… Imagínate en una vía de tren.”**.
3. Kai **“A train track?” / “vía de tren?”** body; action is USER **“Yeah, the train is the HIV progression.” / “Sí, el tren es la progresión del VIH”.**
4. USER progression line is displayed as body; action is the viral-load sentence.
5. USER viral-load line is displayed as body; action is the cliff/AIDS sentence.
6. USER cliff/AIDS line is displayed as body; action **Start / Empezar**, which launches the existing train minigame only now.
7. Post-win: first Kai line → Next; second Kai line → **Return to lobby / Volver al vestíbulo**, completing the pending follow-up once.
8. Day 2: noodles line, **Close / Cerrar** only. No minigame launch, win consumption, or day increment in either location.

USER speaker label is **You / Tú**; Kai's name is unchanged. Displayed USER lines and reply labels are authored once per step or linked during scene authoring so translation edits cannot diverge accidentally. Action-label translations above are implementation UI labels, distinct from the user's supplied dialogue.

## Controls and Input Methods
Keep both configured input backends; existing UI uses InputSystemUIInputModule and button UnityEvents. Reuse event-driven Button callbacks and lobby world-NPC pointer routing. No polling, legacy OnMouseDown, input-package changes, or new gameplay controls. A click advances exactly one step; dialogue clicks must not activate background NPC/elevator/pause controls. Preserve the minigame's existing input.

# UI
Room and lobby retain their scene-local panels; modify in place rather than replacing whole canvases.

```text
Existing Kai room / lobby environment
+--------------------------------------------------+
| [Kai / You / Tú]                              [X]|
|                                                  |
| Current dialogue text                            |
| (wrapped, padded, readable in English/Spanish)    |
+--------------------------------------------------+
| [Single reply / Next / Start / Return / Close]    |
+--------------------------------------------------+
```
- Primary background candidate: `Assets/UI_UX/NPC dialogue box.png` (793×352, already Sprite).
- Primary reply/button candidate: `Assets/UI_UX/buttonwithoutext.png` (572×168, already Sprite), with TMP label overlaid, never translated words baked into a texture.
- `Assets/UI_UX/ArrowIcon.png` and `XIcon.png` can provide advance/close icons where they fit the existing panel.
- `Assets/UI_UX/Rectangle 30.png` (564×160, existing 100/48/100/48 border) is a safe sliced alternative for variable-height reply buttons if the primary unsliced art cannot fit without distortion.
- Visually inspect candidate PNGs before assigning them; dimensions alone do not establish artwork content or embedded text. Prefer white image tint and proportional placement. Do not change shared sprite borders/importers without impact checks and need.
- Long bilingual replies require multiline button labels, padding, and adequate height; retain comfortable mobile hit areas. Body and reply must not overlap. No global CanvasScaler redesign.
- Keep current LiberationSans SDF for new dialogue/labels: inspected glyph coverage includes all tested Spanish accents and punctuation. UI_UX Compafont SDF lacks these glyphs, so do NOT assign it alone and cause missing characters. A custom-font overhaul is outside scope.
- Lobby still has correct Compa/Kai speaker name. Restyle the shared panel consistently without replacing/translating Compa's unrelated dialogue.

# Key Asset & Context
## Verified current state
- `Assets/Scripts/DialogueTriggers.cs` currently stores NPC introduction in TMP text, hardcodes a two-line opening, and uses parallel English/Spanish daily/post-win arrays. Source/proxy routing uses `_conversationSource`; only the real source's data is read.
- Room source: `NPCTemplate/Canvas/PlayerButton`; action proxy: `NPCTemplate/Canvas/DialoguePannel/ContinueButton`. `_minigameId=BubblePopTrain`, `_minigameScene=BubblePopMinigameScene`, `_nextDayScene=LobbyScene`.
- Room panel `DialoguePannel` uses a blank sprite, DialogueBackground has no assigned sprite, and current Next uses built-in button art. Old choice buttons and ExitButton are inactive.
- `DialogueLanguage.Select(english, spanish)` already implements whitespace/empty Spanish fallback; selection resets only on session initialization.
- `LobbyDayController` routes the shared speaker/panel to always-active Compa/Kai sources, shows Kai on Day 2, and delegates Continue/Close to the selected source.
- `GameProgressManager` owns session day/win/pending follow-up. Preserve its API and single-increment behavior.
- Dependency inspection via AssetDatabase found DialogueTriggers scene dependents in LobbyScene and NPCInteractionScene. Direct scene dependency queries were also inspected. Recheck full dependencies/dependents before changes; dedicated dependency tooling is not currently available.
- Active room scene was clean at inspection. No Localization package was reported by registered-package inspection; the existing two-language helper is sufficient. Do not install Localization or Addressables for this task.

## Files to modify/create
1. `Assets/Scripts/DialogueTriggers.cs`: additive, opt-in structured sequence support, bilingual step/action labels, speaker and action-label UI references, and editable opening/post-win/daily sequences. Keep legacy fields and legacy runtime fallback for unconverted sources. Public PlayerClick/ContinueButton/ExitButton remain compatible. Expose a small presentation-refresh event/API only if the lobby router needs it.
2. Optional new `Assets/Scripts/DialogueStep.cs`: serializable bilingual step data if a separate file is clearer than a nested class. Each entry has speaker identity, English/Spanish body, and English/Spanish advance/reply label. Terminal outcomes are selected by conversation type, NOT arbitrary serialized scene names on each line.
3. New `Assets/Editor/DialogueTriggersEditor.cs`: focused Inspector that shows a proxy's shared-source reference prominently rather than editable-but-ignored dialogue fields; structured sources show Opening, Post-Win, and Day entries with adjacent English/Spanish fields. Retain access to legacy data for sources not converted. Follow existing editor conventions after inspection; don't modify unrelated inspectors.
4. `Assets/Scenes/NPCInteractionScene.unity`: populate Kai sequences and bilingual speaker/action bindings on PlayerButton; style existing scene-local panel/action, preserve source/proxy references and disabled obsolete choices. No new multiple-choice UI.
5. `Assets/Scenes/LobbyScene.unity`: populate Kai Day 2 bilingual noodles sequence, restyle shared panel, and bind speaker/action presentation while preserving Compa legacy guidance and modal gating.
6. `Assets/Scripts/LobbyDayController.cs`: only if needed, prevent the router from overwriting step speaker/action presentation and keep selected-source lifecycle correct. No progression logic changes.
7. UI_UX PNGs are assigned by reference; no original image redraw or deletion. Import changes are conditional and subject to impact review. Shared pause/RSVP/Compa-button prefabs are out of scope.
8. `DialogueLanguage.cs`, `DialogueLocalizedText.cs`: retain existing behavior. If a step-controlled action label has DialogueLocalizedText, avoid competing text writers by using one owner, not two. Prefer removing/disabling the label-localizer only on the step-controlled label, with source-owned bilingual labels replacing it.

## Exact Dialogue to Populate
### English
- Intro: Hello, I’m Kai, a resident in this building. I like creating things and hate loud noises. Maybe we can get along?
- About HIV: I haven’t told anyone about it… Not that there’s anything to tell, but I’m still getting used to living with HIV…However, I won’t let it bring me down. Could we learn more about it together?
- USER reply: Yeah… Imagine yourself on a train track.
- Kai question: A train track?
- USER explanation 1: Yeah, the train is the HIV progression.
- USER explanation 2: The speed corresponds to the Viral Load.
- USER explanation 3: The cliff means AIDS.
- Post-win 1: I feel a bit more confident to approach the others. Thank you.
- Post-win 2: You know what, I will go to the Potluck! You should invite Elena; she’s pretty social – I’m sure she’ll liven the party up more than me…
- Day 2 room AND lobby: Since I’ve been invited to the potluck…I have to let you know that I'm not that great at cooking; do you think noodles will suffice?

### Spanish
- Intro: Hola, soy Kai, Llevo un tiempo viviendo aquí. Nunca te ha visto. Me gusta crear cosas y detesto los ruidos fuertes. ¿Quizás podamos llevarnos bien?
- About HIV: No se lo he contado a nadie… No es que haya mucho que contar, pero todavía me estoy acostumbrando a vivir con el VIH… Aun así, no voy a dejar que esto me hunda. ¿Podríamos aprender más juntos?
- USER reply: Sí… Imagínate en una vía de tren.
- Kai question: vía de tren?
- USER explanation 1: Sí, el tren es la progresión del VIH.
- USER explanation 2: La velocidad corresponde a la carga viral.
- USER explanation 3: El precipicio representa el sida.
- Post-win 1: Me siento un poco más seguro para abrir a los demás. Gracias
- Post-win 2: ¿Sabes qué…? ¡Iré a la comida compartida! Deberías invitar a Elena; es bastante sociable... Seguro que ella animará la fiesta más que yo…
- Day 2 room AND lobby: Como me invitastes a la comida compartida… debo decirte que no se como cocinar; ¿crees que con unos fideos estaría bien?

Periods in the three Spanish explanation steps normalize transcript quotation separators to sentence endings; preserve the actual words. Do not add new medical claims or alternative player replies.

# Implementation Steps
1. **Recheck branch, data, and impact.** Read current source and full room/lobby configuration, verify clean/unsaved scene state, inspect source/proxy bindings, action label-localizers, art appearance, actual canvas bounds and modal input wiring. Inspect all candidate art dependents and any new/modified file before writing. Record current English/Spanish data and scene values so migration cannot lose unrelated dialogue. **Dependencies:** Approval of this revision.
2. **Add bilingual sequence authoring without breaking legacy sources.** Implement structured step lists as an opt-in extension in DialogueTriggers; keep old serialized arrays/names intact. When opted in, Opening, Post-Win, and matching daily sequence drive speaker/body/action text using DialogueLanguage.Select per field. No sequence length is fixed at two. Guard empty/null steps and missing optional presentation references. Preserve source/proxy signatures and type-specific completion: opening launches the existing minigame; pending follow-up advances once; daily closes only. Preserve existing repeat greeting on reopening using a deliberate structured replay policy: first opening uses the supplied intro, later openings may substitute the existing bilingual repeat greeting for that intro while keeping the rest of the new sequence intact. **Files:** DialogueTriggers.cs, optional DialogueStep.cs. **Dependencies:** Step 1.
3. **Make the Inspector unambiguous.** Add focused source/proxy presentation and paired English/Spanish fields. Show opening/post-win/day entries and clearly identify the authoritative conversation source. Use an explicit opt-in/migration workflow, not OnValidate rewriting scene content automatically. Existing legacy sources remain editable and compatible. **Files:** DialogueTriggersEditor.cs. **Dependencies:** Step 2.
4. **Populate Kai room data and UI bindings.** Enable structured mode only on the room's real source, populate exact text/step order and Day 2 data above, bind NPCName and Continue TMP label. Keep source/proxy relationships, disabled old choices, minigame ID/destination, and LobbyScene follow-up destination. Ensure action label has one controlling script. **File:** NPCInteractionScene.unity. **Dependencies:** Steps 2–3.
5. **Populate Kai lobby daily data.** Convert only Kai lobby source to the new Day 2 sequence; keep Compa's existing Day 1 guidance through legacy fallback. Bind shared body/speaker/action so the router displays each source correctly and defaults don't leak from a previous conversation. Make only necessary router presentation changes. Do not change day scheduling. **Files:** LobbyScene.unity; LobbyDayController.cs if needed. **Dependencies:** Steps 2–4.
6. **Apply existing artwork in place.** Visually inspect and assign NPC dialogue box/button/icon sprites to room and lobby panels. Keep non-distorted borders/aspect ratios, adequate bilingual padding and multiline reply height. Use existing sliced Rectangle 30 when the primary button art cannot safely scale; don't blindly add borders to shared artwork. Retain glyph-complete LiberationSans font. Keep relevant close input and all background/modal interactions working. **Files:** NPCInteractionScene.unity, LobbyScene.unity; sprite import settings only if unavoidable. **Dependencies:** Steps 1, 4–5.
7. **Verify and hand off.** Perform the tests below, save only intended scenes/assets, clean up temporary test scripts/screenshots, and provide the exact source paths/Inspector lists for future dialogue edits. Report any runtime/device/build checks not performed. **Dependencies:** Steps 4–6.

# Verification & Testing
- MainMenu → English/Spanish selection → actual room route: compare supplied intro, disclosure, replies, speaker labels and every explanation step in both languages. Check Spanish punctuation/accents visually, not just string equality.
- Every contextual action advances one step. The player's track reply leads to Kai's question; three explanation steps occur in order. No obsolete choices become active and no quiz/branch logic is invented.
- Start does not appear/launch early; final Start loads BubblePopMinigameScene without recording a win or incrementing the day. Minigame input, visuals, difficulty, loss/retry and existing return path remain unchanged.
- Win/return opens the two supplied post-win lines. Closing early retains pending follow-up. Final Return advances Day 1 to Day 2 exactly once and loads LobbyScene. Missing destination does not consume progress.
- Day 2 lobby Kai and Day 2 room Kai both show the noodles line in the selected language; last action closes only. No repeated minigame, follow-up, or day increment.
- Legacy Compa Day 1 lobby text/speaker/close remains correct and unchanged. Room/lobby modal gating, world-click targets, elevator route and pause/settings/RSVP remain functional.
- Empty Spanish body/action/speaker entries fall back independently to English. Add a new bilingual opening/post-win/daily step through Inspector and verify it plays without code changes. Reorder steps and confirm terminal behavior applies only at sequence completion.
- Proxy Inspector clearly points to source and does not invite entering ignored translations. No old serialized English/Spanish fields/data are destroyed.
- Visual checks in room and lobby at 4:3, 16:9 and wide landscape: supplied artwork is visible, not distorted/tinted incorrectly; longest Spanish disclosure and longest reply are readable and not clipped; reply and dialogue body never overlap; action/close tap targets are usable.
- Fonts contain accents/inverted punctuation/ellipsis/dashes and no tofu boxes appear. Do not use the current UI_UX Compafont static asset alone, since inspected coverage is missing those glyphs.
- Console and compile checks; no null references, missing callbacks on active buttons, duplicate text writers, or unintentional scene/prefab changes.
- Actual scene-transition tests are required to claim end-to-end success; isolated synthetic dialogue tests alone are insufficient. Physical Android touch/build verification remains pending unless device/build tooling is available. No package installation or target switch merely to test.

---

# Five-Resident Campaign — Active Implementation Plan

# Project Overview
- **Game Title:** Compa HIV Wellness Companion.
- **High-Level Concept:** Meet five neighbors over five days, complete their educational or supportive activities, and invite each to a community potluck. Residents' names and supplied food illustrations appear on RSVP as activities are won; completing each final reward moves the story forward, with optional room revisits afterward.
- **Players:** Single player; session-only progression and language selection, no new save/backend system.
- **Inspiration / Reference Games:** Existing Kai room and MinigameThree presentation/interactions. Supplied transcripts are authoritative; no external reference game.
- **Tone / Art Direction:** Existing illustrated NPC sprites in 3D apartment environments; use supplied room, UI_UX and food art rather than generated placeholders.
- **Target Platform:** Current Android target, Unity 6000.3.19f1. No build-target switch.
- **Screen Orientation / Resolution:** Preserve existing landscape settings and CanvasScaler conventions; validate 4:3, 16:9 and wide-phone landscape. Preserve the latest room/lobby layout, not the obsolete central bubble/X design earlier in this document.
- **Render Pipeline:** Existing URP PC_RPAsset, unchanged.

## Confirmed User Decisions
1. Elena unlocks Day 2; Jamii Day 3; Adelina Day 4; Paco Day 5. Their activity is available on its scheduled day. Completed residents remain visitable afterward for Potluck dialogue. Future residents stay inaccessible.
2. Minigame 4: all three supportive choices are valid and converge on the supplied practice conversation. No wrong-answer judgment or invented failure branch.
3. Minigame 5: follow the supplied Paco → Compa → Paco script with single replies and panel switches; do not invent multiple-choice questions.
4. Translate missing Paco minigame text and new UI/explanation text ONLY. Preserve supplied Spanish, including Elena's unfinished invitation wording and Paco's harsher final response. Do not silently harmonize or proofread those lines.
5. Preserve Jamii's existing minigame conversation and closing flow. Integrate day advancement on departure from the completed minigame; do not repeat its closing dialogue in a new room reward.
6. Make NO Elena gameplay changes. Only add the necessary completion notification/bridge when the existing game ends, plus completion explanation/return UI. No changes to timer duration, volume behavior, hand timing, audio levels, controls, failure criteria or difficulty.
7. Add the five supplied educational completion explanations, with Spanish translations and source links, to all five minigames.
8. Use the existing NPC room model/art for Elena, Adelina and Paco, and Jamii's dedicated room model for Jamii. No new character rig, movement controller or generated art.
9. After completion, remain in the existing PotluckParkScene. Disable its automatic transition to the nonexistent PotluckEndScene; do not create an unrequested ending.
10. Exactly five required residents unlock the park: Kai, Elena, Jamii, Adelina and Paco. Preserve Compa's existing extra RSVP entry separately; it is NOT a sixth win requirement.
11. Latest presentation: NPC text only in the upper-right bubble, player replies in lower-right buttons, no bubble X. Minigame 4 temporarily shows its three supplied choices together; Minigame 5 uses a single reply plus the required Compa/return navigation. Do not retrofit Jamii's existing question layout unnecessarily.

# Game Mechanics
## Core Gameplay Loop
Main menu language → apartment lobby/elevator → scheduled resident's room → intro/About HIV → activity → educational completion explanation → final reward/return → next day → optional revisit of completed rooms → all five RSVP wins plus no unfinished reward → join the park.

### Canonical schedule and identity
| Resident | Activity day | Stable win ID | Room scene | Activity scene | Food art |
|---|---:|---|---|---|---|
| Kai | 1 | `BubblePopTrain` (preserve) | `NPCInteractionScene` (preserve) | `BubblePopMinigameScene` | `Kai_Noodles.png` |
| Elena | 2 | `RecordPlayer` (new) | `ElenaRoom` | `MinigameTwo` (existing exact casing) | `Elena_CaramelFlan.png` |
| Jamii | 3 | `JamiiInvited` (preserve) | `JamiiRoom` | `MiniGameThree` (preserve) | `Jamii_BariisIskukaris.png` |
| Adelina | 4 | `AdelinaInvited` (new) | `AdelinaRoom` | `MiniGameFour` (new) | `Adelina_Pozole.png` |
| Paco | 5 | `PacoInvited` (new) | `PacoRoom` | `MiniGameFive` (new) | `Paco_Arepas.png` |

Food names: Noodles / Fideos; Caramel Flan / Flan de caramelo; Bariis iskukaris; Pozole; Arepas. All food images are under `Assets/Art Assets/Food/`. Room and activity paths are under `Assets/Scenes/`.

### Completion invariants
- `RecordWin(id)` is idempotent: add one win and one pending follow-up; notify RSVP without changing day.
- `FinishFollowUp(id)` is idempotent: consume exactly that pending reward, advance exactly one day, and notify listeners. Validate scheduled activity identity/day so arbitrary or repeated callbacks cannot skip the campaign.
- Completion is won AND its final reward/departure finished. Required set is nonempty and exactly the five IDs above; unknown/empty IDs cannot accidentally unlock the park.
- RSVP names and food images appear on the win event, as requested. Park entry additionally waits for all final rewards to finish (Day 6 after Paco), so opening RSVP during the final pending reward cannot skip it.
- Kai/Elena/Adelina/Paco return to their room reward before final return to LobbyScene advances the day. Jamii keeps its existing closing conversation inside MiniGameThree; after its info panel, Return advances once and loads LobbyScene. No extra Jamii room reward.
- Future-room and activity access are enforced both on navigation controls and on scene entry. Invalid direct scene loads return safely to the lobby, not to a partly initialized encounter. A completed room exposes only revisit dialogue; no repeat win or replay advancement.
- Day 1 lobby: Compa. Day 2: Kai. Day 3 onward: no world NPCs. Do not remove Kai's RSVP name/food, UI icons, or the NPCs inside their rooms.
- Potluck text is OPTIONAL post-day room dialogue, NOT a mandatory reward and NOT automatically played before every day advance. Kai's existing noodles dialogue remains his revisit content; permit later-day room revisits instead of matching only Day 2.

### Minigames 4/5 approach
Use a NEW, data-driven dialogue-minigame controller for the new scenes, borrowing MinigameThree's presentation and staged navigation without altering its established question logic. Store bilingual conversation segments and choice data in explicit assets. Adelina uses linear conversation → three equally valid choices → common practice continuation. Paco uses NPC segment → Compa segment → return-to-Paco segment → completion. Player utterances are button labels, not NPC bubble text.

Alternative considered: generalize DialogueRunnerMiniGame3 into a universal runner. This shares more code but risks the user's established Jamii game and still needs exceptions for all-valid choices and Paco's lack of a quiz. A separate runner isolates those risks while keeping UI, typing/advance behavior and source patterns consistent. Do not implement an unnecessary arbitrary-node graph engine.

## Controls and Input Methods
Retain Both configured input backends and active InputSystemUIInputModule. Reuse Button UnityEvents and event-driven pointer interactions. Minigame 2 dial press/release and existing hand/audio logic are unchanged. Existing train controls are unchanged. New dialogue buttons advance one step once; typing behavior may finish the displayed NPC line on first tap, then advance on the next, consistent with MiniGameThree. UI/modals block background NPC navigation. Disabled future room buttons have explanatory localized status, not dead clicks.

# UI
## Room and activity presentation
```text
+---------------------------------------------------------+
| Back                                         Pause      |
|                         [NPC name + NPC speech bubble]  |
|                                                         |
| [Resident sprite / supplied room environment]            |
|                                                         |
|                            [Single player reply / Start] |
| Existing Compa shortcut / RSVP shortcut                  |
+---------------------------------------------------------+
```
- No close-X on dialogue bubbles. Existing Back/Pause/RSVP controls retain their function.
- New minigames use the same illustrated bubble/button assets, glyph-complete fonts, padding, and visual scale as the latest Kai presentation. Do not cover the resident with a central oversized panel.
- At Adelina's choice point, show the three supplied replies in a clearly spaced lower-right stack/panel; all continue to the same practice sequence. Hide it after selection. Long Spanish replies must wrap without overlap or shrinking to unreadable size.
- Paco switches between his room panel and the Compa conversation panel within MiniGameFive, with localized Speak to Compa / Return to Paco actions. No unrelated PlayerRoom scene detour or invented quiz.
- Completion panel: localized activity title, supplied explanation, optional reliable-source link, and one continue/return control. Do not add a second win callback to the explanation panel.

## Elevator and RSVP
```text
Elevator room selector: Kai | Elena | Jamii | Adelina | Paco
future: locked + day label; active-day: visit; completed: revisit

RSVP: unlocked NPC name + matching illustrated food (+ localized food name if space allows)
Kai       Noodles
Elena     Caramel Flan
Jamii     Bariis iskukaris
Adelina   Pozole
Paco      Arepas
Compa: preserve existing extra entry, outside required activity set
[Join the potluck] only after all five rewards are finished
```
Use the existing table/RSVP animation and artwork. Fix mismatched row/ID arrays rather than add a competing second RSVP UI. Refresh already-open RSVP panels on progress changes, and on reopen/scene entry. Preserve language choice across navigation. Before a resident win, keep its name/food unrevealed; use the existing muted-food treatment if it is intentionally part of the design, but do not present that resident as invited.

# Key Asset & Context
## Actual inspected state and integration gaps
- `GameProgressManager.cs`: session singleton creates itself before scene load; CurrentDay starts at 1; HashSets store wins and pending follow-ups. No persistence; retain this model.
- `DialogueTriggers.cs`: paired structured sequences and source/proxy routing already exist, but normal opening selection is hardcoded to Day 1 and daily text matches exact day only. Extend it for scheduled resident days and later completed-room revisit sequences, preserving old serialized data and Kai behavior.
- `DialogueTriggers.RenderStep()` now keeps the last NPC line in the bubble during player steps. Preserve this correction.
- `LobbyDayController.ApplyDay()` currently uses `day >= 2` for Kai. Change to `day == 2`, leaving Day 3+ empty.
- `HandScript.cs` is the existing MinigameTwo gameplay. EndGame currently only stops its gameplay/prompt; it records no win and has no return flow. Add a completion event/bridge only after the existing EndGame actions. Do not fix unrelated behavior such as duplicate volume-increase paths during this task.
- `DialogueRunnerMiniGame3.cs` already records `JamiiInvited`, has opening/question/return/closing stages and an animated info panel. ReturnToMap currently loads its serialized destination without finishing the follow-up. Necessary minimal integration: invoke scheduled completion once on leaving a won game, return LobbyScene, and bind translated existing dialogue/question labels/info content. Preserve game choices/correctness, styling, animation and scene hierarchy unless a missing localization binding requires a targeted change.
- `RsvpScript.cs` reveals rows from wins only on activation; it lacks a progress subscription. `RsvpUI 1.prefab` has Kai/Elena/Jamii/Adelina/Paco/Compa rows but only one configured win ID. `RsvpUI.prefab` still has an older Compa/Devin/Elena/Kai/Jamii/Agnes roster and no useful row win mapping. Correct the campaign roster/bindings while preserving the intended table controls/animations and Compa's separate row.
- `PotluckJoinButton` and park `PotluckManager` currently require only BubblePopTrain and JamiiInvited. They must require all five finished residents; AllWon must reject invalid/empty lists rather than return true vacuously.
- PotluckParkScene currently auto-loads `PotluckEndScene`, but that scene is absent. User chose to remain in the existing park: disable the auto-ending in the scene and keep its entry guard.
- Elevator already has Elena/Jamii/Adelina/Paco controls. Jamii currently routes directly to MiniGameThree; route it through the new room. Apply day/revisit guards to all five room controls.
- MinigameTwo is NOT in the current enabled build-scene list; register it and all six new scenes. Preserve other build-list entries.
- Existing room model: `Assets/Art Assets/3DModels/NPCRoomPrototype.fbx`. Jamii model: `Assets/Art Assets/3DModels/New Jamii's room.fbx`. Record-player model exists at `Assets/Art Assets/3DModels/RecordPlayer/record player.fbx` and stays in its existing game.
- Character art already imported as single sprites: `SpriteSheets/Elena_2.png`, `Elena_3.png`, `JAMII.png`, `Adelina.png`, `Paco.png` under Art Assets. These are NOT confirmed animation sheets; do not slice them just because the folder is called SpriteSheets. Inspect images visually and select the appropriate Elena variant.
- All five supplied food images exist. Reuse them; importer changes only if required and checked for impact.
- Shared current UI art: `Assets/UI_UX/NPC dialogue box.png`, `buttonwithoutext.png`, applicable existing navigation icons and panel art. Compafont static coverage was previously insufficient for Spanish accents; preserve LiberationSans SDF or a verified fallback configuration. No Localization/Addressables package migration.
- Dependency discovery used AssetDatabase for inspected scenes/prefabs, including MinigameTwo, Elevator, both RSVP prefabs, park and the existing shared scripts. Re-run dependency/dependent analysis before each edited asset; opening scenes for authoring is implementation work, not performed during this plan inspection.
- Directly fetched source pages did not yield consistently reliable reference content (some failed TLS and some outputs were summaries rather than the requested article). Do not claim independent medical verification from these fetches. Preserve the user's supplied educational wording and URLs; verify accessible source content during implementation if changing medical wording, otherwise make no new claims.

## Proposed files and responsibilities
### Existing files to modify, narrowly
- `Assets/Scripts/GameProgressManager.cs`: constants for five stable IDs, progress event, scheduled/idempotent completion checks, completed-resident/all-completed helpers. Preserve existing API for callers.
- `Assets/Scripts/DialogueTriggers.cs`: configured activity day, completed-room revisit data and eligibility handling. Existing paired sequence authoring remains intact.
- `Assets/Editor/DialogueTriggersEditor.cs`: expose schedule/revisit fields clearly on sources; proxies still point to the source rather than editable ignored fields.
- `Assets/Scripts/LobbyDayController.cs`: Kai only Day 2.
- `Assets/Scripts/HandScript.cs`: minimal event at existing EndGame only; no gameplay/property adjustments.
- `Assets/Scripts/DialogueRunnerMiniGame3.cs`: minimal win-departure/return integration and any strictly required bilingual label/education binding. Do not generalize or redesign it.
- `Assets/Scripts/RsvpScript.cs`: reliable five-row mapping, progress subscriptions/lifecycle, null/index validation, localized optional food labels. Preserve public refresh methods if used by existing UI.
- `Assets/Scripts/PotluckJoinButton.cs`, `PotluckManager.cs`: all-five completed gating and consistent readiness refresh; avoid duplicate shake coroutines. Park auto-ending remains off.
- `Assets/Scripts/ElevatorUIScript.cs`: preserve generic ChangeScene if used elsewhere; use a new explicit room-navigation component for gated resident controls instead of weakening generic global navigation.
- `Assets/Scenes/NPCInteractionScene.unity`: connect Kai schedule/revisit definition without repeating existing dialogue/UI work.
- `Assets/Scenes/LobbyScene.unity`, `Elevator.unity`, `MinigameTwo.unity`, `MiniGameThree.unity`, `RSVP.unity`, `PotluckParkScene.unity`: only specified progression, localized content, room routes, RSVP and explanation integration.
- `Assets/Prefabs/RsvpUI.prefab`, `RsvpUI 1.prefab`: correct mappings/art/readiness in both variants and inspect scene overrides so actual visible instances also update. Shared pause/settings prefabs are not redesigned.
- EditorBuildSettings/build-profile scene list: add exact scene paths, without changing platform or unrelated settings.

### New assets/scripts
- `Assets/Scenes/ElenaRoom.unity`, `JamiiRoom.unity`, `AdelinaRoom.unity`, `PacoRoom.unity`: scene-local instances of existing room art, correct NPC sprite and existing paired dialogue presentation.
- `Assets/Scenes/MiniGameFour.unity`, `MiniGameFive.unity`: existing-art conversation activities, no new generated placeholders.
- `Assets/Scripts/ResidentDefinition.cs` and `Assets/Residents/{Kai,Elena,Jamii,Adelina,Paco}.asset`: shared resident metadata (stable ID, day, room/game paths, name/food localization, existing art references). Assign definitions explicitly to room/navigation/RSVP objects; do not rely on scene name guessing, Resources scans or arbitrary discovery at runtime.
- `Assets/Scripts/ResidentRoomAccess.cs`: explicit current-day/completed-revisit scene entry gate and room-button eligibility; missing configuration produces diagnostics and safe fallback.
- `Assets/Scripts/DialogueMinigameController.cs` and `Assets/Dialogue/{AdelinaMinigame,PacoMinigame}.asset`: staged bilingual scripted conversations and one convergent Adelina choice group. Use an appropriate serializable data asset type, not hardcoded translated text in runtime logic.
- `Assets/Scripts/RecordPlayerCompletionBridge.cs`: subscribe to the existing game-ending event; record Elena win once, show educational completion UI, return to ElenaRoom for reward. No record-player rule changes.
- `Assets/Scripts/MinigameExplanationPanel.cs` and `Assets/Dialogue/MinigameExplanations.asset`: shared bilingual explanation/title/source data and presenter. Bind to existing panels where available; create only missing scene-local panels with supplied artwork.
- Optional focused Editor utility for explicit population/configuration if needed; not an automatic OnValidate migration. Temporary test scripts/screenshots removed afterward.

# Dialogue Content and Localization
Populate the user's supplied English/Spanish strings exactly except transcript formatting (headings/outer quotes), and translate only missing content below. Maintain paired Inspector fields/assets so later dialogue edits require no code changes.

## Room data mapping
- **Elena opening:** Intro → About HIV → Mini-Game invitation → Start. **Mandatory reward:** After Mini-game. **Optional revisit:** Potluck.
- **Jamii opening:** Intro → About HIV → Start. Its existing minigame opening delivers the activity prompt, avoiding an extra copy where practical. Existing minigame closing remains the reward. **Optional revisit:** Potluck.
- **Adelina opening:** Intro → About HIV → Start. Her loneliness prompt is already inside the full minigame conversation, so do not duplicate it unnecessarily in the room. **Mandatory room reward:** After Mini-game. **Optional revisit:** Potluck.
- **Paco opening:** Intro → About HIV → Start. The activity opens with his request to speak to Compa. **Mandatory room reward:** After Mini-game, using each language's supplied final response. Do not also replay that exact terminal response in the activity. **Optional revisit:** Potluck.
- **Kai:** preserve existing opening/reward/reply data and treat noodles as optional revisit content after his completed day; enable later revisits.

## Exact room strings (EN / ES)
### Elena
- Intro EN: Hi! You must be the new resident, GRAHHH. I’m Elena. Yeah, I’m just working out; I’m a famous bodybuilder. Kai told you about me? He’s kinda quiet but a nice kid.
- Intro ES: ¡Hola! ¿Debes ser tú el nuevo residente? GRAHHH. Soy Elena. Sí, estoy entrenando; soy una fisiculturista famosa. ¿Kai te ha hablado de mí? Es un chico algo callado, pero si le hablas más, es un poco chistoso.
- HIV EN: I don’t mind telling others I have HIV. It doesn’t bother me, and I don’t let it stop me from living the coolest life ever.
- HIV ES: No me importa contarles a los demás que tengo el VIH. No me molesta, y no dejo que eso me impida llevar una vida increíble..
- Invitation EN: I wanna listen to some music while I work out. Can you make sure it doesn’t get too loud? I know Compa loves this song, so keep an eye on that volume knob. We don’t wanna disturb the neighbors!
- Invitation ES: Quiero escuchar música durante mi entrenamiento. ¿Me ayudas con cuándo se hace recio? Es que sé que a Compa le encanta esta canción, pero el nunca sabe . No le quiero molestar a los vecinos.
- Reward EN: Thanks! The music is still playing, but it isn’t reaching next door. Wait - I would love to go to the potluck. I guess I’ve been too busy to see the community board.
- Reward ES: Muchísimas gracias por ayudar con la música. Qué bien que los vecinos no lo podían escuchar tan recio. Espera... ¡me encantaría ir a la comida compartida! Supongo que he estado demasiado ocupado como para fijarme en el tablón de anuncios de la comunidad
- Revisit EN: I decided to cheat on my diet for the potluck - I’m bringing Caramel Flan. Pretty naughty of me, but that’s what the N in Elena stands for.
- Revisit ES: Decidí no estar a dieta durante la fiesta. Voy a llevar flan de caramelo. ¡Qué atrevida soy! Pero bueno, supongo que eso es lo que significa la A en Elena.

### Jamii
- Intro EN: Hey there, I’m Jamii. I’m your neighbor and a chef. If you smell something good down the hall, that’s probably me. If you smell something burning…please knock first.
- Intro ES: Hola, soy Jamii. Soy tu vecino y un chef. Si hueles algo rico por el pasillo, probablemente sea yo. Si hueles algo quemado… por favor, toca la puerta antes de entrar.
- HIV EN: Someone in my family is living with HIV. I’m here for them, but some of our relatives have the wrong ideas about it. I try to help clear things up without every conversation becoming an argument.
- HIV ES: Alguien en mi familia vive con el VIH. Siempre voy a estar ahí para esa persona, pero algunos de nuestros parientes tienen ideas equivocadas al respecto. Intento aclarar las cosas sin que cada conversación se convierta en una discusión.
- Activity prompt EN: One of my relatives keeps using HIV and AIDS like they mean the same thing. I know there’s a difference, but I’m not sure how to explain it. Do you know?
- Activity prompt ES: Uno de mis familiares sigue usando los términos VIH y sida como si significaran lo mismo. Sé que hay una diferencia, pero no tengo claro cómo explicarla. ¿Tú lo sabes?
- Existing reward EN: That makes more sense. Thanks for looking into it! Next time it comes up, I’ll have a clearer way to explain it.
- Reward ES: Eso tiene más sentido. ¡Gracias por revisarlo! La próxima vez que surja el tema, sabré explicarlo con más claridad.
- Revisit EN: I’m bringing bariis iskukaris to the potluck. I was going to make a small batch, but that never really worked out for me.
- Revisit ES: Voy a llevar bariis iskukaris a la funcion. Iba a preparar una cantidad pequeña, pero eso nunca me ha funcionado muy bien
Keep existing MiniGameThree additional Compa explanations/question responses, translating missing Spanish without changing the English game logic. The linked Google document is reference only; do not replace the actual inspected scene/script from a fetched summary.

### Adelina / Abue Lili
- Intro EN: Hello, sweetheart. I’m Adelina, but you can call me Abue Lili. I live just down the hall. Come knock if you ever need a little company. I could use some myself.
- Intro ES: Hola, cariño. Soy Adelina, pero puedes llamarme Abue Lili. Vivo aquí cerquita, por el pasillo. Ven a tocarme la puerta cuando necesites un poquito de compañía. La verdad, yo también necesito un poco.
- HIV EN: I think my grandson may have been born with HIV, but I don’t understand very much about it. Sometimes I want to ask my daughter questions, then I worry I’ll say the wrong thing. I just want her to know she can talk to me.
- HIV ES: Creo que mi nieto nació con VIH, pero la verdad no entiendo mucho sobre el tema. A veces quiero hacerle preguntas a mi hija, pero luego me preocupa decir algo incorrecto. Solo quiero que sepa que puede hablar conmigo.
- Reward EN: Thank you for listening, sweetheart. I still have questions, but I feel a little more ready to talk with my daughter. Maybe I’ll start by asking how she’s doing. It’s been a while since we’ve had a quiet moment together.
- Reward ES: Gracias por escucharme, cariño. Todavía tengo algunas preguntas, pero ahora me siento un poquito más preparada para hablar con mi hija. Quizás podría empezar preguntándole cómo está. Ya hace tiempo que no tenemos un momento tranquilo para platicar.
- Revisit EN: I’ll bring my pozole. My grandkids always ask me to make it when they visit. It’ll be nice to have a few more people to cook for again.
- Revisit ES: Yo voy a llevar mi pozole. Mis nietos siempre me piden que lo prepare cuando vienen de visita. Me dará mucho gusto volver a cocinar para unas cuantas personas más.

### Paco
- Intro EN: Oh… Hey... You must be Compa’s new roommate. Yeah, I’m Paco -  you probably know about me already. Wait, he hasn’t said anything about me? Odd.
- Intro ES: Ah… Oye… Debes ser el nuevo compañero de Compa. Sí, soy Paco; probablemente ya sepas de mí. Espera, ¿no te ha dicho nada sobre mí? Qué raro…
- HIV EN: The girl I’m dating, she says she doesn’t mind that I’m a bird. I really appreciate that; she told me she has something to tell me and that I shouldn’t tell anyone else. Whatever it is, I’ll still like her.
- HIV ES: La chica a la que estoy viendo dice que no le importa que soy un pájaro. Eso lo valoro mucho; me dijo que tiene algo que contarme y no debo decírselo a nadie más. Sea lo que sea, ella me seguirá gustando.
- Reward EN: Definitely. I have an idea, I’ll make it up to Compa and bring arepas to the potluck!
- Reward ES (preserve despite tonal difference): ¿Es broma? ¿Todo esto es porque me comí las arepas que le sobraron? Está bien. Me llevaré arepas a la comida compartida, para que ya se calle.
- Revisit EN: Don’t blame me if my Arepas are undercooked… I have a date to worry about. I’m hoping she’s the one.
- Revisit ES: No me culpes si mis arepas quedan crudas… tengo una cita de la que preocuparme. Espero que ella sea la indicada.

## Minigame 4: exact paired conversation
Player lines below are replies/buttons. Abue Lili lines are NPC bubble text. Preserve order; consecutive NPC lines use Next. At the choice group, all three choices join the same continuation.
1. Player EN: Hi, Abue Lili. How have you been? / ES: Hola, Abue Lili. ¿Cómo has estado?
2. Lili EN: Oh, keeping busy, sweetheart. Though there’s only so much cleaning you can do before you have to admit the apartment is clean. / ES: Ay, aquí, manteniéndome ocupada, cariño. Aunque llega un momento en que ya no hay mucho que limpiar y tienes que aceptar que el departamento ya está limpio.
3. Player EN: Would you like some company? / ES: ¿Te gustaría tener un poco de compañía?
4. Lili EN: I’d like that. / ES: Me encantaría.
5. Lili EN: Can I tell you something? I’ve been feeling lonely lately. My daughter and I haven’t been talking much. / ES: ¿Te puedo contar algo? Últimamente me he sentido un poco sola. Mi hija y yo casi no hemos hablado.
6. Player EN: Is there anything that happened between you two? / ES: ¿Pasó algo entre ustedes?
7. Lili EN: The last time she visited, she tried to talk to me about my grandson’s HIV. I didn’t understand much, and I started asking question after question. / ES: La última vez que vino a visitarme, intentó hablar conmigo sobre el VIH de mi nieto. No entendía mucho del tema y empecé a hacerle una pregunta tras otra.
8. Lili EN: She got quiet. Before she left, she said, ‘Mom, I just need you to listen.’ I keep thinking about that. / ES: Se quedó callada. Antes de irse, me dijo: ‘Mamá, solo necesito que me escuches’. No he dejado de pensar en eso.
9. Player EN: Have you talked to her about it since? / ES: ¿Has vuelto a hablar con ella sobre eso?
10. Lili EN: No. I pick up the phone, then worry I’ll upset her again. So I tell myself I’ll call tomorrow. There’s been a lot of tomorrows. / ES: No. Tomo el teléfono, pero luego me preocupa volver a hacerla sentir mal. Así que me digo que la llamaré mañana. Ya han pasado muchos mañanas.
11. Choices EN/ES:
    - You could start by telling her you miss her. / Podrías empezar diciéndole que la extrañas.
    - Maybe tell her you’re ready to listen. / Quizás podrías decirle que estás lista para escucharla.
    - Would you like to practice what you’d say? / ¿Te gustaría practicar lo que le dirías?
12. Lili EN: Maybe…‘Mija, I’m sorry I didn’t listen. I miss you. How have you been?’ / ES: Quizás… ‘Mija, perdóname por no haberte escuchado. Te extraño. ¿Cómo has estado?’
13. Player EN: How does that feel? / ES: ¿Cómo te sientes al decirlo?
14. Lili EN: Like something I can actually say. I think I’ve been waiting until I know all the answers. / ES: Como algo que de verdad podría decir. Creo que he estado esperando hasta saber todas las respuestas.
15. Lili EN: Thank you for sitting with me, sweetheart. I think I’ll give her a call. / ES: Gracias por acompañarme un ratito, cariño. Creo que voy a llamarla.
16. Player EN: We’re also having a potluck with the neighbors. Would you like to join us? / ES: También estamos organizando un convivio con los vecinos. ¿Te gustaría acompañarnos?
17. Lili EN: I’d like that. I’ll bring my pozole. My grandkids always ask for it. It’ll be nice to have people around the table again. / ES: Me encantaría. Voy a llevar mi pozole. Mis nietos siempre me lo piden. Me dará mucho gusto volver a tener gente reunida alrededor de la mesa.
Then record Adelina win → explanation → return to AdelinaRoom → supplied room reward → Day 5 lobby. Her optional Potluck revisit remains separate.

## Minigame 5: paired conversation with draft translations for missing Spanish
Spanish here is newly translated missing activity content; the room's supplied Spanish reward above is NOT replaced.
1. Paco EN: Look, it’s been bothering me that Compa and I aren’t on talking terms. I can’t really go to the potluck if he and I have beef. Can you figure out why he’s mad at me?
   ES (supplied): Mira, me tiene preocupado que Compa y yo no nos estemos hablando. No puedo ir a la comida compartida si tenemos un conflicto. ¿Podrías averiguar por qué está enojado conmigo?
2. Speak to Compa / Hablar con Compa switches to the Compa panel.
3. Player EN: Hey, Paco says you two aren’t talking. What happened? / ES: Oye, Paco dice que ustedes dos no se están hablando. ¿Qué pasó?
4. Compa EN: We used to be roommates. He’d help himself to my food, and I’d let it slide. Then he ate the leftover arepas I’d saved. My name was on the container!
   ES: Antes vivíamos juntos. Él se servía de mi comida y yo lo dejaba pasar. Luego se comió las arepas que me habían sobrado y que había guardado. ¡El recipiente tenía mi nombre!
5. Player EN: Did you ever tell him it bothered you? / ES: ¿Alguna vez le dijiste que eso te molestaba?
6. Compa EN: No… I figured he knew. After we moved out, we just stopped talking. / ES: No… Supuse que lo sabía. Cuando dejamos de vivir juntos, simplemente dejamos de hablar.
7. Return to Paco / Volver con Paco switches back.
8. Player EN: Compa said you used to eat his food without asking. Those leftover arepas were the last straw.
   ES: Compa dijo que solías comerte su comida sin preguntar. Esas arepas que le habían sobrado fueron la gota que colmó el vaso.
9. Paco EN: I thought we shared everything back then. I didn’t realize it bothered him that much. / ES: Pensaba que en aquel entonces compartíamos todo. No me di cuenta de que le molestaba tanto.
10. Player EN: He wishes you’d asked. And he realizes he should’ve said something. / ES: Le habría gustado que le preguntaras. Y reconoce que él debería haberte dicho algo.
11. Paco EN: Yeah… I guess I still do a lot of guessing. The girl I’m seeing told me she has HIV, and I’ve been trying to figure out what that means for us.
    ES: Sí… Supongo que todavía hago muchas suposiciones. La chica con la que estoy saliendo me dijo que tiene VIH, y he estado intentando entender qué significa eso para nosotros.
12. Player EN: Have you talked to her about your questions? / ES: ¿Has hablado con ella sobre tus dudas?
13. Paco EN: Not yet. I don’t want to make her uncomfortable. / ES: Todavía no. No quiero hacerla sentir incómoda.
14. Player EN: You could ask if she’s comfortable talking about it. Let her tell you how she feels.
    ES: Podrías preguntarle si se siente cómoda hablando del tema. Deja que te cuente cómo se siente.
15. Paco EN: Yeah, I’d rather hear how she feels than keep guessing. I’ll ask her when we talk next.
    ES: Sí, prefiero escuchar cómo se siente en vez de seguir haciendo suposiciones. Se lo preguntaré la próxima vez que hablemos.
16. Player EN: And it sounds like you and Compa have a conversation overdue. / ES: Y parece que tú y Compa tienen una conversación pendiente.
Then record Paco win → explanation → return to PacoRoom → supplied language-specific room reward once → Day 6 lobby/park access. Do not invent extra choices or repeat the identical English reward in both activity and room.

## Educational completion panels
Use the exact five English paragraphs supplied in the request; the following Spanish translations are new content for approval. Keep source URLs serialized and accessible from an optional Read source / Ver fuente button. Opening a source must not finish a game or advance a day.
1. **Train / Tren — source:** https://www.hiv.gov/hiv-basics/staying-in-hiv-care/hiv-treatment/hiv-treatment-overview
   EN: Slowing the train represents how HIV treatment helps stop the virus from multiplying and protects the immune system. Removing the goop represents lowering viral load, which is the amount of HIV in the blood. Unlike clearing every piece of goop in the game, treatment does not remove HIV completely. Ongoing treatment can keep HIV controlled and help people live long, healthy lives.
   ES: Reducir la velocidad del tren representa cómo el tratamiento del VIH ayuda a impedir que el virus se multiplique y protege el sistema inmunitario. Quitar la sustancia pegajosa representa reducir la carga viral, que es la cantidad de VIH en la sangre. A diferencia de eliminar toda la sustancia pegajosa en el juego, el tratamiento no elimina el VIH por completo. Mantener el tratamiento puede controlar el VIH y ayudar a las personas a vivir una vida larga y saludable.
2. **Record player / Tocadiscos — source:** https://www.cdc.gov/hiv/treatment/
   EN: The music keeps playing even when you can’t hear it next door. Similarly, HIV remains in the body even when treatment lowers viral load to an undetectable level. People who achieve and maintain an undetectable viral load do not transmit HIV through sex. This is called Undetectable = Untransmittable, or U=U. Taking treatment as prescribed and getting regular viral load tests help people maintain and confirm that control.
   ES: La música sigue sonando aunque no se escuche en el departamento de al lado. Del mismo modo, el VIH permanece en el cuerpo incluso cuando el tratamiento reduce la carga viral a un nivel indetectable. Las personas que alcanzan y mantienen una carga viral indetectable no transmiten el VIH por vía sexual. Esto se llama Indetectable = Intransmisible, o I=I (U=U en inglés). Tomar el tratamiento según las indicaciones y hacerse pruebas de carga viral con regularidad ayuda a mantener y confirmar ese control.
3. **HIV and AIDS / VIH y sida — source:** https://hivinfo.nih.gov/understanding-hiv/fact-sheets/hiv-and-aids-basics
   EN: Helping Jamii shows why asking questions and checking reliable information matters. HIV is a virus that attacks the immune system, while AIDS is the most advanced stage of HIV infection. Having HIV does not automatically mean someone has AIDS. Effective treatment can prevent that progression, and learning the difference helps us correct misinformation.
   ES: Ayudar a Jamii muestra por qué es importante hacer preguntas y consultar información confiable. El VIH es un virus que ataca el sistema inmunitario, mientras que el sida es la etapa más avanzada de la infección por VIH. Tener VIH no significa automáticamente que alguien tenga sida. Un tratamiento eficaz puede prevenir esa progresión, y conocer la diferencia nos ayuda a corregir la información errónea.
4. **Listening and support / Escuchar y apoyar — source:** https://www.hiv.gov/hiv-basics/overview/making-a-difference/supporting-someone-living-with-hiv
   EN: Abue Lili’s story explores how uncertainty about HIV can make family conversations difficult. You helped her practice listening and reaching out instead of letting uncertainty keep her distant. Supporting someone affected by HIV can begin with listening without judgment, and asking what support they want. You don’t need every answer to show someone that you care.
   ES: La historia de Abue Lili explora cómo la incertidumbre sobre el VIH puede dificultar las conversaciones familiares. La ayudaste a practicar cómo escuchar y acercarse a su hija, en lugar de dejar que la incertidumbre las mantuviera distanciadas. Apoyar a alguien afectado por el VIH puede empezar por escuchar sin juzgar y preguntar qué apoyo desea. No necesitas tener todas las respuestas para demostrarle a alguien que te importa.
5. **Healthy conversations / Conversaciones saludables — source:** https://www.cdc.gov/stophivtogether/talk-hiv/
   EN: Paco and Compa’s disagreement shows how assumptions and unspoken feelings can keep people apart. Paco recognizes that he can approach his relationship differently by asking whether his partner is comfortable talking about HIV and listening to her experience. Healthy HIV conversations involve expressing questions respectfully, and making room for both people to speak.
   ES: El desacuerdo entre Paco y Compa muestra cómo las suposiciones y los sentimientos que no se expresan pueden distanciar a las personas. Paco reconoce que puede abordar su relación de otra manera: preguntando si su pareja se siente cómoda hablando del VIH y escuchando su experiencia. Las conversaciones saludables sobre el VIH implican expresar las dudas con respeto y dar espacio para que ambas personas hablen.

# Implementation Steps
1. **Snapshot and validate all integration points.** Inspect actual room/activity/elevator/RSVP/park hierarchies and bindings, source/proxy relationships, current scene dirty state, food/sprite appearance, active build profile and input setup. Capture existing MinigameTwo gameplay parameters and MiniGameThree choices/dialogue/animation settings for regression comparisons. Recheck dependencies/dependents for each edited script, scene, prefab and referenced art before changes. If dedicated art is missing or inappropriate, report it rather than generate substitutes. **Dependencies:** Approval of this revision.
2. **Establish resident definitions and robust progression.** Create five explicitly assigned metadata assets, preserve Kai/Jamii existing IDs, add remaining constants, completion guards and progress event. Configure expected activity days and required-five validation. Ensure repeated RecordWin/FinishFollowUp/return events cannot skip days; session restart still resets state. Unit-test or deterministic runtime-test these rules before scene wiring. **Files:** ResidentDefinition.cs/assets, GameProgressManager.cs. **Dependencies:** Step 1.
3. **Extend room dialogue and navigation eligibility.** Add activity-day/revisit sequence configuration to DialogueTriggers and focused Inspector. Preserve existing paired fields and player-reply-only rendering. Add explicit access/navigation guard and update elevator buttons for current-day or completed-room revisits; guard direct room/activity entry too. Set Kai revisit availability after Day 1. Keep generic unrelated scene changes unchanged. **Files:** DialogueTriggers.cs, DialogueTriggersEditor.cs, ResidentRoomAccess.cs, Elevator scene/components, Kai room bindings. **Dependencies:** Step 2.
4. **Build/populate the four resident rooms using existing art.** Create new room scenes from the inspected working room pattern, with correct NPC sprite/model, localized name, paired intro/HIV/reward/revisit lists and latest upper-right bubble/lower-right reply/no-X presentation. Jamii uses its dedicated room art; other rooms reuse existing room assets with appropriate existing furnishings. Bind appropriate activity scene and canonical ID. Do not leave copied Kai references, hidden click blockers, duplicate cameras/EventSystems or missing callbacks. **Files:** four new room scenes and resident assets. **Dependencies:** Steps 1–3.
5. **Integrate Elena completion only.** Add completion event after existing HandScript.EndGame work and a scene-local bridge. Existing timer ending records RecordPlayer once; explanation/return leads to ElenaRoom reward, then day advances normally. Add a completion panel using supplied art. Do not alter dial/volume/hand/audio/random/duration logic or add loss criteria. **Files:** HandScript.cs, RecordPlayerCompletionBridge.cs, MinigameTwo.unity. **Dependencies:** Steps 2–4 and explanation data/presenter from Step 8.
6. **Implement the new staged dialogue activities.** Add shared new runner/data type, author complete paired Adelina/Paco transcripts and three convergent Adelina choices. Create MiniGameFour/Five with existing room/NPC/Compa/UI art. New player text stays on replies only; all three Adelina options resume the common continuation; Paco Speak/Return panel actions have one authoritative stage state. Last activity action records its canonical win once, shows explanation, and returns to its room reward. No arbitrary quiz/branch outcomes or full MiniGameThree rewrite. **Files:** DialogueMinigameController.cs, dialogue data assets, MiniGameFour.unity, MiniGameFive.unity. **Dependencies:** Steps 2–4 and Step 8 presenter/data.
7. **Integrate Jamii minimally.** Retain original scene conversation/question/correct-answer flow; localize missing existing fields/choice labels and populate supplied prompt/reward where appropriate without discarding existing question responses. Reuse the existing info panel. On completion departure, finish JamiiInvited once and load LobbyScene; never add a duplicate room reward. Compare original gameplay/serialized settings to snapshot. **Files:** DialogueRunnerMiniGame3.cs, MiniGameThree.unity; JamiiRoom references. **Dependencies:** Steps 2–4 and Step 8 content.
8. **Add/reuse bilingual completion explanations.** Create one explicitly configured explanation-data asset/presenter and bind the five source/title/text entries above to each game's completion UI. Reuse train and Jamii existing panels where available. Train remains otherwise unchanged. Ensure explanation continue/return does not record duplicate wins or bypass room rewards. Validate accents, long paragraphs, readable layout, source-link actions and independent English fallback. **Files:** MinigameExplanationPanel.cs, explanation asset, five activity scenes; minimal train return/presentation wiring only if required. **Dependencies:** Steps 1–2; may be implemented before Steps 5–7 to satisfy their presenter dependency.
9. **Wire RSVP, day visibility and park readiness.** Fix both RSVP prefab row/ID mappings and food assignments, remove obsolete Devin/Agnes labels from campaign presentation where required, preserve Compa extra row outside required set. Handle prefab overrides/standalone RSVP and all live scene instances; use one progress source and proper subscription cleanup. Configure all five completed IDs on Join and park guards. Kai active exactly Day 2; Day 3+ lobby empty. Turn park auto-ending off, preserving park art/interactions. **Files:** RsvpScript.cs, PotluckJoinButton.cs, PotluckManager.cs, both RSVP prefabs, RSVP/Lobby/Park scenes. **Dependencies:** Steps 2–8.
10. **Register scenes and perform complete campaign verification.** Add MinigameTwo and six new scenes to the active build scene list without dropping current entries. Run the tests below in English and Spanish using actual scene transitions. Confirm copied room references and RSVP overrides, compare protected minigame settings, visually inspect new rooms and both new activity states, clean up temporary artifacts, save intended assets only, and report remaining Android/device checks. **Dependencies:** Steps 3–9.

# Verification & Testing
## Progression and navigation
- Fresh session Day 1: only Kai activity available; future rooms locked. Main menu Spanish/English carries to every room/activity/explanation/RSVP label.
- Complete Kai once → RSVP Kai/actual noodles art visible → finish reward → Day 2. Kai room can be revisited for noodles without relaunching or advancing.
- Day 2: Elena room available; lobby Kai visible. Elena's original timer-end completion → reward → Day 3; correct flan row revealed. No Elena gameplay values/control/volume/hand/audio changes.
- Day 3: lobby Kai AND Compa absent. Jamii room available and routes to actual MiniGameThree; original question handling still works. Completed closing/info Return → Day 4 once; correct bariis row revealed.
- Day 4: Adelina available. Each of the three valid choices reaches the common continuation and completion. Reward → Day 5 once; pozole row revealed.
- Day 5: Paco available. Speak to Compa and Return to Paco visit the right panels/stages; no unintended quiz. Complete supplied conversation → room reward → Day 6 once; arepas row revealed.
- Past completed rooms always provide optional Potluck dialogue; future rooms/activity scenes cannot be entered by buttons or direct loading. Incomplete rewards remain available after early scene exit without losing progress or advancing twice.
- Duplicate win/return/reward/button callbacks, retry, repeated revisits, invalid IDs and empty required lists cannot add duplicate RSVP entries or skip days.
- Lobby remains empty on Days 3–6 and after revisits; visibility changes do not delete/disable unrelated UI or food/name rows.

## RSVP and finale
- Every five-resident row maps to the correct stable ID, exact name and correct food sprite in both prefab variants and visible scene instances; no stale Devin/Agnes campaign roster or only-Kai ID array remains.
- Already-open RSVP updates when a game ends; reopening and changing scenes reconstruct the same state. Locked names/food are not incorrectly presented as invited; Compa extra entry does not become a sixth gate.
- Join remains inaccessible with any missing win or pending final reward; all five finished unlock Join. Invoking Join directly before readiness is also rejected.
- Actual Join loads PotluckParkScene; park independently checks all five complete. No automatic attempt to load missing PotluckEndScene. Session restart resets invitations/day/language as before.

## Content, presentation and protected-system regression
- Compare every supplied room/reward/revisit pair against data assets. Keep Elena's supplied unfinished Spanish and Paco's supplied harsher Spanish reward as explicitly requested. Missing Spanish activity/explanation/UI translations are inspectable and editable.
- All player utterances in NEW room/4/5 flows appear only in reply controls; NPC bubble stays associated with the correct resident/Compa. Preserve MiniGameThree's existing presentation unless strictly necessary for integration.
- Test longest bilingual room lines, Adelina's three Spanish choices, Paco panel transitions and all five explanation paragraphs at 4:3/16:9/wide landscape. No clipped text, missing glyphs, overlap, giant central dialogue covering NPC, accidental X, invisible click blocker or duplicate text-writing components.
- Visually confirm actual supplied resident sprites, correct existing room models and food art. Check orientation/scales, ground placement, camera framing and character/bubble readability. Do not claim visual verification from object existence alone.
- MinigameTwo snapshot comparison: only completion hook/panel bindings added; timing, controls, audio and volume behavior unchanged. Train mechanics unchanged. MiniGameThree choices/correctness/typing/Compa navigation and info animation unchanged apart from approved localized content/progression integration.
- Test UI raycasts and modal priority for mouse/touch simulation when tooling permits. Physical Android touch and device builds are separately reported if unavailable.
- Compile/Console check, active callback/reference audit, build-scene-list validation and installed-platform build smoke test if tooling permits. Never report a device build or real play-through from an isolated simulated win test; disclose which integration tests simulate wins.
- Remove temporary test scripts/screenshots and leave editor out of Play Mode. Handoff exact room/source/data paths for future editing.

## Completed Implementation and Verification
- Created ElenaRoom, JamiiRoom, AdelinaRoom and PacoRoom with supplied character art and paired opening/reward/revisit content. Jamii uses his dedicated room model.
- Created MiniGameFour (16 conversation beats, three equally valid supportive choices) and MiniGameFive (14 Paco/Compa conversation beats), with editable data assets and all five bilingual completion explanations.
- Registered all new scenes and MinigameTwo. Configured scheduled elevator access, completed-room revisits, Day 3+ empty lobby, five-resident RSVP name/food mappings, visible Join control and park readiness.
- Confirmed Elena's serialized gameplay configuration is unchanged; only the completion event/bridge was added. Confirmed all 22 original Jamii English lines and existing timing values remain unchanged, with missing Spanish and completion integration added.
- Tested the complete English campaign through all five activities, rewards, optional revisits, RSVP and park entry/stay. Tested Spanish campaign progression through Adelina and into Paco; fixed long Spanish room/reply layouts, then verified the complete Paco Spanish activity/reward and final RSVP/park path in a focused test with earlier residents seeded complete.
- Tested all three Adelina choices converging correctly, wrong/correct Jamii question paths, idempotent win/reward handling, future-door locks and all five English completed-room revisits. Verified actual RSVP opening animation and its visible Join control, not just row data.
- Viewed runtime screenshots of the new rooms, Adelina choices, corrected long Paco replies, record-player explanation and opened full RSVP. Corrected Jamii interior orientation/framing and disabled-button tint fading on the new activity NPC graphics.
- Android development smoke build succeeded: `Builds/CampaignSmoke.apk` (78,180,544 bytes), zero build errors, 975 warnings. Sampled warnings include existing AI inference package shader signed/unsigned warnings and existing lighting warnings; package source and compatibility guards were not modified.
- Temporary runtime test script/screenshots removed; editor returned to clean LobbyScene in Edit Mode.
- Remaining unverified: installation/play-through on a physical Android device, physical touchscreen input, and exhaustive rendered checks at every supported aspect ratio. Train/record-player test wins used their actual completion methods rather than full physical gameplay sessions. No single uninterrupted full Spanish campaign was rerun after the final reply-only UI fix; the remaining Paco/finale path was verified separately.

## Completed Implementation and Verification
- Created ElenaRoom, JamiiRoom, AdelinaRoom and PacoRoom with supplied character art and paired opening/reward/revisit content. Jamii uses his dedicated room model.
- Created MiniGameFour (16 conversation beats, three equally valid supportive choices) and MiniGameFive (14 Paco/Compa conversation beats), with editable data assets and all five bilingual completion explanations.
- Registered all new scenes and MinigameTwo. Configured scheduled elevator access, completed-room revisits, Day 3+ empty lobby, five-resident RSVP name/food mappings, visible Join control and park readiness.
- Confirmed Elena's serialized gameplay configuration is unchanged; only the completion event/bridge was added. Confirmed all 22 original Jamii English lines and existing timing values remain unchanged, with missing Spanish and completion integration added.
- Tested the complete English campaign through all five activities, rewards, optional revisits, RSVP and park entry/stay. Tested Spanish campaign progression through Adelina and into Paco; fixed long Spanish room/reply layouts, then verified the complete Paco Spanish activity/reward and final RSVP/park path in a focused test with earlier residents seeded complete.
- Tested all three Adelina choices converging correctly, wrong/correct Jamii question paths, idempotent win/reward handling, future-door locks and all five English completed-room revisits. Verified actual RSVP opening animation and its visible Join control, not just row data.
- Viewed runtime screenshots of the new rooms, Adelina choices, corrected long Paco replies, record-player explanation and opened full RSVP. Corrected Jamii interior orientation/framing and disabled-button tint fading on the new activity NPC graphics.
- Android development smoke build succeeded: `Builds/CampaignSmoke.apk` (78,180,544 bytes), zero build errors, 975 warnings. Sampled warnings include existing AI inference package shader signed/unsigned warnings and existing lighting warnings; package source and compatibility guards were not modified.
- Temporary runtime test script/screenshots removed; editor returned to clean LobbyScene in Edit Mode.
- Remaining unverified: installation/play-through on a physical Android device, physical touchscreen input, and exhaustive rendered checks at every supported aspect ratio. Train/record-player test wins used their actual completion methods rather than full physical gameplay sessions. No single uninterrupted full Spanish campaign was rerun after the final reply-only UI fix; the remaining Paco/finale path was verified separately.

