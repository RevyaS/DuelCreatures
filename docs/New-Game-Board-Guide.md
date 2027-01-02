# Building a board for a new game on ArC

How to show an ArC game in Godot and let a human play it, using what YuGiOh and Vanguard use today. Each step names
the files to copy from. The last section lists what is redundant or duplicated, found while writing this.

What you write per game, and what is shared:

| Layer | You write (per game) | Shared (already there) |
|-------|----------------------|------------------------|
| ArC | the game: zones as properties, moves through `Move`/`PublishMoved`, in-place changes through `Turn`, move reasons, rules (`Can…`/`Validate…`), a `…SessionBuilder` | `CardsMovedEvent`, `CardTurnedEvent`, `PlayAreaBase.ZonesByName`, `EventBus.Settled`, `PhaseStarted` |
| Look | a style resource (card scene, art folder, sleeves), face parts, move timings and sounds, which move reason animates how | `CardGameStyle`, `CardStyles`, `Card` + `CardFaceText`/`CardFacePanel`, `PresentationConfig`, `Presenter`, `CardFlightLayer`, `SfxBus`/`SfxPlayer` |
| Board | a play area scene, a board scene, a small board script | zone scenes, `ArcDriver` (moves, clicks, desync check; `BoardBinder` binds, `ShownZones` looks up, `MoveRules` picks animations), `DropChoicesOverlay` |
| Extras | game-specific extensions (stats, shields, battle lines, life points) | `PhaseLabel`, `TurnNumberLabel`, `ZoneLinesLayer`, `IBindable`/`DependOn` |
| Details | a details scene from parts, maybe a stat part or two | `CardDetailsView` + parts, `IActivationGate`, `CardDetailsOverlay` |
| Input | input context, phase and question strategies, input provider, HUD scene | `InputProvider`, `GameInput`, `QuestionStrategy`, `InputBoard`, `InputScope`, gestures, `InputViews`, `Prompts` |
| Session | the session scene script | `SessionLoop` |

---

## Component rules

The goal: reusable components, so making a game is only defining its components, and they connect to ArC by themselves.

### Kinds of components

| Kind | What it is |
|------|------------|
| Visual | Only looks, no logic |
| Input | No logic; only signals that an input was made |
| Composite | Combines visuals and inputs |
| Container | A composite that shows items. Its items may be set once or follow data; its room may be a fixed number of items (more is an error, never a broken layout) or any number (it handles how they fit) |
| Bound composite | A composite bound to game logic: ArC drives it |
| View | A fixed scene combining any of the above, usually a pop-up; it never replaces the main Godot scene |
| Screen | The main Godot scene. Built like a View, but never a child of another component |

A name says its kind: `...View` for a pop-up (`CardSelectView`), `...Screen` for a main scene (`GameSessionScreen`),
`...Display` for looks only (`CardTagDisplay`). The board's own parts keep `View` for what they show of the game: `ZoneView`,
`PlayAreaView`, `BoardView`.

### Composition or inheritance

Use composition as much as possible, unless one of these applies:

1. **The same view logic with parts that differ: inheritance.** E.g. each game's cards and card details: different
   stats and layout, one base class.
2. **A screen with variations that must keep the same screen logic: inheritance.**
3. **Where the data comes from: inheritance.** The base is for any data; a specific source, like ArC, is a subclass whose
   data can't be changed from outside. E.g. `CardHolder`, with `CardDisplay` (shows what it's given) and `ZoneView` (only
   its ArC zone). `CardArea`/`CardSlot` (one card) and `CardVerticalStack`/`StackZone` (a pile) are split the same way.

**Room and data updates are never subclasses.** They're part of the one component: `CardLine.MaxCards` is its room, and
data that changes is shown by calling `Show` again.

**A card is only looks.** Presses go through it, so what shows it never has to switch its input off. What wants presses on
the card itself puts a `CardInput` on it: `CardContainer.TakesPresses` does, as card lines and the card list use it. What
takes the presses itself (`CardSlot`, `TappableCard`) needs nothing.

**One card to press outside the board is a `TappableCard`**, of any game: tap, long press, flicks, drag. What's over it
(a count, a pick number, a tag) is put in its `Overlays`, in a scene of its own: `BadgedCard`, `SelectableCard`,
`CardChoiceOption`. In the editor they show a blank card, so their settings can be judged without a game.

**A different look is another scene, not a subclass.** `CardBox` and `UnitCircleZone` are scenes of `CardSlot`: a square
container, art under the card, their own target marks.

---

## 0. ArC: what the game must give the view

The zone views only ever see `CardsMovedEvent`, `CardTurnedEvent` and `DeckShuffledEvent`. Everything below depends on these being
complete. The rest of the client also needs typed `EventBus.Subscribe<T>` and `Settled`, and who goes first
(`TurnOrderCoinFlippedEvent`, `GoFirstQuestion`, `StartingPlayer`).

- **Zones are public properties.** Each player's zones are properties of the play area (`ZonesByName` finds them by
  reflection). Zones both players share are properties of the board (`YuGiOhBoardView.ExtraMonsterZone1`,
  `VanguardBoard.GuardZone`). Zones held by other zones (XYZ materials, the soul) go in `NestedZones` or are
  listed as hidden when binding (step 3).
- **Every move goes through `PlayAreaBase.Move`** (or `PublishMoved` for moves it can't express, like a ride or a
  swap), with a **move reason record** per kind of move (`YuGiOhMoveReasons.cs`, `VanguardMoveReasons.cs`).
