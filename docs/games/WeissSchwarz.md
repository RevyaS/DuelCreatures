# Weiss Schwarz: input scenarios to keep

The behaviour spec for Weiss Schwarz's input (see CLAUDE.md for the shared scenarios). Weiss Schwarz (`WeissSchwarzMainPhaseStrategy`, `WeissSchwarzClimaxPhaseStrategy`, `WeissSchwarzAttackPhaseStrategy`, `WeissSchwarzCounterStepPrompt`, `WeissSchwarzCardSelection`):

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
