# Building a board for a new game on ArC

How to show an ArC game in Godot and let a human play it, using what YuGiOh and Vanguard use today. Each step names
the files to copy from. The last section lists what is redundant or duplicated, found while writing this.

What you write per game, and what is shared:

| Layer | You write (per game) | Shared (already there) |
|-------|----------------------|------------------------|
| ArC | the game: zones as properties, moves through `Move`/`PublishMoved`, in-place changes through `Turn`, move reasons, rules (`Can…`/`Validate…`), a `…SessionBuilder` | `CardsMoved`, `CardTurned`, `PlayAreaBase.ZonesByName`, `EventBus.Settled`, `PhaseStarted` |
| Look | a style resource (card scene, art folder, sleeves), face parts, move timings and sounds, which move reason animates how | `CardGameStyle`, `CardStyles`, `Card` + `CardFaceText`/`CardFacePanel`, `PresentationConfig`, `Presenter`, `CardFlightLayer`, `SfxBus`/`SfxPlayer` |
| Board | a play area scene, a board scene, a small board script | zone scenes, `ArcDriver` (moves, clicks, desync check; `BoardBinder` binds, `ShownZones` looks up, `MoveRules` picks animations), `DropChoicesOverlay` |
| Extras | game-specific extensions (stats, shields, battle lines, life points) | `PhaseLabel`, `TurnLabel`, `ZoneLinesLayer`, `IBindable`/`DependOn` |
| Details | a details scene from parts, maybe a stat part or two | `CardDetailsView` + parts, `IActivationGate`, `CardDetailsOverlay` |
| Input | input context, choices, phase strategies, input provider, HUD scene | `InputProvider`/`GameInputProvider`, `GameInput`, `GameChoices`, `InputBoard`, `InputScope`, gestures, `InputScreens`, `Prompts` |
| Session | the session scene script | `SessionLoop` |

---

## 0. ArC: what the game must give the view

The zone views only ever see `CardsMoved`, `CardTurned` and `DeckShuffledEvent`. Everything below depends on these being
complete. The rest of the client also needs typed `EventBus.Subscribe<T>` and `Settled`, and who goes first
(`TurnOrderCoinFlipped`, `GoFirstQuestion`, `StartingPlayer`).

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
  (`res://Assets/Cards/<Game>/BlasterBlade.png`);
- `DefaultSleeve`, and `Sleeves`: the others a player may pick (sleeves are `ColorSleeveInfo` or
  `TextureSleeveInfo` resources, e.g. in `Games/<Game>/Sleeves/`).

Then add the game in `Games/CardGames.cs`: `CardStyles.Register<MyCard>("res://Games/MyGame/MyGameStyle.tres")`.
Every card of that type (and its subtypes) then uses that scene, folder and sleeves.

**The card scene** (copy `Games/YuGiOh/Cards/YuGiOhCard.tscn`): inherit `Games/Shared/Cards/Card.tscn` and place
the face texts anywhere under it: Labels with the shared `CardFaceText` script (`Prefix`/`Suffix` around the value;
no value hides it) and a unique name each. The card's script (a `Card` subclass, like `YuGiOhCardComponent`) binds
them all: it finds them in `FindNodes` (`GetNode<CardFaceText>("%Attack")`, calling `base.FindNodes()` first) and
fills them in `ShowFace(card)` (`Attack.Show(monster?.Attack)`; a prefix for this card only, e.g. a Rank:
`Level.Show(xyz.Rank, RankPrefix)`). No script per text. Put texts in a `CardFacePanel` to hide their background when
none has a value (a spell's ATK bar). Parts show only face up. A card with values that change in game (Vanguard's
power) keeps them on its script too (`VanguardCardComponent`).