- **Every in-place change goes through `PlayAreaBase.Turn`** (face up/down, rest/stand, Defense Position). Never set
  `Orientation` or `Facing` directly in game code.
- **Rules are queries.** Every `Validate…` has a `Can…`, and anything the UI must offer has a query listing it
  (`YuGiOhGameRules.Choices.cs`: `UsableHandSkills`, `CanNormalSummonNow`, …). Prompts filter with these; they
  never decide legality themselves.
- **A session builder** (`YuGiOhSessionBuilder`, `VanguardSessionBuilder`): `Player1(profile, services => input)`.
- **Prove it:** copy `ArC.CardGames.Tests/VanguardTests/VanguardViewEventCompletenessTests.cs`. It plays bot games
  and rebuilds every zone from the two events alone (`EventOnlyBoard`). That test passing means the board can't
  drift.

## 1. Look: cards, sleeves, moves, sounds

**The game's style** (copy `Games/YuGiOh/YuGiOhStyle.tres`), one `CardGameStyle` resource edited in the inspector:

- `Id`: the game's key in a profile (keep it once players have profiles);
- `CardScene`: how a card looks in game (empty: the base card, art only);
- `ArtFolder`: where the art is, one `.png` per card named after it without spaces and punctuation
  (`BlasterBlade.png`). Divide it into folders in any way, at any time: only the file name counts, so each may be used once
  per game. The aim is at most 99 items in a folder and 5 folders deep (`Assets/Cards/Vanguard/Kagero/TD02/`).
  Different cards that share a name (Vanguard's V cards) also have the number in the file name
  (`AsuraKaiserVBT01012.png`): give `CardStyles.Register` the card's number. Art without a number is used by any card of
  that name that has none of its own;
- `DefaultSleeve`, and `Sleeves`: the others a player may pick (sleeves are `ColorSleeveInfo` or
  `TextureSleeveInfo` resources, e.g. in `Games/<Game>/Sleeves/`).

Then add the game in `Games/CardGames.cs`: `CardStyles.Register<MyCard>("res://Games/MyGame/MyGameStyle.tres")`.
Every card of that type (and its subtypes) then uses that scene, folder and sleeves.

**The card scene** (copy `Games/YuGiOh/Cards/YuGiOhCard.tscn`): inherit `Games/Shared/Cards/Card.tscn` and place
the face texts anywhere under it: Labels with the shared `CardFaceText` script (`Prefix`/`Suffix` around the value;
no value hides it) and a unique name each. The card's script (a `Card` subclass, like `YuGiOhCardComponent`) binds
them all: it finds them in `FindNodes` (`GetNode<CardFaceText>("%Attack")`, calling `base.FindNodes()` first) and
fills them in `ShowFace(card)` (`Attack.Show(monster?.Attack)`; a prefix for this card only as a
second value), pictures the same way with `CardFaceIcon`. No script per text. Put texts in a `CardFacePanel` to hide their background when
none has a value (a spell's ATK bar). Parts show only face up. A card with values that change in game (Vanguard's
power) keeps them on its script too (`VanguardCardComponent`).

**Sleeves on a board:** the board's `Show(session, presenter, sleeves)` calls `driver.UseSleeves(sleeves)`. The
session passes `DataManager.Sleeves.ForBoard<MyCard>()` (the player's pick, the default for the opponent); a debug
scene passes `BoardSleeves.Defaults<MyCard>()`. A player picks with `DataManager.Sleeves.Choose<MyCard>(sleeve)`
(one of the style's `SleeveChoices`), saved in their profile.

**Moves and sounds:** a `GamePresentation` subclass (copy `Games/WeissSchwarz/WeissSchwarzPresentation.cs`, or
`Games/Vanguard/VanguardPresentation.cs` for a full one), returned by the board's `Presentation` override; the board
registers it and applies it. Override what the game has:

- `Moves`: `CardMove`s with their `Transition`s; `SfxStreams`: `SfxCue`s with their files; `SfxBalance`: a volume
  ratio per cue (0 silent, 1 as recorded, 2 twice as loud); `SfxSpacings`: how close a burst of one cue may play. Draw and shuffle are `CommonSfx` (streams in
  `Assets/Sfx/Shared/`); a game may map them to its own files in its `SfxStreams`.
- Sounds of the game's events, all in one list: override `Sounds(BoardSounds)` (default `sounds.Common()`: draw,
  shuffle) with `sounds.Common().On<TEvent>(cue, when, where)`, as `VanguardPresentation` does. Only
  the player's own aim plays sounds from its code; a HUD button's sound goes in `ButtonSounds`, a prompt's OK and Cancel in `PromptSounds`.
  A sound without a file is reported once, as a warning.
- `ShowMoves(MoveRules moves)`: `moves.Animate<Called>(Moves.ToUnitCircle)
  .Sound<Called>(Sfx.Call)` for each move reason, and `.Hold<CheckTopCardRequest>(seconds, sides)` for moves to read
  before the game goes on. The most specific registered reason type wins. A reason that moves cards to several places
  (a request or procedure being resolved) is told apart by its zones: `.Animate<VanguardBattle, GuardZone, DropZone>(…)`,
  checked first. Moves to the hand and the deck have defaults.
- A copy of a card animated above the board is a `StandIn`, held with `using`: it hides the card meanwhile, and gives it back
  even when the animation fails.
- A move with more to it than a flight (shown on the way, waiting for other cards): give its `CardMove` a path,
  `presenter.UsePath(move, flight => …)` (`CardPath`, `CardFlight`), moving `flight.Copy` with `CardFlightLayer.Travel` and
  `PlayPoses` (`CardPose`, `PoseFrames`). Animations not tied to a move (an activation) are presented from the game's
  events. Keep how it looks apart from when it plays, so the animation sandbox can play it too: `YuGiOhEffects` (how) and
  `YuGiOhActivations` (when).
- Timings and keyframes stay in C#, written like CSS. Try them in the animation sandbox (step 5).

## 2. Play area scene

Copy `Games/YuGiOh/Board/YuGiOhPlayAreaComponent.tscn` or `Games/Vanguard/Board/VanguardPlayAreaView.tscn`.
The colours of what can be clicked are every zone's `ZoneLook.tres`; give a zone its own only to make it differ.

- **One unique node (`%Name`) per zone property, named exactly like the property.** A misspelt name or a missing
  node fails at startup with a list of every problem (`BindingException`).
- **Pick the zone scene by what the zone is** (`Games/Shared/Board/Zones/`):

| Zone | Scene | Notes |
|------|-------|-------|
| One card, never sideways (trigger zone, spell & trap zone) | `CardSlot` | Sideways is a loud error, on purpose (`AllowsSideways` off) |
| One card that can lie sideways (unit circle, monster zone) | `CardBox` | A `CardSlot` in a square, so resting doesn't change the layout |
| A row of cards (hand, damage zone, back stage, life, stock) | `ZoneView` | Cards may rest; `Inspectable` lists it on press. A hand usually goes on the board, not in the area |
| A pile (deck, drop zone, graveyard) | `StackZone` | `ShowCount` (`CountPlace`: the middle or the top right corner), `Inspectable` |

- **A `ZoneView`'s layout is on its `Cards` child** (turn on *Editable Children*): `CardScale`, `Spacing`, `Alignment`,
  `ShowCount`, `MaxCards`. `MaxCards` 0 takes any number, overlapping them to fit the zone's width, so give
  the zone a width. A number always keeps the room of that many; a zone still holding more when a phase starts is
  reported as an error, so set it only when the game's rules have that limit.
- **ArC says which zones are hidden**: an `IHiddenZone` (a deck, a stock) shows its backs to both players, an `IPrivateZone`
  (a hand) only to the opponent. A card face up in a hidden pile (Vanguard's G zone) does show, and is all the other player's list of
  that pile has. Nothing to set in the scene. To debug, tick `AlwaysShowCards` on the `ZoneView` or
  `StackZone`; the bot sessions (`DebugBoardRunner`) show both hands unless `ShowHands` is off.
- **Only ArC changes a zone's cards.** A prompt shows cards that aren't there yet with `Preview` (`ZoneView`, `CardSlot`),
  until `Resync`.
  For cards that aren't in an ArC zone use `CardDisplay` (`Games/Shared/Zones/`): the same row, showing what `Show` is given.
- **A zone that needs its own look** is a scene of its own using one of these scripts, with the extra art as a child
  (`UnitCircleZone.tscn`: a `CardSlot` with a `UnitCircleArt`). A node named `%TargetMark` in it shows while it's targeted.
- **Leave the mouse filters alone.** When the game's screen opens, everything on the board that doesn't take input ignores
  the mouse (`BoardMouse`), so a spacer or art over a zone never blocks it. Zones, buttons, scroll containers and controls
  with a `GestureDetector` or their own `_GuiInput` keep theirs. The HUD's and the prompts' filters are still their own.
- **The scene's root has `PlayAreaView`** (`Games/Shared/Board/PlayAreaView.cs`; any Control root, e.g. a
  MarginContainer). Vanguard's subclass, `VanguardPlayAreaView`, also flips its circles' icons.

### Placing things in a play area (life points, labels, counters)

A play area scene is used twice: as `%Player1Area` near you, and as `%Player2Area`, which the board turns 180° so it
faces the other player. Anything you put in the scene appears on both sides, so it must work for both.

1. **Put the node anywhere in the play area scene.** It doesn't need a unique name or a path.
2. **If it shows something about the play area** (life points, a deck count), give it a script implementing
   `IBindable<TPlayArea>` (like `LifePoints : IBindable<YuGiOhPlayArea>`). The driver binds every such node in
   the scene to that side's play area when the board is shown; nothing is wired by hand. If it shows something about
   the whole game instead (the phase), use `IBindable<GameSession>`; the board's `BindAll` binds it.
3. **If it must read upright from its own side** (any text, a pile's count), wrap it in a `QuarterTurnContainer` and
   tick **Faces Owner**. On the far side that container turns half around, so player 2's text reads the right way
   up for player 2 (and upside down for you, as on a real table). Leave it unticked for things that should turn with
   the board (cards, circles).
4. **Mark the far side once, on the board:** select `%Player2Area` in the board scene and tick **Flipped
   Appearance** on its `PlayAreaView`. Rotate that instance 180° with the pivot at its centre (as now). Player 1's
   instance stays unticked.
5. **Only on one player's turn?** `PhaseLabel` with **Only On Its Areas Turn** shows only in the play area of the
   player whose turn it is.

What not to do: don't bind such nodes by hand in the board script (they'd be bound twice), and don't rotate a label
yourself (the far side's rotation is set for you).

A pile with too little room can stand tilted, partly off the screen, in a `TiltedContainer`; a status bar then has its
count, and a button that presses it (YuGiOh's piles and `YuGiOhStatusBar`). A button can also list a zone's cards itself
(`ICardLister`, as in `VanguardStatusBar`). `IsSpent` in the input provider says which listed cards are dark.

`YuGiOhBoardView.tscn` ticks Flipped Appearance on `Player2Area`.

## 3. Board scene and script

Copy `Games/YuGiOh/YuGiOhBoardView.tscn` or `Games/Vanguard/Board/VanguardBoardView.tscn`. The script derives from
`BoardView<TSession, TPlayArea>` (`Games/Shared/Board/BoardView.cs`), which does `Show` for every game (hands, zones by
name, sleeves, start) and provides the `PresentationContext` and the `ArcDriver`. The game overrides `BoardOf` (the
session's board), and if needed `HiddenZones` (zones nothing shows) and `Configure` (move animations, `BindAll`); a
game whose components need the session adds `IProvide<TSession>` from `Session` (see `VanguardBoardView`).

- **Nodes:**
  - `%Player1Area` and `%Player2Area`, the play area scene twice; turn player 2's area 180° with a pivot.
  - Shared zones as unique nodes named after the board's properties (`%GuardZone`).
  - `%PlayerHand` and `%OppHand`. A hand that covers part of the board goes in a `FoldingHand` (Vanguard's do): it folds into a flat fan
	along the edge. `AlwaysFolded` and `FarSide` are for the opponent's.
  - `%SfxPlayer`.
  - Every play area has a `Resolution` zone (ability cards resolving with no zone to go to). One `CardSlot` named
	`%Resolution` in the input provider's HUD shows both players' (`ArcDriver.BindShared`); it's hidden while empty.
	It and the core's `CheckZone` (top card checks in a game without a check zone of its own) are optional: a board
	without a view for one binds without it, and the driver throws on the first card moved there, naming the node to add.
- **Script:** one method, called once the game has started:

```csharp
public ArcDriver Show(MyGameSession session, Presenter presenter)
{
	var board = session.Game.Board;
	var driver = new ArcDriver(session.EventBus, presenter, Sfx);
	driver.Bind(PlayerHand, board.Player1Area.Hand, BoardSide.Player);   // views outside the naming convention
	driver.Bind(OppHand, board.Player2Area.Hand, BoardSide.Opponent);
	driver.BindBoard(this, board, area => [ area.Soul ]);               // the rest by name; zones nothing shows
	driver.BindAll<GameSession>(this, session);                          // session components (step 4)
	Presentation.ShowMoves(driver.Moves);                                // step 1
	driver.Start();                                                      // fails listing every binding problem
	return driver;
}
```

- **Zones the game adds as it goes** (Vanguard's Accel circles): keep hidden slots for them in the play area scene, without unique names, and
  bind each when it's added with `driver.BindAdded(view, zone, side)`, before a card moves there (see `ImaginaryGifts`).
- **What it can provide its components** (`IProvide<T>`, found with `DependOn<T>()`): the session, a
  `PresentationContext`, the `ArcDriver`. Every board provides the last two to what's in it, and the shared `InputProvider`
  the same `PresentationContext` to what's beside the board (the HUD). Don't make one yourself: `ArcDriver.ContextFor` does.

## 4. Extensions and components

These are scripts placed in the scenes. Binding finds them; nothing wires them by hand.

| Kind | Where | Implements | Example |
|------|-------|-----------|---------|
| Zone extension | Child of a zone view | `IBindable<TZone>` | `GuardianShields` |
| Play area component | Anywhere in the play area scene | `IBindable<TPlayArea>` | `LifePoints` (see "Placing things in a play area") |
| Session component | Anywhere under the board or HUD | `IBindable<GameSession>` or `IBindable<MySession>` | `PhaseLabel`, `TurnNumberLabel`, `PhaseBanner`, `BattleLines` |

- Values with no event of their own (stats with continuous effects, life points) use `SettledReading.Of(eventBus,
  presentation, read, show)`: it reads each time the game settles and shows in step with the animations. Say only what to
  read and how to show it, and keep it in a `WhileInTree`, which ends it when the node leaves. A plain number can go on a `CountingLabel` (`CountTo`).
- A card's stats in play: list them in your presentation's `FieldStats` (`FieldStat.Of(MyStats.Power)`, also `Text`,
  `Icon` and `Badge`). They go in the footer, or at a corner with `.At(StatPlace.TopLeft, overflow: 0.5f)`: half of it outside.
  For a look of its own, a game's slot scene has an inherited `CardStatsOverlay.tscn` (`VanguardStatsOverlay.tscn`).
  Every `CardBox`, or any slot scene with a `CardStatsOverlay` named `%Stats`, then shows them instead of the card, upright and
  coloured when raised or lowered. A face part that must stay on the card (Link arrows) returns false from `IsStat`.
- Attack lines: put a `BattleLines` on the board, with its `IndicatorScene`. It draws every attack of any game, the player's and
  the opponent's (a bot's too), from ArC's `AttackRequest` until the `Battle` is published, once over; a direct attack points at
  the defender's hand. Derive it only for what your attacks have besides: `ReadAlongside` (what shows with it: Vanguard's powers), `SupportersOf` (Vanguard's booster), `Support` (how that shows: its boost arrow), `Aim` (Vanguard's arrows) or `Strike` (YuGiOh's
  lunge). Other lines between zones: derive `ZoneLinesLayer`; `Target(view)` marks a zone until `Clear()`.
- `TurnNumberLabel` shows which turn it is, one on the board.
- `PhaseLabel` shows the phase, one on the board, in `PlayerColor` or `OpponentColor` by whose turn it is.
- A phase reads as its type's name in words, without the game's name (`PhaseNames`). The game's name comes from its session:
  `MyGameSession`'s `MyMainPhase` is "Main Phase".

## 5. Watch it before playing it

To look at one situation without playing up to it, set it up in `DebugBoardRunner/VanguardDebugBoard.cs` (`SetUp`, with ArC's
`BoardEditor`) and run its scene with F6; copy it for another game.

Copy `DebugBoardRunner/VanguardBotSession.tscn/.cs`: two bots play on your board with F6. The scene is the game's input
provider scene as %InputProviderComponent; the script derives from `BotSessionScreen<…>` and only builds the game with a
bot on each side (`Build`) and says its cards' sleeves (`Sleeves`).

- Errors such as `ArcDriver: <zone> doesn't match its zone` come from the debug desync check, which compares every
  view with the game at each settle.
- `LayoutWatch` warns when anything in a play area changes size.

### Animation sandbox

`DebugBoardRunner/AnimationSandbox.tscn` (F6) plays every game's animations without a game, with the code and timings the
board uses. Pick a game, press an effect; set how many cards move, a hidden hand (the opponent's), landing face down, the
speed, and loop. A change in C# needs a build and another run.

- **Listed by themselves:** every move in the presentation's `Moves`, every `PoseFrames` and `Keyframes` property it has,
  and its sounds. So new keyframes can be tried before anything uses them.
- **Written in `SandboxGames`:** the game itself, where each of its moves goes from and to (`Routes`), and effects made of
  several parts (`Effects`), each calling the code the board calls. One named like a move or keyframes replaces it.

### Gacha

`DebugBoardRunner/GachaDebug.tscn` (F6) opens packs of any game's gacha without a profile: pick the game, the set and the hit,
a late hit, or the box's last pack; set the speed. The box is real but never saved.

A game's gacha is an entry in `GachaGames` (rarities, odds, guaranteed hits, sounds) and a yaml per set in its folder under
`Data/GachaSets`, which can also have featured cards and a prize for the box's last pack. The timings every game shares are in
`GachaConfig`; the looks are exported on `PackOpening.tscn`. The main screen's Gacha button
opens the gacha of the open tab's game, and is off for a game without an entry. Pulled cards are kept in the profile per game,
and decks are built only with the cards owned. Add a new game to `PlayerProfiles.trialCardGames`, so that profiles get the cards of its trial decks.

### Component tests

`Tests/Components/` tests each component on real nodes, without a game (gdUnit4, a Debug-only package). Set
`GODOT_BIN` in `Tests/.runsettings` to your Godot .NET executable (or in your own copy, `Tests/local.runsettings`, which
the script below prefers).

**Run only the sections that what you changed affects**, not every test: all of them take about 5 minutes.

```bash
bash Tests/run-component-tests.sh --changed
```

picks them from what isn't committed (`--changed main`: from everything since `main`). To pick them yourself, give
sections or test classes, e.g. `bash Tests/run-component-tests.sh Board Shared`. `--show` first only says how many tests
that is; nothing runs them all.

| Changed | Run |
|---|---|
| `Games/<Game>/`, its `Assets/<Game>/` or bot session | `Vanguard`, `YuGiOh`, `Hololive`, `WeissSchwarz` or `OnePiece` |
| `Games/<Game>/Setup/` | that game and `Decks` |
| `Games/<Game>/Cards/` | that game and `Cards` |
| `Games/<Game>/Board/Zones/` | that game and `Board` |
| `<Game>Presentation.cs` | that game and `Presentation` |
| `Games/Shared/Board/`, `Zones/` | `Board Shared` (and `SharedInput` for `InputProvider`) |
| `Games/Shared/Cards/`, `Data/Resources/` | `Cards Shared` |
| `Games/Shared/HUD/`, `Components/` | `Hud Shared` (and `Cards SharedInput` for `HUD/Prompts/`, `Cards` for the card list) |
| `Games/Shared/Presentation/`, `Audio/`, `Vfx/`, the animation sandbox | `Presentation Shared` |
| `Games/Shared/Input/` | `SharedInput` |
| `Screens/DeckBuilder/`, `Cards/` | `Decks` |
| `Gacha/`, `Screens/Gacha/`, `Data/GachaSets/` | `Gacha` |
| The main screen, `Screens/GameTabs/`, `DataGenerators/`, profiles | `Profiles` |
| Saved data (`Data/MessagePackObjects/`), `PlayerDecks`, `CardPools` | `Decks Gacha Profiles` |
| `ComponentTestBase`, the addon, `project.godot`, the csproj, other autoloads | every test |

A section is a folder of `Tests/Components/`, with the namespace `ComponentTests.<folder>`. `Shared` and `SharedInput` are
test categories instead: tests inside the games' sections that go through the shared code in a real game (stats, battle
lines, animations, layouts; prompts and gestures), so a shared change doesn't need every game's tests. Without the script:

```bash
dotnet test "Duel Creatures.csproj" --no-build --settings Tests/.runsettings --filter "FullyQualifiedName~ComponentTests.Board.|TestCategory=Shared"
```

Build first, and compare the total with what `--show` says: only one run at a time works on a machine, and when two meet,
or Godot doesn't answer, the tests that need Godot are left out and the rest still says "Passed". The script checks both.
Godot may open a window while they run: keep the mouse off it, since the tests tap and drag.

A new or changed component gets its tests there: a `[TestSuite]` with `[RequireGodotRuntime]`, deriving from
`ComponentTestBase`. A test that waits is `async Task`; one that doesn't is `void` (gdUnit4 refuses a `Task` without
`async`). Put it in the section of the code it tests, one section per class: what needs a game's scene goes with that game
(with `[TestCategory("Shared")]` if it tests shared code there). A new game gets a folder with a `<Game>GameTests`, deriving
from `GameTestBase`. Code in a new folder also goes in the table above and in the script's `sections_of`.

## 6. Card details

Copy `Games/YuGiOh/HUD/CardDetails/` or `Games/Vanguard/HUD/CardDetailParts/`.

- A `CardDetailsView` subclass that sets the skill text interpreter, and optionally `HasButton` (which skills get an
  activation button where the card is now).
- A scene built from parts: `CardNamePart`, `SkillTextPart`,
  `GrantedSkillsPart`, `ActivationListPart`, `CardCommandsPart`, `CardAttachmentsPart` (a button listing what's attached to the
  card: the game says what in `AttachedTo`); scroll the skills with a `DragScrollContainer` to
  keep the height fixed. The card's values (grade, ATK, HP, ...) are plain `LabelValueContainer`s with unique names,
  filled by the game's details script in `ShowValues` with `SetValue` (null hides one); a value that needs no label of its own is a plain `Label`, filled with the same `SetValue`.
- Several cards in one details view, in tabs (Vanguard's Unit and Heart): a `CardDetailTabs` named `%Tabs`, and `TabsOf` gives the cards.
- Icons in the skill texts: `SkillTags.tres` has the tags games share (ACT, AUTO, CONT, QUICK, once per turn), given by the details'
  `TextIcons`; a game with its own icons holds it beside them (`VanguardTextIcons`). The pictures are `TextBanner`s (a text on a background that stretches to it) and `NumberBadge`s.
- Put it in the input provider scene under %CardDetails, the `CardDetailsOverlay` that `InputProviderBase.tscn` brings
  (it uses the first `CardDetailsView` under it). Over the board, a tap outside shows the card tapped there
  instead, or closes them, and a drag from a zone goes to the board; untick `ClosesOnPressOutside` when the layout leaves the details a space of their own. How they
  slide in: `SlideTime`, `SlideTransition`, `SlideEase`.
  With no activation gate above it, skills show as text (the deck builder).

## 7. Input

The input provider derives from `InputProvider<TSession, TPlayArea, TBoardView>` (`Games/Shared/Board/`). Its summary lists
the states it goes through (Ready, Following, Shown, Asked), a region each: read that first.
Its scene inherits `Games/Shared/Board/InputProviderBase.tscn` (Scene > New Inherited Scene), which already has what every
game's has: the card flights, the aim line, the HUD with its prompt layer, the zone list, %FieldSelect, %TurnOrderIntro
and %CardDetails. The game adds:
- its own script on the root, and its card tags;
- the board, as the first child, so everything else draws over it;
- %CardSelect (`CardSelectView.tscn` or `CardSelectSheet.tscn`), %SwipeUp and %CardPrompt (`CardPromptView.tscn`) under `HUD/Prompts`;
- its details scene under %CardDetails, and the same scene as `CardDetails` on each input view (also %FieldSelect).
- %CardBubble, under `HUD`, when a tap on a card offers what it can do there (e.g. its attacks): a scene inheriting
  `Games/Shared/HUD/CardBubble.tscn` with detail parts in its %Panel (Hololive's arts, Weiss Schwarz's commands);
- how far a screen enlarges the board (zoom, margins): on that screen's %FieldFocus. For one game, turn on Editable Children on
  its instance of the screen and change it there (Hololive's %FieldSelect).

The base script does the rest: showing the game, card details and zone lists
on taps, the pinned skill, who goes first (the coin flip and ArC's `GoFirstQuestion`), and every question ArC asks. The game says only
what differs:
- `OnShown`: makes its `MyInput`, attaches its own screens;
- `Act(offered, where)`: the phase and window strategies (the default throws, naming the phase);
- `QuestionStrategies()` / `ConfirmationStrategies()`: its own answers to `Choose` and `Confirm`, the most specific first.
  The shared ones (zones, options, skills, buttons, Yes or No) come after them; the first that handles a question answers it;
- `Subscribe` (a chain; sounds go in `BoardView.Sounds`), `HintLabel`, `FieldRoot`, and the prompt texts (exports).

Then copy `Games/Vanguard/Input/` (or `Games/YuGiOh/Input/`) for the strategies: `Strategies/Phases/` has one per phase,
`Strategies/Questions/` one per question of the game's own (e.g. the mulligan).

1. **`MyInput`** (a `GameInput` subclass): what strategies use (the player, play areas, `InputBoard`, the screens), plus the
   game's own screens.
2. **Question strategies**, one per kind of question: `QuestionStrategy<TAsked>` with `Handles` (by the question's purpose) and
   `Answer`. Any kind of zone is asked as `ICardSpace`, any card or card in play as `CardBase`. For cards, end the list with the shared
   ones: `CardByZoneQuestionStrategy` or `FieldCardQuestionStrategy` (cards on the field), then `CardSelectQuestionStrategy`
   (anywhere else, with the game's tags), which takes any cards.
3. **Phase strategies**, one per phase or window, picked in `Act` by `where` (never on `PhaseStarted`: a window opened
   in the middle of a phase asks too). `VanguardRidePhaseStrategy` is the smallest one to copy. Each opens an
   `InputScope` with what the offered requests allow, awaits `scope.Next()`, and returns the matching request:
   - `Drag`/`Drop` with `DropChoice`s (labelled regions on the zone; an empty list: doesn't take this card);
   - `Aim`, or `Aim(…, via, …)` for a boost (no line until a target is under the pointer; the target shows
	 `SetTargeted`: a yellow block on a `CardSlot`, or the zone's own `%TargetMark`);
	 Only a `CardSlot` can be aimed from or swiped (`ITakesGestures`), and cards can't be dragged out of a pile (`IDragsCards`);
   - in a row of several cards (`ZoneView`): `AimCards` (from one card; one card aimed at is a `CardTarget`), `Lift(zone, cards)`,
	 and `DragTogether` (the drag picks up the cards it passes over; `CardDropped.Count`);
   - `Swipe`, `LongPress`, `Cards`/`Zones` taps, `Numbered` for picks;
   - `Button(BoardButton.…)`;
   - `Activatable`/`Commands` for the card details and the bubble (`input.ShowBubble` on a `CardClicked`);
   - `Hint`.
4. **Rules for a strategy:**
   - Return a request ArC offered (`offered.OfType<T>()`, `WhereOf`, `GetSingle`), not one you built: `Expect` throws. Each question offers new
	 objects, so never keep one for later. The one exception is a play offered with its zone open (`play with { To = zone }`):
	 `Expect` takes it.
   - Legality is only "is there an offered request for this?". Read the board for direction and placement, never
	 for permission.
   - Always `using var scope`: disposing it is what switches its drags, highlights and buttons off. A gesture in
	 several steps opens one scope per step, the first disposed before the next.
   - Unknown phases, purposes and gestures throw, naming themselves; a text menu is never the fallback.
5. **A new input view** derives from `InputView` and goes under the `PromptLayer`, found by its `%Name`. Its scene
   inherits `Games/Shared/HUD/Prompts/PromptViewBase.tscn` (the details and hint on top, the bottom panel) and puts its
   own cards and buttons in `Layout/Bottom/Margin/Content`.
6. **Check it in Godot:** only cards with an offered request lift, only the right zones light up, letting go elsewhere
   does nothing, and nothing stays draggable, highlighted or numbered after the answer.
7. **Prompts that collapse, and the pinned skill:** put the prompt panels (card lists, pick lists, the chain view)
   under a `PromptLayer`, with a `ResolvingSkillDetails` holding a second copy of the game's details scene (the base feeds
   it the player's own skills). A panel of your own joins by implementing `ICollapsiblePrompt` (where a swipe down collapses
   the layer, and whether it's showing).
8. **The HUD scene:**
   - **For the strategies:** a `BoardButtonView` per `BoardButton` they offer (set
	 `HideWhenUnavailable` to share a spot), and an `InputHintLabel` if the game says what to do in words (Vanguard doesn't).
   - **Details:** the details scene (step 6).

9. **Pacing:** a question waits until the board has shown what happened, and the game goes on only once its screen is gone
   (`InputProvider`'s Pacing exports). An animation the board waits for is timed with `SteadyTime` (`Play` for a tween, `Wait`), not
   by the tween's or a timer's own clock: the frame an answer comes in is slow, and would skip its start.

## 8. Session scene

The session script derives from `GameSessionScreen<TSession, TPlayArea, TBoardView, TInputProvider>`
(`Games/Shared/Board/GameSessionScreen.cs`). Its scene holds %InputProviderComponent, and %HUD with %GameOverDialog
(`Games/Shared/HUD/GameOverDialog.tscn`) in it. The base builds the game with the human as player 1, follows its
events, starts it, shows it (the provider activates itself on the play areas then), plays it to the end and shows the
result. The game says only who plays and how to play again:

```csharp
protected override MyGameSession Build(IPlayerInput player)
	=> new MySessionBuilder()
		.Player1(new(playerDeck), _ => player)
		.Player2(opponentProfile, services => new MyBot(services.Game.Player2, services.DataQuery, Difficulty))
		.Build().Session;
protected override BoardSleeves SleevesFrom(PlayerSleeves sleeves) => sleeves.ForBoard<MyCard>();
protected override void PlayNextGame() => GUIManager.Get(this).PlayMyGame(playerDeck);
protected override IEnumerable<ChoiceDialog.Choice> DeckChoices() => …;   // each starts a game
```

**Keep a scene script's generic base to few type parameters:** Godot names its script after their full names, and Android
closes the game when that name is over 255 bytes (`ScriptPathLengthTests` checks it).

Optional: `DamageDealt` (the tickets of a lost game), `OnGameStarted` (a test position, with ArC's `BoardEditor`). Add a `PlayMyGame` to
`GUIManager` that opens the session scene and calls its `Initialize`.

**Its tab in the main screen** (`Screens/GameTabs/`): a scene inheriting `GameTab.tscn`, with a button per opponent under
`%Opponent` named like its opponent enum value, and a script deriving from `PickingGameTab<TBuilder, TOpponent>` that says
which game's decks it lists, a random opponent, and how to play (`YuGiOhTab` is the shortest). Add it under `%TabContainer` in
`MainScreen.tscn`; the node's name is the text of the button that opens it.

**Its decks** (`<Game>Decks`, in the game's `Setup/`): a `FactoryDeckGame` that says ArC's `DeckFormat`, the kinds of cards
(`Categories`), what else they can be filtered by (`Filters`), which section a card goes in, the trial decks, and how a saved deck becomes ArC's. Add it to `PlayerDecks`, and
the game's details scene to its style (`CardDetailsScene`): the deck builder then works for it. Look at it with
`DebugBoardRunner/DeckBuilderDebug.tscn`, without a profile. Add its deck factory to `TestDecks` too: the profile editor
(`DataGenerators/ProfileEditor.tscn`) then offers every deck in it, to test with in a saved profile. A deck whose
cards the profile already has in another deck, under any name, is not added again.

## What fails loudly

- **At build time:**
  - a renamed ArC type or property used in code.
- **At startup** (`BindingException`, every problem listed):
  - a zone with no view, or a view whose name matches no zone;
  - a view that can't show its kind of zone (a `CardSlot` on a group);
  - a zone bound twice.
- **When the screen opens**, in debug builds: something that takes presses over the middle of a zone, naming both.
- **While playing:**
  - a sideways card in a `CardSlot`;
  - a desync, in debug builds;
  - a phase, window or question nothing answers;
  - a gesture a scope allowed that its strategy doesn't handle;
  - a missing `BoardButtonView` for a button a scope offers.

---

## Planned

Features and fixes to come, in no order yet. Take an item out once it's done; the numbers stay, so they can be referred to.

### Features

- **P8. Hololive shows an art's damage with its bonus.** The card details show the printed damage, and a member in play none.
- **P9. A table of the effects in play,** opened with a button in every game.
- **P10. Play area themes.** A "playmat" behind the play area, an image or a plain colour; zones (the deck and damage zone too)
  and other parts can have their own effects, background image or colour.
- **P11. More ways to show a card being activated.** YuGiOh has one; see also "Animations" in Debt: each game gets its own variation.
- **P12. Icons on the buttons that activate a skill,** which are plain labels.
- **P13. Vanguard art and sounds not used yet,** in `Assets/Vanguard/Unused` (move a file out of there once it is used): the
  slide arrow and others; sounds for a guard that holds, a heal trigger that heals nothing, a power going down, restraint,
  the last attack, cut-ins, emotes and a timer. The sentinel's shield could also show when guarding.
- **P14. YuGiOh sounds still missing.** An activation and a negation have no file yet (`YuGiOhPresentation.SfxStreams`). Normal, Special,
  Fusion and Flip Summons, Sets, attacks, life points and destroyed cards are silent. The files are in `Assets/YuGiOh/Sfx`, most by code name.

---

## Debt

Known gaps, left for later. Take an item out once it's done.

### Components

Not reviewed yet: how the assets other than card art are organized.

### Texts of the input strategies

The hints and questions of the input strategies (their `Text` classes, `public static string`, in every game) are not
final. Once they are, they become exported texts in a resource per game, like the card tags, so they can be edited and
translated. Until then, leave them where they are.

### Reference or value checks

ArC's cards, zones, players, requests and skills now compare by reference, also with `==` and `Contains`. Compare them
with `IsSame` and `ContainsSame`, which only compile for types that can be the same.

A strategy knows which request its gesture means and picks it from what ArC offers (`ActionChoice`): `WhereOf`, `Contains`
and `GetSingle` take a request type and a lambda on its card and zone, e.g.
`offered.GetSingle<PlayUnitRequest>(play => play.Card.IsSame(card) && play.To.IsSame(to))`. Where a card is: `FindZoneOf`, of a
play area or the whole board. Whose play area it is: `session.IsPlayAreaOf`.

Keep `ReferenceEqualityComparer.Instance` on a `Dictionary`, `HashSet` or `Distinct` of zones, play areas or procedures: their
hash code still follows their state. Views, nodes and drop choices are the client's own, so ArC has no part in those.

### Animations

1. **Vanguard, Weiss Schwarz and Hololive show no activation.** Each game gets its own variation of it, like YuGiOh's
   (`YuGiOhEffects`), not a shared one. Vanguard's is already thought out by the user.
2. **How Weiss Schwarz attacks is under scrutiny:** the player drags onto the position across, a box splits Side and Front,
   and an empty position is a Direct Attack. No attack line is drawn; decide how it should work before adding `BattleLines`.
3. **Hololive's moves all use the default timing** (only attaching a cheer has its own animation) and it has no sounds of its own.

### Sounds

1. **Next Phase sounds the same in every phase, and only in Vanguard** (`GamePresentation.ButtonSounds`). It may need a
   sound per phase.

### Mouse filters (`BoardMouse`)

- **The HUD and the prompts still set their own mouse filters.** Only the board and the layout around it get theirs by
  themselves. Some of the others cover the board on purpose (a prompt's background), so they first need a way to say which
  do; until then a spacer in the HUD can still block a zone.
- **Pressing outside a prompt to close it is to be discussed:** an empty area over the whole screen takes the press, and each
  prompt does it its own way. Whether the press also reaches what's under it differs too.
- **Only the middle of a zone is checked for something covering it.** One covered at its edge isn't reported. Checking more
  points would also report overlaps that are meant, e.g. a hand over the edge of a zone.
- **Controls added while playing are missed.** The filters are set, and the zones checked, once: when the screen opens. What
  code adds to the board later has to ignore the mouse itself.

---

## Redundancy review

These were found by building Vanguard after YuGiOh. They're ordered by how much a new game would save.

### Worth merging

9. **Two line layers:** `AimIndicatorLayer` (the line while aiming) and `ZoneLinesLayer` (battle lines) both
   instantiate and place `AttackIndicator`s. One layer with "temporary" and "until cleared" lines would do both.

### Worth deciding

11. **Card details placement** differs (in the HUD for YuGiOh, an overlay for Vanguard). It's a layout choice, but
	`CardDetailsOverlay` could be the default so a game needs no decision.
