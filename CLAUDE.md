# DuelCreatures

A Godot 4.5.1 C# (net9.0, mobile/touch-first) client for card games whose rules live in **ArC**, a separate C#
library. Games: Vanguard, YuGiOh, Weiss Schwarz, Hololive (vs bots).

Sibling repos, checked out next to this one:

| Repo | Path | What it holds |
|------|------|---------------|
| ArC | `../ArC` | Game logic: sessions, zones, rules, skills, bots, events. Tests in `ArC.CardGames.Tests` (NUnit). |
| Rev-Godot-Core | `../Rev-Godot-Core` | Shared Godot helpers (binding, `DependOn`, `Descendants`, event bus). |
| rev_godot_core addon | `addons/rev_godot_core` (git submodule) | Godot components (`GestureDetector`, `DragScrollContainer`, …). |

## Current situation (read first)

- **ArC is being rewritten.** This repo follows the rewrite: update every use of ArC's API and keep the input
  scenarios below working. The GUI behaviour is the spec; ArC's shape may change.
- **The csproj references are temporary** (`<ProjectReference>` to ArC and Rev-Godot-Core, the DLL paths kept as
  comments). Keep `Compile Remove="RevGodotCore.Tests/**"` in `RevGodotCore.csproj`.
- Docs: `docs/ArC-Workflow-Plan.md` (decisions, status), `docs/New-Game-Board-Guide.md` (how a game's board, provider
  and scenes are built), `docs/ArC-Rewrite-Adoption-Guide.md` (read before touching the input layer),
  `docs/Input-Screens-Plan.md`, `docs/games/<Game>.md` (each game's own scenarios: read before touching its input or board).

## Building and testing

```bash
dotnet build "Duel Creatures.csproj" -nologo -v q
```

```bash
dotnet test ../ArC/ArC.CardGames.Tests -nologo
```

- No Godot executable here: the user runs scenes in the editor. Say what you built and didn't run, and which scene to
  look at. Debug scenes (F6): `DebugBoardRunner/*BotSession.tscn` (bot vs bot on the real board), `ZoneCheck.tscn`.
  Real games: F5, pick a deck and an opponent, Play.
- Some ArC tests fail already (YuGiOh seed-dependent ones, `TheOpponentsAshBlossom_NegatesMartha`): compare with a
  run before your change.

## How the client is put together

```
ArC session ── CardsMoved / CardTurned / DeckShuffled ──▶ ArcDriver ──▶ zone views ──▶ Presenter (animations, in order)
            ── typed game events ──▶ session components (labels, battle lines, pinned skill)
            ◀── answers ── <Game>InputProvider (IPlayerInput) ◀── strategies ◀── InputBoard ◀── gestures on views
```

- **Board** (`Games/Shared/Board/`): `ArcDriver` binds zone views to ArC zones **by node name** (unique `%Name` = the
  zone's property name) and fails at startup listing every problem; debug builds check views against zones at every
  settle.
- **Input:** shared in `Games/Shared/Input/`, per game in `Games/<Game>/Input/` (strategies match a gesture to one of
  the requests ArC offers). The provider base (`Games/Shared/Board/InputProvider.cs`) answers ArC's four questions.
- **HUD and input screens:** `Games/Shared/HUD/` (prompts, card details, turn order intro, coin flip).
- **Presentation and sounds:** one `GamePresentation` per game (`Games/Shared/Presentation/`).
- **Looks:** `Games/<Game>/<Game>Style.tres`; art in `res://Assets/Cards/<Game>/` (git-ignored).

## What the client needs from ArC

Whatever the rewrite renames, the client still needs: every zone change as an event (`CardsMoved`, `CardTurned`,
`DeckShuffled`; proven by the `*ViewEventCompletenessTests`), zones as public properties, typed `EventBus.Subscribe<T>`
and `Settled`, move reasons (mapped in each game's presentation), who goes first (`TurnOrderCoinFlipped`,
`GoFirstQuestion`, `StartingPlayer`), and rule queries (`Can…`/`Validate…`) for the strategies.

## Input scenarios to keep (the behaviour spec)

- Tap a face-up card: its details (unless the tap answers the prompt). Tap a listing zone: its card list.
- Aiming: only a valid target under the finger shows the line and marker; letting go elsewhere does nothing. Every
  attack (bots' too) stays drawn until the battle ends. Units that can still attack are lifted off the board.
- Skills, triggers, options and chain responses are picked on the **swipe-up picker**: swipe a card up to pick it;
  only **Cancel** declines. Only options ArC allows are shown.
- Cards on the field are picked on the **field selection screen**, elsewhere on the **card selection screen**. Several:
  tap to pick (numbered), tap again to drop, **OK** to finish.
- Card details list every skill, keywords linked to their meaning. A skill usable now is picked by tapping its row,
  then **Activate**; commands (e.g. Xyz Summon) stack above it.
- The player's own skill is pinned while it's used; prompts collapse with a swipe down, return with a swipe up or tap.
- Next Phase / Confirm show only while offered; the hint says what is asked.
- Game start: the board loads, a coin flip; where the winner chooses (WS, YGO, Hololive) the winner picks Go First /
  Go Second (the loser waits); "Going First/Second" shows at the bottom ~3s, fades, then the draw.

## Conventions (the user's, keep them)

- **Keep CLAUDE.md short.** Only what can't be found quickly in the code or `docs/`: no class lists, exports or
  implementation details. Those go in the docs or the code's comments.
- **The user designs scenes; the code binds to them.** `GetNode<T>("%Name")`, never `[Export]` node references. No
  layout enums: layouts are scenes.
- **UI values are exported** (colours, sizes, timings, texts), never magic constants.
- **Card sizes are ratios of the Card component** (`CardScale`), never fixed pixel sizes; layouts around cards are
  given in cards too.
- **The UI is dumb.** Legality comes from ArC; strategies only limit which inputs are allowed.
- **Strongly typed, fails loudly**, at build time where possible. Avoid `object`, strings and loose primitives.
- **Touch first:** gestures, not action menus.
- ArC's cards and zones are **records**: compare by reference (`ReferenceEquals`, `Refs`), never `==`/`Contains`.
- Godot scripts: one class per file; `[Tool]` scripts must cope with the editor (look nodes up again after a rebuild).
- Walk subtrees with `node.Descendants()`, not hand-written recursion.
- Comments and docs: say what something is and why, in plain words; no history in comments.
- **Don't commit.** The user reviews and commits (excluding the temporary csproj changes). `git rm` for deletions is
  fine; say so.