**Sleeves on a board:** the board's `Show(session, presenter, sleeves)` calls `driver.UseSleeves(sleeves)`. The
session passes `DataManager.BoardSleevesFor<MyCard>()` (the player's pick, the default for the opponent); a debug
scene passes `BoardSleeves.Defaults<MyCard>()`. A player picks with `DataManager.ChooseSleeve<MyCard>(sleeve)`
(one of the style's `SleeveChoices`), saved in their profile.

**Moves and sounds:** a `GamePresentation` subclass (copy `Games/WeissSchwarz/WeissSchwarzPresentation.cs`, or
`Games/Vanguard/VanguardPresentation.cs` for a full one), returned by the board's `Presentation` override; the board
registers it and applies it. Override what the game has:

- `Moves`: `CardMove`s with their `Transition`s; `SfxStreams`: `SfxCue`s with their files; `SfxBalance`: a volume
  ratio per cue (0 silent, 1 as recorded, 2 twice as loud); `SfxSpacings`: how close a burst of one cue may play. Draw and shuffle are `CommonSfx` (streams in
  `Assets/Shared/Sfx/`, registered by `BoardView`); a game may map them to its own files in its `SfxStreams`.
- Sounds of the game's events, all in one list: override `Sounds(BoardSounds)` (default `sounds.Common()`: draw,
  shuffle) with `sounds.Common().On<TEvent>(cue, when, where)`, as `VanguardPresentation` does. Only
  the player's own input (a button, an aim) plays sounds from its code.
- `ShowMoves(MoveRules moves)`: `moves.Animate<Called>(Moves.ToUnitCircle)
  .Sound<Called>(Sfx.Call)` for each move reason, and `.Hold<CheckTopCardRequest>(seconds, sides)` for moves to read
  before the game goes on. The most specific registered reason type wins. A reason that moves cards to several places
  (a request or procedure being resolved) is told apart by its zones: `.Animate<VanguardBattle, GuardZone, DropZone>(…)`,
  checked first. Moves to the hand and the deck have defaults.
- A move with more to it than a flight (shown on the way, waiting for other cards): give its `CardMove` a path,
  `presenter.UsePath(move, flight => …)` (`CardPath`, `CardFlight`), moving `flight.Copy` with `CardFlightLayer.Travel` and
  `PlayPoses` (`CardPose`, `PoseFrames`). Animations not tied to a move (an activation) are presented from the game's
  events, on a copy (`CardFlightLayer.CreateCopy`) with the card's node hidden meanwhile. See `YuGiOhActivations`.

## 2. Play area scene

Copy `Games/YuGiOh/Board/YuGiOhPlayAreaComponent.tscn` or `Games/Vanguard/Board/VanguardPlayAreaView.tscn`.

- **One unique node (`%Name`) per zone property, named exactly like the property.** A misspelt name or a missing
  node fails at startup with a list of every problem (`BindingException`).
- **Pick the zone scene by what the zone is** (`Games/Shared/Board/Zones/`):

| Zone | Scene | Notes |
|------|-------|-------|
| One card, never sideways (trigger zone, spell & trap zone) | `CardSlot` | Sideways is a loud error, on purpose |
| One card that can lie sideways (unit circle, monster zone) | `CardBox` | Square, so resting doesn't change the layout |
| A row of a fixed number of slots (damage zone, guardian circle, banish row) | `CardLineStaticBound` | `MaxCards` slots, cards may rest; `Inspectable` lists it on press |
| A row of any number of cards (a life pile) | `CardLineDynamicBound` | Overlaps when full, cards never rest; `HideCards` |
| A hand | `HandZone` | A `CardLineDynamicBound` that draws from the deck; `HideCards` for the opponent's; usually on the board, not in the area |
| A pile (deck, drop zone, graveyard) | `StackZone` | `HideCards` for a deck, `ShowCount`, `Inspectable` |

- **`Bound` at the end of a name** means the ArC version of a layout-only component (`CardLineStatic`, `CardLineDynamic`).
- **A zone that needs its own look** subclasses one of these (`UnitCircleZone : CardBox`, circle art under the card).
- **The scene's root has `PlayAreaView`** (`Games/Shared/Board/PlayAreaView.cs`; any Control root, e.g. a
  MarginContainer). Vanguard's subclass, `VanguardPlayAreaView`, also flips its circles' icons.

