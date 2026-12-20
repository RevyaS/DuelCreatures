# DuelCreatures

A Godot 4.5.1 C# (net9.0, mobile/touch-first) client for card games whose rules live in **ArC**, a separate C#
library. Two games are playable: **Vanguard** (vs trial-deck bots, or an ONNX AI) and **YuGiOh** (vs the Exosister bot).

Sibling repos, checked out next to this one:

| Repo | Path | What it holds |
|------|------|---------------|
| ArC | `../ArC` | Game logic: sessions, play areas, zones, rules, skills, bots, events. Tests in `ArC.CardGames.Tests` (NUnit). |
| Rev-Godot-Core | `../Rev-Godot-Core` | Shared Godot helpers: `IBindable`/`IProvide`/`DependOn`, `Bindings`, `UniqueNodes`, `TypedEventBus`, `InteractionScope`, `NodeExtensions` (`Descendants`, `IgnoreMouse`). Tests in `RevGodotCore.Tests`. |
| rev_godot_core addon | `addons/rev_godot_core` (git submodule) | Godot components such as `GestureDetector`, `DragScrollContainer`, `VBoxNodeContainer`. |

## Current situation (read first)

- **ArC is being rewritten.** This repo's job is to follow the rewrite: update every place that uses ArC's API, and
  keep every input scenario below working exactly as described. The GUI behaviour is the spec; ArC's shape may change.
- **The references are temporary.** `Duel Creatures.csproj` and `../Rev-Godot-Core/RevGodotCore.csproj` use
  `<ProjectReference>` to ArC and Rev-Godot-Core; the original `<Reference>` DLL paths are kept next to them as
  comments. Going back to DLLs is step 9 of the plan (`docs/ArC-Workflow-Plan.md`); keep
  `Compile Remove="RevGodotCore.Tests/**"` in `RevGodotCore.csproj`.
- **Design history and status** are in `docs/ArC-Workflow-Plan.md` (decisions log, steps 1–9 with what each did).
  **How to build a board for a game** is `docs/New-Game-Board-Guide.md`. Update both when the architecture changes.
- **Adopting the rewritten ArC** (four questions, menus of complete requests, gestures matched to offered requests):
  `docs/ArC-Rewrite-Adoption-Guide.md`. Read it before touching the input layer; its section 8 is the migration order.

## Building and testing

```bash
dotnet build "Duel Creatures.csproj" -nologo -v q
```

```bash
dotnet test ../ArC/ArC.CardGames.Tests -nologo
```

- There's no Godot executable in the agent's environment: the user runs scenes in the editor. Say what you built and
  didn't run; give them the scene and what to look at.
- Debug scenes (F6 in Godot): `DebugBoardRunner/VanguardBotSession.tscn`, `DebugBoardRunner/YuGiOhBotSession.tscn`, `DebugBoardRunner/HololiveBotSession.tscn`
  (bot vs bot on the real board, with `LayoutWatch` warnings), `DebugBoardRunner/ZoneCheck.tscn` (zone scenes).
  Real games start from the main screen (F5): pick a deck and an opponent, then Play.
- Known ArC test state: `TheOpponentsAshBlossom_NegatesMartha` fails (pre-existing). YuGiOh bot games can hit a
  `SummonXYZ` "needs 1 to choose from, there are 0" now and then (a rules bug, shuffle-dependent).

## How the client is put together

```
ArC session ── CardsMoved / CardTurned / DeckShuffled ──▶ ArcDriver ──▶ zone views (IZoneView) ──▶ Presenter (animations, in order)
            ── typed game events (PhaseStarted, AttackDeclared, ...) ──▶ session components (labels, battle lines, pinned skill)
            ◀── answers ── <Game>InputProvider (IPlayerInput) ◀── strategies (InputScope + gestures) ◀── InputBoard ◀── gestures on views
```

