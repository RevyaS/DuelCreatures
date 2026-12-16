# Hololive: input scenarios to keep

The behaviour spec for Hololive's input (see CLAUDE.md for the shared scenarios). Hololive (`HololiveMulliganStrategy`, `HololiveCheerStrategy`, `HololiveMainPhaseStrategy`, `HololivePerformanceStrategy`):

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