### Placing things in a play area (life points, labels, counters)

A play area scene is used twice: as `%Player1Area` near you, and as `%Player2Area`, which the board turns 180° so it
faces the other player. Anything you put in the scene appears on both sides, so it must work for both.

1. **Put the node anywhere in the play area scene.** It doesn't need a unique name or a path.
2. **If it shows something about the play area** (life points, a deck count), give it a script implementing
   `IBindable<TPlayArea>` (like `LifePointsLabel : IBindable<YuGiOhPlayArea>`). The driver binds every such node in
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

Example (YuGiOh): `VBoxContainer/FacingOwner` (a `QuarterTurnContainer`, Faces Owner ticked) holds a
`MarginContainer` with `%LifePoints` (`LifePointsLabel`) and `PlayerPhaseLabel` (`PhaseLabel`, Only On Its Areas
Turn). `YuGiOhBoardView.tscn` ticks Flipped Appearance on `Player2Area`.

## 3. Board scene and script

Copy `Games/YuGiOh/YuGiOhBoardView.tscn` or `Games/Vanguard/Board/VanguardBoardView.tscn`. The script derives from
`BoardView<TSession, TPlayArea>` (`Games/Shared/Board/BoardView.cs`), which does `Show` for every game (hands, zones by
name, sleeves, start) and provides the `PresentationContext` and the `ArcDriver`. The game overrides `BoardOf` (the
session's board), and if needed `HiddenZones` (zones nothing shows) and `Configure` (move animations, `BindAll`); a
game whose components need the session adds `IProvide<TSession>` from `Session` (see `VanguardBoardView`).

- **Nodes:**
  - `%Player1Area` and `%Player2Area`, the play area scene twice; turn player 2's area 180° with a pivot.
  - Shared zones as unique nodes named after the board's properties (`%GuardZone`).
  - `%PlayerHand` and `%OppHand`.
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

- **What it can provide its components** (`IProvide<T>`, found with `DependOn<T>()`): the session, a
  `PresentationContext`, the `ArcDriver`. Vanguard's board provides all three; YuGiOh's input provider provides the
  `PresentationContext` instead (see the redundancy notes).

## 4. Extensions and components

These are scripts placed in the scenes. Binding finds them; nothing wires them by hand.

| Kind | Where | Implements | Example |
|------|-------|-----------|---------|
| Zone extension | Child of a zone view | `IBindable<TZone>` | `UnitStats` (power/critical), `GuardianShields` |
| Play area component | Anywhere in the play area scene | `IBindable<TPlayArea>` | `LifePointsLabel` (see "Placing things in a play area") |
| Session component | Anywhere under the board or HUD | `IBindable<GameSession>` or `IBindable<MySession>` | `PhaseLabel`, `TurnLabel`, `VanguardBattleLines` |

- Values with no event of their own (stats with continuous effects, life points) are read on `EventBus.Settled`,
  then shown through `presentation.Present(…)`, so they stay in step with the animations.
- Lines between zones: subclass `ZoneLinesLayer` and draw on your game's events; `Target(view)` marks a zone
  (`SetTargeted`) until `Clear()`. `VanguardBattleLines` and `YuGiOhBattleLines` show every attack, the player's and
  the opponent's (a bot's too), from the `AttackRequest` until its battle (`VanguardBattle`, `YuGiOhBattle`) is published, once over. A YuGiOh direct attack points at the
  defender's hand.
- `PhaseLabel.OnlyOnItsAreasTurn` inside a play area shows the phase only on the side whose turn it is.

## 5. Watch it before playing it

Copy `DebugBoardRunner/VanguardBotSession.tscn/.cs`: two bots play on your board with F6. The scene is the game's input
provider scene as %InputProviderComponent; the script derives from `BotSessionView<…>` and only builds the game with a
bot on each side (`Build`).

