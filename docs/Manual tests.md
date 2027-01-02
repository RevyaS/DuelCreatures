# Manual tests

What the component tests can't judge, to look at in Godot. Tick or take out what's done.

## First

- [ ] Open the project in Godot, let the scan finish, then build.
- [ ] `bash Tests/run-component-tests.sh`: everything passes.
- [ ] No `covers` error under Debugger > Errors when each game opens (F5).

## Card details (every game)

- [ ] They slide in from the left as they open.
- [ ] A tap on another card shows that one's at once, and does nothing else on the board.
- [ ] A tap on a pile opens its card list; a tap on nothing closes the details.
- [ ] Hololive: the slide looks right with cards stacked behind.

## Attack lines

Vanguard's: `VanguardDebugBoard.tscn` (F6) starts in an attack; `OpponentAttacks` off to attack yourself.

- [ ] Vanguard, your attack and the opponent's: POW on the attacker and the target, counting up together with the three arrows (and the boost arrow
  looping from the booster), with the target sound; a hit counts down to a red 0. The speed is in `AttackVolley.tscn` and `PowerBadge.tscn`.
- [ ] Vanguard: guard with a Sentinel (Iseult, Barri, Chocolat): use its skill, discard a card, and the attack does no damage.
- [ ] Vanguard's guard screen: guard with cards and with an interceptor, against one attack and against one on several units; the details of a
  tapped card go over the prompt, not over the fields; swiping the screen down shows the board as it was.
- [ ] YuGiOh: the line, the lunge, and a direct attack pointing at the hand.
- [ ] Hololive: a line when an art is used.
- [ ] The lines go once the battle is over.

## Sounds

- [ ] Vanguard: Next Phase sounds once per press.
- [ ] YuGiOh: a warning says the activation and negate sounds have no file (until they do).
- [ ] Leaving the board in the middle of a game gives no error.

## Previews in the editor

- [ ] The "Editor preview" values of the card details, dice, coin, turn order, prompt header and stat display change what's shown.
- [ ] A zone's highlight preview, on and off.
- [ ] Building with a scene open gives no error.

## Each game

- [ ] The stats around cards in play (Vanguard's circles, YuGiOh's monsters, Weiss Schwarz's stage, Hololive's center): readable when
  the card is upright, sideways and on the opponent's side; blue when raised, orange when lowered; none for face-down cards.
  Their look is in `CardStatsOverlay.tscn`. Bottom: power, ATK/DEF, power and soul, cheers. Corners: Vanguard's grade
  and critical (the footer's top and bottom left, half outside; the critical only from 2), Level/Rank (top right), Link rating (bottom right, half outside), Weiss Schwarz's level (top left),
  Hololive's level (top left), HP (top right) and damage (right, half outside; new damage still drops onto it).
- [ ] YuGiOh: an Xyz Summon's materials stay on the field until the monster takes them under it (they vanished before), also
  when the materials are Xyz monsters with materials of their own.
- [ ] Vanguard: the status bars at the top and bottom follow the game; the trigger/sentinel button opens the counts and a tap elsewhere closes them;
  the hands, the hint and the guardian circle still have room (the field moved to the middle), also on your phone's screen.
- [ ] YuGiOh: Normal Summon, Set, activating from the field and from the hand, life points counting.
- [ ] Vanguard: the phase above the guardian circle isn't too slow, the turn and the hint under the circle are readable and cover no unit; Next Phase (the hexagon) is easy to press and covers nothing.
- [ ] The yellow borders in the hand and on the field lie inside the card and the zone, in every game.
- [ ] Card selection prompts: the grades at the top aren't cut off, also when scrolling; the prompts still fit the screen.
- [ ] Vanguard: power and shield, the guard and trigger prompts, the circles' art, the deck builder (tap, long press, swipe).
- [ ] Hololive: HP, damage, cheers, and the setup (tap an empty back stage).
- [ ] Weiss Schwarz: the phase reads "Main Phase", without the game's name.
- [ ] Every game: the right tickets once it's over.

## Others

- [ ] Card art still shows after moving some files to a subfolder; check an Android export too.
- [ ] `AnimationSandbox.tscn` (F6): play each game's effects.
