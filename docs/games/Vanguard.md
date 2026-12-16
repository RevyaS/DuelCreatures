# Vanguard: input scenarios to keep

The behaviour spec for Vanguard's input (see CLAUDE.md for the shared scenarios). Vanguard (`VanguardMulliganStrategy`, `VanguardRidePhaseStrategy`, `VanguardMainPhaseStrategy`, `VanguardAttackPhaseStrategy`, `DefaultVanguardAnswers`, `VanguardGuardPrompt`):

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