- Errors such as `ArcDriver: <zone> doesn't match its zone` come from the debug desync check, which compares every
  view with the game at each settle.
- `LayoutWatch` warns when anything in a play area changes size.

## 6. Card details

Copy `Games/YuGiOh/HUD/CardDetails/` or `Games/Vanguard/HUD/CardDetailParts/`.

- A `CardDetailsView` subclass that sets the skill text interpreter, and optionally `HasButton` (which skills get an
  activation button where the card is now).
- A scene built from parts: `CardNamePart`, `SkillTextPart`,
  `GrantedSkillsPart`, `ActivationListPart`, `CardCommandsPart`; scroll the skills with a `DragScrollContainer` to
  keep the height fixed. The card's values (grade, ATK, HP, ...) are plain `LabelValueContainer`s with unique names,
  filled by the game's details script in `ShowValues` with `SetValue` (null hides one); a value that needs no label of its own is a plain `Label`, filled with the same `SetValue`.
- Put it in the input provider scene under %CardDetails, the `CardDetailsOverlay` that `InputProviderBase.tscn` brings
  (it uses the first `CardDetailsView` under it). Over the board it closes on a press outside (Vanguard); untick
  `ClosesOnPressOutside` when the layout leaves the details a space of their own (YuGiOh).
  With no activation gate above it, skills show as text (the deck builder).

## 7. Input

The input provider derives from `GameInputProvider<TSession, TPlayArea, TBoardView, TInput>` (`Games/Shared/Board/`), an
`InputProvider` that makes the game's `MyInput` and `MyChoices` (`CreateInput`, `CreateChoices`) and asks the choices first.
Its scene inherits `Games/Shared/Board/InputProviderBase.tscn` (Scene > New Inherited Scene), which already has what every
game's has: the card flights, the aim line, the HUD with its prompt layer, the zone list, %FieldSelect, %TurnOrderIntro
and %CardDetails. The game adds:
- its own script on the root, and its card tags;
- the board, as the first child, so everything else draws over it;
- %CardSelect (`CardSelectScreen.tscn` or `CardSelectSheet.tscn`) and %SwipeUp under `HUD/Prompts`;
- its details scene under %CardDetails, and the same scene as `CardDetails` on each input screen (also %FieldSelect).

