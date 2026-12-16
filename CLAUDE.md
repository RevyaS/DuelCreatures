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
- **HUD:** card details are built from parts (`Games/Shared/HUD/CardDetails/`, per-game scenes); activation buttons are
  gated by `IActivationGate`. Prompt panels sit in a `PromptLayer` (swipe down collapses, swipe up/tap restores) with
  `ResolvingSkillDetails` (the player's own skill pinned while it's activated or resolved).
- **Presentation and sounds:** each game has one `GamePresentation` (`Games/Shared/Presentation/`; `VanguardPresentation`,
  `WeissSchwarzPresentation`, the others `DefaultPresentation`), returned by its `BoardView.Presentation`: its moves'
  timings (`Moves`), sound files (`SfxStreams`), volumes (`SfxBalance`, a ratio per cue), burst spacing (`SfxSpacings`),
  which move reasons animate, sound and hold (`ShowMoves`) and which events sound (`Sounds`: `BoardSounds.On<TEvent>(cue,
  when, where)`, played in step with the board, on the side the event happened). The board registers it when ready and
  applies it when it shows a game. `CommonSfx` (Draw, Shuffle) and `sounds.Common()` are shared. Move sounds by reason are `ArcDriver.Sound`; only the player's input sounds from its code.
  Every board scene has a `%SfxPlayer`.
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
  renamed reason must be mapped again. YuGiOh maps none yet (its moves use `ArcDriver`'s defaults).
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

YuGiOh (`YuGiOhMainPhaseStrategy`, `YuGiOhBattlePhaseStrategy`, `YuGiOhResponsesPrompt`, `YuGiOhChoices`):
- Main Phase marks what can be activated (`InputScope.Usable`, the zones' highlight): hand cards with an effect usable
  from the hand or a spell that can be activated (not cards that can only be summoned or Set, traps included),
  field cards with an effect or a Set card's activation, and as a whole the piles holding one (Extra Deck
  when an Xyz Summon is offered, Graveyard, banished, Deck).
- Drag a monster from the hand onto a monster zone: the zone splits into **Summon | Set** labels in its top corners.
- Drag a spell onto a spell & trap zone: **Activate | Set**; a trap: **Set** only.
- "Attack or Defense Position?" (ArC's `BattlePositionQuestion`, which names the zone): two buttons over that zone
  (`PositionChoice.tscn`, the provider's `PositionChoiceScene`): **Attack** centred on the zone's left edge, **Defense**
  on its right edge; their looks are set in the scene, their size is `ButtonScale` (ratio of the zone's width), the room
  above the zone `Gap`.
- Swipe a monster left for Defense Position, right for Attack Position (right on a face-down one Flip Summons).
- Effects: tap the card, press the effect in its details; a Set card: press **Activate** in its details. Xyz Summon:
  open your Extra Deck list, press the monster, press **Xyz Summon** in its details, then tap materials (numbered,
  Confirm). A tribute summon: drop the monster on a zone, then tap the tributes (numbered, Confirm).
- Battle: drag from a monster onto the monster to attack; with no opponent monsters, onto the opponent's **hand**
  (direct attack). Next Phase / End Phase buttons.
- Chain responses: swipe the effect up on the swipe-up picker, **Cancel** to pass; the chain so far is shown above the
  prompt (`YuGiOhSwipeUpPicker`'s `%Chain`, in the prompt band above the row), tapping a link shows the effect it activated,
  without answering. The picker's top is see-through: the opponent's field is enlarged there (`ShowField`, `%FieldFocus`,
  fitted by the picker's Field exports); in the damage step, both fields.
- Declare a card name (`Choosing<CardName>`, e.g. Crossout Designator): the card selection screen, one card per name,
  with its `%Filter` (type to narrow by name; `CardSelectRequest.Filterable`, `YuGiOhCardNameDeclaration`).
- Searches, costs, materials asked by a question: the card selection screen; zones and field cards asked by a
  question: the field selection screen. Tributes and Xyz materials of a summon you started are still tapped on the
  board (numbered, Confirm).

Hololive (`HololiveMulliganStrategy`, `HololiveCheerStrategy`, `HololiveMainPhaseStrategy`, `HololivePerformanceStrategy`):
- Mulligan: "Redraw your hand?" on the **card prompt screen** (`CardPromptScreen`, Hololive's `%CardPrompt`: the hand
  to read, **Redraw | Keep**; the header says whether you go first or second). Then the field selection screen places the center Debut, then the back stage ones, OK. Cheer step: drag the
  cheer from the row onto a member (or tap the member).
- Main: drag from the hand a Debut onto the back stage (**Place**), a member onto the very member to bloom, a back
  stage one included (**Bloom**; the drop knows the card under the finger: `CardDropped.Onto`, `ICardsUnderPointer`),
  a mascot/tool/fan onto the member (**Attach**), any other support onto the board's `SkillActivationArea` (**Play**,
  `InputScope.DropToActivate`), or press its effect in its details; drag a back member onto the collab position
  (**Collab**) or the center (**Baton Pass**, then the cheers to archive). Skills from the card details. Next Phase.
- Card details (`HololiveCardInspector.tscn`, at the top left, across from the Resolution; its size is the root's `CardScale`; on an input screen it keeps that size (shrunk to fit, never enlarged), centred in the
  screen's `DetailsSpace`, through `CardDetailsView.OwnBounds`): the card big
  (`HololiveInspectedCard`, a member in play with its state) with what's attached to it stacked behind; a swipe left or
  right turns the stack and the details show the card in front. A footer inside the card lists the arts, one per row:
  cheer cost icons, name, damage (`HololiveArtsPart`), then the skills as printed (`Skill.Text`, `PrintedSkillText`/`PrintedTextInterpreter`; a skill with no text isn't
  listed; the oshi's Oshi and SP Oshi skills are written in ArC as printed), and last a member's row with its tags at the
  left (`#ReGLOSS`, `TagFormat`) and its baton pass cost at the right end (`HololiveBatonPassPart`); the inspector shows the
  card's cheers at `CheersScale` (smaller than on the board); the footer (`CardDetailsFooter`) is as tall as its rows: the first `RowsInside` (2) sit inside the card, more
  run on below the card's bottom edge; hidden with nothing to show. The old `HololiveCardDetails.tscn` is the
  screens' skill banner.
- Performance (no dragging): tap the center or collab, press an art in its details (one art = one attack); an art
  that reaches several members asks which on the field selection screen (Cancel comes back). Next Phase.
- A member downed: the life card goes as a cheer to a member picked on the field selection screen (drag the life card
  from the row onto it, or tap it; `HololiveLifeCheerStrategy`). An empty center: drag a back stage member onto the
  center (**Center**) or tap it, on the board (`HololiveNewCenterStrategy`).
- Next Phase / Confirm and the hint are in the input provider's `HUD/Controls`.
- Die rolls (ArC's `DieRolled`, both players'): the HUD's `%DiceRoll` (`DiceRollPanel.tscn`, shared, bound in
  `HololiveInputProvider.OnShown`) pops up in step with the board, tumbles through faces, lands on the result, holds,
  hides; the board waits meanwhile.
- Main screen: the Hololive tab lists `HololiveDeckChoice.All` (Hajime hSD05, Sora hSD01, AZKi hSD01; decks in
  `Cards/HololiveDeckFactory.cs`) and the opponents (`HololiveOpponents`: Random by default, or a deck bot named like
  its `HololiveOpponentType`).
- Members on the stage: the card shows its HP (with effects) in `%HP` and the damage on a badge (`DamageBadge`,
  `%Damage`); a rise drops a counter with the added damage onto the badge, then it counts up (`MemberStates` reads
  `HololiveStats.Damage`). A rested back member lies sideways in the back stage line (`LineZone` turns each card by
  its `CardSnapshot.Orientation`, read from ArC's `OrientedGroupSpace`); the line (5 slots, `CardLineStatic.RoomForRested`)
  keeps the room of 5 rested cards, so resting never widens it. Dragging a card over the back stage, the drop regions
  and labels cover only the member under the finger (`ICardsUnderPointer.CardRect`), so it's clear which one blooms.

Weiss Schwarz (`WeissSchwarzMainPhaseStrategy`, `WeissSchwarzClimaxPhaseStrategy`, `WeissSchwarzAttackPhaseStrategy`,
`WeissSchwarzCounterStepPrompt`, `WeissSchwarzCardSelection`):
- Mulligan: the card selection screen with the hand (Hand tag), tap to redraw, OK; the header says first or second.
  Other card picks: stage characters on the field selection screen, the rest on the card selection screen, tagged
  (`WeissSchwarzCardTags.tres`, the provider's `CardTags`). Other Choose/Confirm questions go to the shared prompts.
- Main: drag a character from the hand onto a stage position (**Play**); drag a stage character onto another position
  (**Move**, they swap); events and [ACT] skills from the card details. Next Phase.
- Climax: drag a climax onto the climax zone (**Play**), or Next Phase.
- Counter step: the backups and counter events on the swipe-up picker, Cancel passes.
- Trigger/damage order (`Order`): the card arrange screen (`%CardArrange`).
- Attack: drag from a center character onto the position across from it. With a character there the box splits
  (`InputScope.Aim` with choices, `AimChoicesOverlay.tscn` on the `AimIndicatorLayer`'s `ChoicesScene`): **Side**
  (upper half, label above) | **Front** (lower half, label below); empty: the whole box is **Direct**. The region under
  the finger is yellow. Next Phase.

Vanguard (`VanguardMulliganStrategy`, `VanguardRidePhaseStrategy`, `VanguardMainPhaseStrategy`,
`VanguardAttackPhaseStrategy`, `DefaultVanguardAnswers`, `VanguardGuardPrompt`):
- Mulligan: the **card selection screen** with the hand (Hand tag): tap the cards to redraw (numbered), OK. The header
  says whether you go first or second (`PromptHeader`'s `%TurnOrder`, `GameInput.GoesFirst`).
- Ride: drag a card that can ride onto the vanguard (**Ride**); Next Phase not to ride.
- Main: drag from the hand onto a rear-guard circle to call (**Call**, overcall allowed); drag a rear-guard onto the
  other circle of its column to move it (**Move**, the card follows the finger); [ACT] skills from the card details.
- Attack: drag from a front-row unit to a target; boost by dragging from the back-row unit over the unit in front
  (line to the boosted unit first), then to the target. Targets show three arrows.
- Guard: the **guard screen** (`VanguardGuardScreen`): the battle on top (attacker, its power and critical, against
  your overall power), one grid of the hand cards that can guard (Hand tag, shield shown) and the front rear-guards
  that can intercept (Intercept tag); tap to pick (numbered) and see details; your overall power previews the picked
  shields; **Guard** answers, **No Guard** passes. Nothing moves in ArC until Guard.
- Cards from the soul, drop zone, deck (searches, superior call), damage zone (heal) or hand, or from several places
  at once: the **card selection screen** (`CardSelectScreen`): each card tagged with where it is; a tap picks the card
  (numbered, outlined) and shows its details, a tap again drops it; once the most are picked the others are tinted and
  a tap only shows details; OK once the count fits; Cancel when optional.
- Counter blast / counter charge: the card selection screen with the damage; picked cards show how they'll face
  (counter blast: face down; counter charge: the face-down cards, the picked ones face up); OK when exactly enough.
- Trigger power / critical / stand: the **trigger screen** (`VanguardTriggerSelectScreen`, the field screen with the
  battle and the revealed trigger on top): tap a unit to pick it (numbered), the battle previews what it would do
  (power or critical to the attacker, power to the defender), tap another to move the pick, OK answers.
- Skill targets, units picked by circle: the **field selection screen** (`FieldSelectScreen`) enlarges the
  play area holding the circles (the opponent's cards turned to face you), tap highlighted circles (a tap that selects
  doesn't open details; other taps show details at the top); several are numbered, then OK; Cancel when optional.
  Swipe down to see the whole board.
- Superior call: pick the cards from the deck, then on the field selection screen tap a highlighted circle to place
  the leftmost card of the row there, or drag any row card onto a circle; tap a placed card to take it back; OK.
- Long press a vanguard: its soul list. Drive/damage checks and the opponent's guards pause briefly to be read.
- Layout: the phase shows in the turn player's play area, between the (hidden) extra circles; the hint sits under
  your phase label; Next Phase and Confirm share the place left of the guardian circle.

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
