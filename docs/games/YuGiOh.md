# YuGiOh: input scenarios to keep

The behaviour spec for YuGiOh's input (see CLAUDE.md for the shared scenarios). YuGiOh (`YuGiOhMainPhaseStrategy`, `YuGiOhBattlePhaseStrategy`, `YuGiOhResponsesPrompt`, `YuGiOhChoices`):

- Main Phase marks what can be activated (`InputScope.Usable`, the zones' highlight): hand cards with an effect usable
  from the hand (not spells, nor cards that can only be summoned or Set, traps included),
  field cards with an effect or a Set card's activation, and as a whole the piles holding one (Extra Deck
  when an Xyz or Link Summon is offered, Graveyard, banished, Deck).
- Drag a spell or trap from the hand onto a spell & trap zone (or a field spell onto the Field Zone): the zone
  shows one region named by the ways offered: **Activate/Set**, then the card choice panel asks **Activate** (face up)
  | **Set** (face down); a trap, or a spell that can't be activated now, **Set** (played at once).
- Drag a monster from the hand onto a monster zone (one **Play** region): when it could go two ways, the **card choice
  panel** (`CardChoicePanel.tscn`, the provider's `%CardChoice`, in the middle like the card list) asks with the card
  as it would be: **Summon** (face up) | **Set** (face down, sideways). One way plays at once. A tap outside the panel
  plays nothing.
- "Attack or Defense Position?" (ArC's `BattlePositionQuestion`): the card choice panel, **Attack** (upright) |
  **Defense** (sideways; face down when that's the only Defense offered).
- A Yes or No question about a card (ArC's `Confirmation.Cards`, e.g. Exosister Pax's "Special Summon it?",
  `Steps.May(prompt, about, then)`): the card prompt screen (`%CardPrompt`, `SeeThroughTop`: the board shows above),
  **Yes | No**; a tap on the card shows its details. A question naming no cards (e.g. Cyberdark World's "Add 1
  'Cyberdark' monster?") shows the card asking (`Confirmation.Source`).
- A summon to pick (ArC's `Choosing<PlayUnitRequest>`, e.g. Cyberdark World's "Normal Summon 1 'Cyberdark' monster"):
  its monsters on the card selection screen.
- Swipe a monster left for Defense Position, right for Attack Position (right on a face-down one Flip Summons).
- Effects: tap the card, press the effect in its details; a Set card: press **Activate** in its details. Xyz Summon:
  open your Extra Deck list, press the monster, press **Xyz Summon** (or **Link Summon**) in its details, below them like
  **Activate**, then tap materials (numbered, Confirm), then the zone: the enlarged field shows your side and the Extra
  Monster Zones only. A tribute summon: drop the monster on a zone, then tap the tributes (numbered, Confirm). A monster's own
  way to be Special Summoned (ArC's `AlternativeSummons`: a Contact Fusion from the Extra Deck, a tribute procedure
  from the hand, e.g. a Kaiju): its text is a row of its details' skill list (`YuGiOhCardDetails.ActionsOf`, shared
  `DetailAction`), picked like a skill; the button then reads **Alternative Summon**. Then, when there's a choice, tap
  the monsters it uses on the enlarged field (OK), then its zone. A pick that fits none of the offered ways asks again.
- Battle: drag from a monster onto the monster to attack; with no opponent monsters, onto the opponent's **hand**
  (direct attack). Next Phase / End Phase buttons.
- The responses prompt's title says what is about to happen (`YuGiOhResponsesPrompt.Text`): the newest chain link
  ("Your opponent's X activated (Chain Link 2). Respond?"), the phase ending ("Your Main Phase 1 is ending. Activate an
  effect?"), the attack declared ("Your opponent's X attacks Y / you directly"), the monster about to be summoned.
- Chain responses: swipe the effect up on the swipe-up picker, **Cancel** to pass; the chain so far is shown above the
  prompt (`YuGiOhSwipeUpPicker`'s `%Chain`, in the prompt band above the row), tapping a link shows the effect it activated,
  without answering. The picker's top is see-through: the opponent's field is enlarged there (`ShowField`, `%FieldFocus`,
  fitted by the picker's Field exports); in the damage step, both fields.
- Declare a card name (`Choosing<CardName>`, e.g. Crossout Designator): the card selection screen, one card per name,
  with its `%Filter` (type to narrow by name; `CardSelectRequest.Filterable`, `YuGiOhCardNameDeclaration`).
- Searches, costs, materials asked by a question: the card selection screen; zones and field cards asked by a
  question: the field selection screen. Tributes and Xyz materials of a summon you started are still tapped on the
  board (numbered, Confirm).
- The skill being used (yours) shows at the top, where card details show (`%ResolvingSkill`, at the provider's root,
  `OnlyWhileAsking` off): from activation until it's done, not closable, not in the prompt layer. Tapping a card shows
  its details over it; closing them shows the skill again.
- Cards onto zones in one answer (ArC's `Assign`, e.g. Exosister Stella's Special Summon after its card is chosen): the
  field selection screen (`YuGiOhInputProvider.Assign`, `FieldSelectScreen.Assign`): drag a row card onto a zone, or tap a
  zone to give it the leftmost card; tap a placed card to take it back; OK.

## Animations (`YuGiOhActivations`, `YuGiOhPresentation`, `YuGiOhBattleLines`)

- An activation (`SkillUseStartedEvent`): the card rises with `YuGiOhSfx.Activation` and goes back down (`Rise`), on a
  copy over the board. A Set trap or spell turns face up first (its `CardTurned` flip).
- Activated from the hand (a monster's effect): the card comes out of the hand to the middle of its player's field
  (`RevealScale`), turning face up on the way if the hand hid it, rises (`RiseFromHand`) and stays up until it
  moves on (parked: it flies to e.g. the Graveyard from there), or goes back once the activation is done.
- A spell played from the hand (`YuGiOhMoves.PlayFromHand`): turns face up on its way over its zone, rises there and
  goes down onto it; one the player dragged onto its zone rises in place.
- Xyz Summon (`YuGiOhMoves.XyzSummon`): the materials stay shown where they were; the monster rises from the Extra Deck to
  above its zone (`XyzHoverHeight`, higher than a monster lifted to attack), the materials rise to it and go under it
  (`XyzGather`; one may already be on its zone, so they meet it up there), then it lands fast with them (`XyzLand`).
- A negated activation or effect (`ActivationNegated`, `SkillNegatedEvent`): the card greys out where it is
  (`NegatedColor`, `NegatedHold`), with `YuGiOhSfx.Negated`.
- An attack: once the line is drawn, the attacker turns to face its target while drawing back (`LungeWindBackTime`),
  waits (`LungePause`), dashes fast most of the way (`LungeDashTime`, `LungeReach`) and goes back (`LungeReturnTime`) (`YuGiOhBattleLines`' Lunge exports); the line stays until the battle ends.