The base script does the rest: showing the game, card details and zone lists
on taps, the pinned skill, who goes first (the coin flip and ArC's `GoFirstQuestion`), and the four questions. `Choose`/`Confirm` are answered by shape with the shared prompts
(zones on the field selection screen, options and skills on the swipe-up picker, Yes or No). The game overrides only
what differs:
- `Act(offered, where)`: the phase and window strategies (the default throws, naming the phase);
- `GameChoices.ChooseCards`: cards to pick (on the field by their zones, else the card selection screen with the game's tags);
- its `GameChoices`: its own questions (Vanguard's mulligan and triggers); the shared prompts answer the rest;
- `OnInputCreated`, `OnShown`, `Subscribe` (a chain; sounds go in `BoardView.Sounds`), `OnSkillStarted/Ended`,
  `HintLabel`, `FieldRoot`, `CardAsking`, and the prompt texts (exports).

Then copy `Games/Vanguard/Input/` (or `Games/YuGiOh/Input/`) for the strategies: `Strategies/Phases/` has one per phase,
`Strategies/Questions/` one per question of the game's own (e.g. the mulligan).

1. **`MyInput`** (a `GameInput` subclass): what strategies use (the player, play areas, `InputBoard`, the screens), plus the
   game's own screens.
2. **`MyChoices`** (a `GameChoices` subclass): the game's own `Choose`/`Confirm` questions.
3. **Phase strategies**, one per phase or window, picked in `Act` by `where` (never on `PhaseStarted`: a window opened
   in the middle of a phase asks too). `VanguardRidePhaseStrategy` is the smallest one to copy. Each opens an
   `InputScope` with what the offered requests allow, awaits `scope.Next()`, and returns the matching request:
   - `Drag`/`Drop` with `DropChoice`s (labelled regions on the zone; an empty list: doesn't take this card);
   - `Aim`, or `Aim(…, via, …)` for a boost (no line until a target is under the pointer; the target shows
	 `SetTargeted`: a yellow block on a `CardSlot`, or a zone's own marks by overriding `ShowTargeted`);
   - `Swipe`, `LongPress`, `Cards`/`Zones` taps, `Numbered` for picks;
   - `Button(BoardButton.…)`;
   - `Activatable`/`Commands` for the card details;
   - `Hint`.
4. **Rules for a strategy:**
   - Return a request ArC offered (`Offered.Of<T>()`), not one you built: `Expect` throws. Each question offers new
	 objects, so never keep one for later. The one exception is a play offered with its zone open (`Completes` in
	 `InputProvider`).
   - Legality is only "is there an offered request for this?". Read the board for direction and placement, never
	 for permission.
   - Always `using var scope`: disposing it is what switches its drags, highlights and buttons off. A gesture in
	 several steps opens one scope per step, the first disposed before the next.
   - Unknown phases, purposes and gestures throw, naming themselves; a text menu is never the fallback.
5. **A new input screen** derives from `InputScreen` and goes under the `PromptLayer`, found by its `%Name`. Its scene
   inherits `Games/Shared/HUD/Prompts/PromptScreenBase.tscn` (the details and hint on top, the bottom panel) and puts its
   own cards and buttons in `Layout/Bottom/Margin/Content`.
6. **Check it in Godot:** only cards with an offered request lift, only the right zones light up, letting go elsewhere
   does nothing, and nothing stays draggable, highlighted or numbered after the answer.
7. **Prompts that collapse, and the pinned skill:** put the prompt panels (card lists, pick lists, the chain view)
   under a `PromptLayer`, with a `ResolvingSkillDetails` holding a second copy of the game's details scene (the base feeds
   it the player's own skills). A panel of your own joins by implementing `ICollapsiblePrompt` (where a swipe down collapses
   the layer, and whether it's showing).
8. **The HUD scene:**
   - **For the strategies:** a `BoardButtonView` per `BoardButton` they offer (set
	 `HideWhenUnavailable` to share a spot), and an `InputHintLabel` (Vanguard's is in the player's play area,
	 under its phase label).
   - **Prompts:** `SelectFromCardList`, plus `SelectCards` for hand-drag picks.
   - **Details:** the details scene (step 6).

## 8. Session scene

The session script derives from `GameSessionView<TSession, TServices, TPlayArea, TBoardView, TInputProvider, TCard>`
(`Games/Shared/Board/GameSessionView.cs`). Its scene holds %InputProviderComponent, and %HUD with %GameOverDialog
(`Games/Shared/HUD/GameOverDialog.tscn`) in it. The base builds the game with the human as player 1, follows its
events, starts it, shows it (the provider activates itself on the play areas then), plays it to the end and shows the
result. The game says only who plays and how to play again:

```csharp
protected override SessionSetup<MyGameSession, MyServices> Build(Func<MyServices, IPlayerInput> player)
	=> new MySessionBuilder()
		.Player1(new(playerDeck), player)
		.Player2(opponentProfile, services => new MyBot(services.Game.Player2, services.DataQuery, Difficulty))
		.Build();
protected override void PlayNextGame() => GUIManager.Get(this).PlayMyGame(playerDeck);
protected override IEnumerable<ChoiceDialog.Choice> DeckChoices() => …;   // each starts a game
```

Optional: `DamageDealt` (the tickets of a lost game), `OnGameStarted` (a test position). Add a `PlayMyGame` to
`GUIManager` that opens the session scene and calls its `Initialize`.
## What fails loudly

- **At build time:**
  - a renamed ArC type or property used in code.
- **At startup** (`BindingException`, every problem listed):
  - a zone with no view, or a view whose name matches no zone;
  - a view that can't show its kind of zone (a `CardSlot` on a group);
  - a zone bound twice.
- **While playing:**
  - a sideways card in a `CardSlot`;
  - a desync, in debug builds;
  - a phase, window or question nothing answers;
  - a gesture a scope allowed that its strategy doesn't handle;
  - a missing `BoardButtonView` for a button a scope offers.

---

## Redundancy review

These were found by building Vanguard after YuGiOh. They're ordered by how much a new game would save.

### Worth merging

1. **The input provider is mostly the same code in both games.**
   - `YuGiOhInputProvider` (205 lines) and `VanguardInputProvider` (~225) share `Ask`, `StartAction`, the
	 strategy swap, the inspect handlers, the list/details wiring and `Descendants`.
   - A shared base `ArcInputProvider<TAnswers, TInput>` would leave each game only its question methods and its
	 phase → strategy map.
2. **Each question is written four times:** the question key, the interface method, the strategy's pass-through
   and the provider's `Ask` line.
   - The pass-through `MyStrategy` (one line per question) could be dropped if strategies held a "below" and the
	 provider tried each answerer in turn.
   - That would cost a little type safety (a strategy would have to say which questions it answers), so it's a
	 trade-off rather than a clear win.
3. **`YuGiOhInput` and `VanguardInput` overlap:** the board, answers, narrowing, dialog parent, pickers, details
   and `State<T>()` are the same. A shared `GameInput` base with the game adding its play areas would do.
4. **The default answers duplicate helpers:** `PickEffect`, `OwnerOf(skill)` and `EnsureAny` are copied between
   `DefaultYuGiOhAnswers` and `DefaultVanguardAnswers`. They belong in `Prompts`.
5. **(Done) The board scripts were nearly identical:** they now derive from `BoardView<TSession, TPlayArea>`.
6. **`PresentationContext` comes from two places:** every board provides it (`BoardView`), but YuGiOh's input
   provider also provides one for its HUD outside the board. Vanguard's HUD components get theirs from the provider's
   `Show`; one way for both would do.
7. **(Done) `Descendants(node)` was written seven times, `IgnoreMouse` three:** both are now Rev-Godot-Core
   extensions (`node.Descendants()`, `node.Descendants<T>()`, `node.IgnoreMouse()`).
   It belongs in Rev-Godot-Core next to `UniqueNodes`.
8. **The "read on `Settled`, then present" pattern is repeated:** `LifePointsLabel`, `UnitStats` and
   `GuardianShields` each write the subscribe/unsubscribe/present plumbing. A small base (`SettledReader<TModel>`
   with `Read()` and `Show(value)`) would make the next one a few lines.
9. **Two line layers:** `AimIndicatorLayer` (the line while aiming) and `ZoneLinesLayer` (battle lines) both
   instantiate and place `AttackIndicator`s. One layer with "temporary" and "until cleared" lines would do both.

### Worth deciding

10. **Two hand-pick UIs (decided: keep both):** `SelectCardsComponent` (drag hand cards into a panel, Vanguard's
	mulligan) and `SelectFromCardList` (tap cards in a list, then Confirm).
11. **`TurnLabel` vs `PhaseLabel.OnlyOnItsAreasTurn`** say the same thing in two ways; YuGiOh still uses
	`TurnLabel`.
12. **Card details placement** differs (in the HUD for YuGiOh, an overlay for Vanguard). It's a layout choice, but
	`CardDetailsOverlay` could be the default so a game needs no decision.

### Done since

- **Card looks per game:** `CardGameStyle` replaced the settable `CardScenes.Create`, `SceneFactory`, the sleeve
  export on Vanguard's play area (copied to the hands in code) and the sleeve path fixed in pack opening. Vanguard's
  stat panels left the shared `Card.tscn` for `VanguardCard.tscn`.

### Removed in step 8e

The old Vanguard board and the shared classes only it used are gone. The old board's reveal holds came back as
`MoveRules.Hold<TReason>(seconds, sides)`. `SceneFactory` stays: Vanguard's cards and `CardScenes.Create` use it.