- **Board** (`Games/Shared/Board/`): `ArcDriver` binds zone views to ArC zones **by node name** (unique node `%Name`
  = the zone's property name), fails at startup listing every problem (`BindingException`), turns moves and turns
  into `ZoneChange`s, animates by move reason (`Animate<TReason>`, `Sound<TReason>`, `Hold<TReason>`), checks views
  against zones at every settle in debug builds (desync errors). Zone scenes: `CardSlot`, `CardBox`, `LineZone`,
  `HandZone`, `StackZone` (`Zones/`). A zone needed only during a step (Weiss Schwarz's `CheckZone`, `DamageResolution`) gets a `ShowWhileHolding` child:
  see-through and click-through while empty, keeping its place so cards still fly to it. `LineZone` exports
  `HideCards` (every card shows its back) and `ShowCount` (its `%CardCount`). A card flying to or from a pile it isn't
  shown in takes the zone's sleeve (`IZoneView.Sleeve`), so face-down flights show the side's sleeve. Play area scenes have a `PlayAreaView` root; `QuarterTurnContainer.FacesOwner`
  keeps things upright on the far side.
- **Binding:** extensions under a zone view bind to its zone (`IBindable<TZone>`); anything in a play area scene that
  shows the play area binds to it; session components bind via `driver.BindAll<GameSession>`. Context comes from
  ancestors with `DependOn<T>()` (`IProvide<T>`: the session, `PresentationContext`, `ArcDriver`, `IActivationGate`).
- **Input** (`Games/Shared/Input/`): `InputBoard` + `InputScope` (what may be tapped, dragged, dropped, aimed,
  swiped, long pressed, which buttons and details activations are offered, the hint). Gestures are game-term
  records (`CardDropped`, `Aimed`, `ZoneClicked`, …). `Prompts` has the shared prompts (`PickCards`, `Choose`,
  `DragOutOfCardList`, `ShowToInspect`).
- **Per game** (`Games/<Game>/Input/`): `<Game>Input` (context, derives from `GameInput`, which reads the player, play
  areas, session, `InputBoard`, screens, card list and details from the provider; a game adds only its own screens), phase and window strategies that match a gesture to
  one of the offered requests (`Offered`), and `<Game>Choices` (answers `Choose`/`Confirm` by the question's shape).
  `<Game>Choices` derives from `GameChoices` (each answer returns null to leave the question to the shared prompts).
  The input provider (`Games/<Game>/Board/<Game>InputProvider.cs`) derives from `GameInputProvider<…, TInput>`, which
  makes the input and choices (`CreateInput`, `CreateChoices`, `OnInputCreated`) and routes Choose/Confirm/ChooseCards
  to the choices; it derives from `InputProvider<TSession, TPlayArea, TBoardView>` (`Games/Shared/Board/InputProvider.cs`), which implements ArC's four questions after
  `Presenter.WhenIdle()`, checks every answer with `Expect` and answers `Choose`/`Confirm` with the shared prompts by
  the question's shape. The game overrides `Act` (the strategy for `choice.Where`; an unknown one throws),
  `ChooseCards`, and `Answer` for its own questions, falling back to the base. Cards in play (`CardInPlay`) are asked by their cards (`ChooseCards`); one of any other values (e.g. `DeckEnd`) is a button each. A question with no gesture throws `UnansweredQuestion`.
- **Input screens** (`Games/Shared/HUD/Prompts/`, `docs/Input-Screens-Plan.md`): a question can open an
  `InputScreen` over the board, in the `PromptLayer`, one at a time. The three shared screens have shared layouts
  (`SwipeUpPicker.tscn`, `CardSelectScreen.tscn`, `FieldSelectScreen.tscn`); the card selection screen has two more
  layouts: `CardSelectSheet.tscn` (only the bottom; the board shows above and its cards can be tapped for details,
  Weiss Schwarz's) and `CardSelectOverBoard.tscn` (a `%FieldFocus` above enlarges the whole board, `CardSelectScreen.Attach`); each game's provider instances them and sets their
  `CardDetails` to its card details scene (the skill banner; `ShowSkillBanner` previews it in the editor); YuGiOh's
  swipe-up picker is its own scene for the chain. Providers find them with `InputScreens`;
  card picks share `ScreenCardSelection`, skill picks `SkillPicks`. Built from shared part scenes (`SelectableCard`,
  `SelectionGrid`, `PromptHeader`, `PromptButtons`, `DetailsSpace`, `FieldFocus`); games add layouts. The field
  selection screen enlarges the real board (`FieldFocus` scales its root) rather than copying it; it also places cards
  from a row onto one-card spaces (`Assign`) or onto one zone holding several (`PlaceInGroup`, a `LineZone`), and picks
  cards on the field, a row card dragged onto one or a tap giving it the leftmost (`PickCardsOnField`). `CardPromptScreen.tscn`
  has the card selection screen's layout for a question about cards answered by its buttons (cards only to read); a
  game that uses it instances it itself (Hololive's `HololiveInput.CardPrompt`). `CardArrangeScreen.tscn` (same layout) answers ArC's `Order` questions about cards (drag a card to its place, OK); a provider that has a `%CardArrange` gets it in `InputScreens.CardArrange` (Hololive has one). A screen's optional `%ViewBoard` button collapses the prompts (the card selection screen has one); while collapsed, card details show in their place over the board, not in the screen's `DetailsSpace`. Each game's
  instance sets the fit: `FieldZoom`, `TopShare`/`FieldShare`, `FieldMargin…` (outlined on `%FieldFocus` in the editor).
  Every screen exports `CardScale` for its card list (`%Grid`/`%Row`/`%CardRow`; 0 keeps the list's own); YuGiOh's
  picker also `ChainCardScale`. Card details without their own size (`OwnBounds`) take a `DetailsSpace`'s width and only
  the height their text needs (`FitsText`, `Alignment`), so the rest of the screen stays visible.
- **Who goes first** (`Games/Shared/HUD/TurnOrder/`, `CoinFlip/`): the board loads, then `InputProvider.ShowTurnOrder`
  plays the `%TurnOrderIntro` over it while ArC's `StartGame` (async) decides: the coin flip (`CoinFlip`, a component of
  its own for any coin flip: `Flip(CoinSide)`) lands on the winner (ArC's `TurnOrderCoinFlipped`); in games where the
  winner chooses (`TurnOrder.WinnerChooses`: Weiss Schwarz, YuGiOh, Hololive) the player who won picks Go First / Go
  Second (`GoFirstQuestion`, answered before the game is activated), the player who lost waits for the opponent; then
  "Going First"/"Going Second" shows at the bottom for `HoldTime` (3s) and fades, and the game goes on (the draw).
- **HUD:** card details are built from parts (`Games/Shared/HUD/CardDetails/`, per-game scenes); activation buttons are
  gated by `IActivationGate`. Prompt panels sit in a `PromptLayer` (swipe down collapses, swipe up/tap restores) with
  `ResolvingSkillDetails` (the player's own skill pinned while it's activated or resolved).
- **Presentation and sounds:** each game has one `GamePresentation` (`Games/Shared/Presentation/`; `VanguardPresentation`,
  `WeissSchwarzPresentation`, `YuGiOhPresentation`, the others `DefaultPresentation`), returned by its `BoardView.Presentation`: its moves'
  timings (`Moves`), sound files (`SfxStreams`), volumes (`SfxBalance`, a ratio per cue), burst spacing (`SfxSpacings`),
  which move reasons animate, sound and hold (`ShowMoves`) and which events sound (`Sounds`: `BoardSounds.On<TEvent>(cue,
  when, where)`, played in step with the board, on the side the event happened). The board registers it when ready and
  applies it when it shows a game. `CommonSfx` (Draw, Shuffle) and `sounds.Common()` are shared. Move sounds by reason are `ArcDriver.Sound`; only the player's input sounds from its code.
  Every board scene has a `%SfxPlayer`.
  A move that isn't straight from A to B flies along a `CardPath` (`Presenter.UsePath(move, path)`: it gets the flight's
  copy, ends and timing; `CardFlightLayer.Travel`/`PlayPoses` move it through `CardPose`s: lift, turn, scale, turned over
  (`Width`), lying back (`Upright`)). A card held up outside its zone is parked (`CardSightings.Park`): its next arrival
  flies from there.
- **Looks:** `CardGameStyle` resources (`Games/<Game>/<Game>Style.tres`: card scene, art folder, default sleeve,
  sleeve choices), registered by card type in `Games/CardGames.cs`. Card faces: `CardFaceText` labels (unique names)
  bound and filled by the game's `Card` subclass (`FindNodes`, `ShowFace`), in `CardFacePanel`s; no script per text.
  Icons on the face are `CardFaceIcon`s (`Show(bool)`/`Show(texture)`, hidden face down; e.g. Weiss Schwarz's trigger and
  counter mark, the latter only on [COUNTER] cards). Art: `res://Assets/Cards/<Game>/<CardNameWithoutSpacesOrPunctuation>.png` (`Assets/` is
  git-ignored). The player's sleeve per game is saved in the profile (`DataManager.SleeveFor/ChooseSleeve`).

## What the client needs from ArC (re-map these in the migration)

The rewrite may rename or reshape these; whatever replaces them must still give the client the same information.

- **Every change to a zone is an event.** Moves through `PlayAreaBase.Move`/`PublishMoved` (`CardsMoved` with a
  move-reason record), in-place changes through `PlayAreaBase.Turn` (`CardTurned`), `DeckShuffled`. Cards leaving for
  no zone use a pseudo-zone (YuGiOh `TokenOrigin`, Vanguard `OutOfGame`). Proven by
  `YuGiOhViewEventCompletenessTests`/`VanguardViewEventCompletenessTests` with the shared `EventOnlyBoard`: port
  these tests first, they tell you whether the board can drift.
- **Zones are public properties** of the play area (`ZonesByName`) and of the board (shared zones: YuGiOh
  `ExtraMonsterZone1/2`, Vanguard `GuardZone`). Scene node names must match the property names.
- **`EventBus.Subscribe<T>` (typed, delivered immediately even during `Hold()`), `EventBus.Settled`.**
- **Events the GUI listens to:** `PhaseStarted` (strategies, phase labels), YuGiOh `AttackDeclared`/`BattleEnded`,
  `SkillStarting`/`SkillFinished` (with `Owner`, `Step`), Vanguard `AttackDeclared`/`BoostDeclared`/`BattleEnded`,
  `SkillStarting`/`SkillFinished`.
- **Move reasons** mapped to animations, sounds and pauses in `VanguardPresentation.ShowMoves` (and `WeissSchwarzPresentation`). A new or
  renamed reason must be mapped again. YuGiOh maps a spell played from the hand and an Xyz Summon (`YuGiOhPresentation`),
  flown along paths (`Presenter.UsePath`, `CardPath`) by `YuGiOhActivations`, which also reads `SkillUseStartedEvent`
  (activation animations), `ChainLinkAdded`/`SkillUseEndedEvent` and moves into a `Transit` (Xyz materials).
- **Who goes first:** `await session.StartGame()` (async), `TurnOrderCoinFlipped` (the coin flip's winner, published
  before the winner is asked), `GoFirstQuestion`, `session.StartingPlayer`.
- **Session builders** (`YuGiOhSessionBuilder`, `VanguardSessionBuilder`) taking each player's `IPlayerInput` lazily
  (ArC's `PlayerInputs`). The input providers implement `IPlayerInput` (the four questions) and keep their own
  `PlayArea`/`OpponentPlayArea`, set by `Activate`.
- **Rule queries** the strategies filter with, never deciding legality themselves: YuGiOh `YuGiOhGameRules`
  (`CanNormalSummonNow`, `CanSetFromHand`, `CanActivateSpellFromHand`, `Usable…Skills`, `UsableSetCardActivations`,
  `XYZMaterialOptions`, `CanAttack`, `ValidateTarget`, `CanChangeBattlePosition`, `CanFlipSummon`, …); Vanguard
  `VanguardGameRules` (`CanRide`, `CanCallRearguard`, `ValidateSwap`, `HandCardCanActivateSkill`,
  `UnitCircleCanActivateSkill`, `UnitCircleCanAttack`, `AttackingUnitCircleCanBeBoosted`,
  `TargetCircleCanBeTargetted`, …); skill options through `SkillRules.CanChooseSkillOption`. Game states read by
  prompts: `GuardState`, `TriggerPowerState`/`TriggerCriticalState`/`TriggerStandState`,
  `CounterBlastPhaseState`/`CounterChargePhaseState`, `SearchDeckState`, selection states.
- **Skill text interpreters** (`YuGiOhSkillTextInterpreter`, `VanguardSkillToStringInterpreter` incl. `ExtractSkillAction`).

## Input scenarios to keep (the behaviour spec)

Shared, both games:
- Tap a face-up card: its details (unless the tap answers the current prompt). Tap a listing zone (drop zone,
  graveyard, banish, own Extra Deck): its card list; pressing a listed card shows its details.
- Aiming (attacks): no line while searching; only a valid target under the finger shows the line (scale 0.4) and the
  target marker. Letting go anywhere else does nothing.
- Every attack, including the opponent's and bots', stays drawn (line + target marker) from declaration to battle end.
  Each one holds the board `AttackHold` (0.3s) once drawn (`YuGiOhBattleLines`, `HololiveBattleLines`, from
  `PerformArtDeclaration` to `ArtPerformed`). In your battle phase / performance, the units that can still attack are
  lifted off the board (`InputScope.Lift`, `CardSlot.SetLifted`) and set down once they attacked.
- Skills, skill order, triggers, "choose one of" options (and YuGiOh's chain responses) are picked on the **swipe-up
  picker** (`SwipeUpPicker`, through `SkillPicks`): swipe a card up out of the row onto the space above to pick it, let
  go on the row to keep it there; tap a card for what it stands for; only **Cancel** declines, shown when the question
  may be declined. Options show only the ones ArC says can be chosen.
- Cards picked by a question: on the field, by their zones/circles on the **field selection screen**; anywhere else
  (or several places at once) on the **card selection screen**, tagged with where they are (`VanguardCardTags`,
  `YuGiOhCardTags`). Several: tap to pick (numbered), tap again to drop, **OK** to finish.
- Card details list every skill, an ability card's effects included (`CardDetail.AllSkills`: a spell or trap is its
  effect).
- `SkillListPart.tscn` (Weiss Schwarz, YuGiOh, Vanguard details, which read skills as printed: `PrintedTextInterpreter`; Hololive keeps `SkillTextPart` + `ActivationListPart`):
  one row per skill, keywords (ArC's `CardText`/`Keyword`, through `ISkillTextInterpreter.TextOf`) linked; a tapped
  keyword opens `KeywordPopup.tscn` with its meaning. A skill that can be activated now is picked by tapping its row
  (darker; other rows only read), and the details' **Activate** button (`%Activate`, in `Outside/Actions`, below the
  details panel so the text keeps its room; shown only while a skill is picked) uses it. Commands (e.g. **Xyz Summon**) stack above it: `CardCommandsPart`
  uses the Buttons placed under it in the details scene (styled there), one per command.
- The player's own skill is pinned while it's activated or resolved; prompts collapse with a swipe down (chevron bar),
  return with a swipe up or tap.
- Next Phase / Confirm buttons appear only while offered (`BoardButtonView.HideWhenUnavailable`); the hint says what
  is asked.

Each game's own scenarios are in `docs/games/` (read the game's file before touching its input or board):
`YuGiOh.md`, `Hololive.md`, `WeissSchwarz.md`, `Vanguard.md`.

## Conventions (the user's, keep them)

- **The user designs scenes; the code binds to them.** Find nodes with `GetNode<T>("%Name")` (unique names), never
  `[Export]` node references. No layout enums: layouts are scenes.
- **UI values are exported** (colours, sizes, timings, texts), never magic constants.
- **Card sizes are ratios of the Card component**, never fixed pixel sizes: anything holding cards exports a
  `CardScale` (`CardArea`, `CardLine`, `CardListPanel`, `SelectableCard`, `SelectionGrid`) and sizes itself as
  `SizeConstants.CardDefaultSize * CardScale`, with the card scene scaled by the same ratio. Layouts around cards are
  given in cards too (e.g. `SelectionGrid.VisibleRows`), so changing a scale resizes everything with it.
- **The UI is dumb.** Legality comes from ArC's `Can…`/`Validate…`; strategies only limit which inputs are allowed.
- **Strongly typed, fails loudly**, at build time where possible (typed questions, typed gestures, binding reports).
  Avoid `object`, strings and primitives that can mean anything.
- **Touch first:** gestures (drag, drop with labelled regions, swipe, aim, long press), not action menus.
- ArC's cards and zones are **records**: compare them by reference (`ReferenceEquals`, `Refs.Has/Remove`,
  `ReferenceEqualityComparer`), never with `==`/`Contains`.
- Godot scripts: one class per file named like the class; `[Tool]` scripts must cope with the editor (fields reset
  after a C# rebuild: look nodes up again, as `CardBaseComponent.FindNodes` does).
- Walk subtrees with `node.Descendants()` / `Descendants<T>()` (Rev-Godot-Core), not hand-written recursion.
- Comments and docs: say what something is and why, in plain words; no history in comments.
- **Don't commit.** The user reviews and commits themselves (and excludes the temporary csproj changes). Staging
  deletions with `git rm` is fine; say so.
