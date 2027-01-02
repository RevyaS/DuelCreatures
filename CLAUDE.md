# DuelCreatures

A Godot 4.5.1 C# (net9.0, mobile/touch-first) client for card games whose rules live in **ArC**, a separate C#
library. Games, all vs bots: Vanguard, YuGiOh, Weiss Schwarz, Hololive, One Piece.

Sibling repos, checked out next to this one:

| Repo | Path | What it holds |
|------|------|---------------|
| ArC | `../ArC` | Game logic: sessions, zones, rules, skills, bots, events. Tests in `ArC.CardGames.Tests` (NUnit). |
| Rev-Godot-Core | `../Rev-Godot-Core` | Shared Godot helpers (binding, `DependOn`, `Descendants`, event bus). |
| rev_godot_core addon | `addons/rev_godot_core` (git submodule) | Godot components (`GestureDetector`, `DragScrollContainer`, …). |

## Current situation (read first)

- **The ArC rewrite is done, except the Vanguard AI opponent** (`ArC.VanguardAI`: off until it's ported). When ArC's
  API changes, keep the input scenarios (`docs/games/`) working: the GUI behaviour is the spec.
- **The csproj references are temporary** (`<ProjectReference>` to ArC and Rev-Godot-Core, the DLL paths kept as
  comments). Keep `Compile Remove="RevGodotCore.Tests/**"` in `RevGodotCore.csproj`.
- **Before touching input, prompts, a board or its animations**, read `docs/games/Shared.md` and that game's
  `docs/games/<Game>.md`: the behaviour spec. Update them when the behaviour changes.
- **Before building a board, provider or strategy**, read that part of `docs/New-Game-Board-Guide.md`.

## Building and testing

```bash
dotnet build "Duel Creatures.csproj" -nologo -v q
```

```bash
dotnet test ../ArC/ArC.CardGames.Tests -nologo
```

- No Godot executable here: the user runs scenes in the editor. Say what you built and didn't run, and which scene to
  look at. Debug scenes (F6): `DebugBoardRunner/*BotSession.tscn` (bot vs bot on the real board), `VanguardDebugBoard.tscn`
  (one situation, set up with `BoardEditor`: use it instead of playing a game up to it), `ZoneCheck.tscn`,
  `AnimationSandbox.tscn` (every animation, without a game), `DeckBuilderDebug.tscn` (the deck builder, any game),
  `GachaDebug.tscn` (a pack opening of any game, without a profile),
  `LivingCardTest.tscn` (moving card art; `docs/Living card guide.txt`).
  Real games: F5, pick a deck and an opponent, Play.
- Component tests (`Tests/`, gdUnit4) need Godot too: without one, only build and `--list-tests`. Run only the sections
  your change affects, never all by default: `bash Tests/run-component-tests.sh --changed`. Which for what: "Component tests"
  in `docs/New-Game-Board-Guide.md`.
- Some ArC tests fail already (YuGiOh seed-dependent ones, `TheOpponentsAshBlossom_NegatesMartha`): compare with a
  run before your change.

## How the client is put together

```
ArC session ── CardsMovedEvent / CardTurnedEvent / DeckShuffled ──▶ ArcDriver ──▶ zone views ──▶ Presenter (animations, in order)
            ── typed game events ──▶ session components (labels, battle lines, pinned skill)
            ◀── answers ── <Game>InputProvider (IPlayerInput) ◀── strategies ◀── InputBoard ◀── gestures on views
```

- **Board** (`Games/Shared/Board/`): zone views bind to ArC zones **by node name** (`%Name` = the zone's property name).
- **Input:** `Games/Shared/Input/` and `Games/<Game>/Input/` (a strategy matches a gesture to a request ArC offers).
- **HUD and input screens:** `Games/Shared/HUD/`. **Animations and sounds:** `Games/Shared/Presentation/`, one
  `GamePresentation` per game.
- **Looks:** `Games/<Game>/<Game>Style.tres`; art in `res://Assets/Cards/<Game>/` (git-ignored).

## Conventions (the user's, keep them)

- **Keep CLAUDE.md short.** Only what can't be found quickly in the code or `docs/`: no class lists, exports or
  implementation details. `docs/games/` says what the player does and sees, never node, export or class names; how
  it's done goes in the code's comments.
- **The user designs scenes; the code binds to them.** `GetNode<T>("%Name")`, never `[Export]` node references. No
  layout enums: layouts are scenes.
- **UI values are exported** (colours, sizes, timings, texts), never magic constants. A setter that does more uses `field`,
  no backing field: `[Export] public float X { get; set { field = value; Render(); } } = 1;`.
- **Card sizes are ratios of the Card component** (`CardScale`), never fixed pixel sizes; layouts around cards are
  given in cards too.
- **Composition over inheritance**, with three exceptions: "Component rules" in `docs/New-Game-Board-Guide.md`. Read it
  before adding or changing a component.
- **The UI is dumb.** Legality comes from ArC; strategies only limit which inputs are allowed.
- **Strongly typed, fails loudly**, at build time where possible. Avoid `object`, strings and loose primitives.
- **Touch first:** gestures, not action menus.
- ArC's cards, zones and requests **compare by reference**, also with `==`/`Contains`: write `IsSame`/`ContainsSame`. A
  `Dictionary`/`HashSet`/`Distinct` of zones needs `ReferenceEqualityComparer.Instance`.
- Strategies end in `Strategy` and live in a `Strategies/` folder beside what uses them.
- Godot scripts: one class per file; `[Tool]` scripts must cope with the editor (look nodes up again after a rebuild).
- Walk subtrees with `node.Descendants()`, not hand-written recursion.
- Comments and docs: say what something is and why, in plain words; no history in comments.
- **Don't commit.** The user reviews and commits (excluding the temporary csproj changes). `git rm` for deletions is
  fine; say so.
