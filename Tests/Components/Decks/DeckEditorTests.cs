using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Hololive;
using ArC.CardGames.NivelArena;
using ArC.CardGames.Setup;
using ArC.CardGames.Vanguard;
using ArC.CardGames.YuGiOh;
using GdUnit4;
using static ComponentTestBase;

namespace ComponentTests.Decks;

/// <summary>Editing a deck of any game within the rules of building one, and playing what was saved.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class DeckEditorTests
{
    // The clan with the most cards: enough of them for a whole deck
    static readonly string[] ids = CardRegistry.Game.Clans.Select(clan => CardRegistry.Game.GetIds(clan).ToArray()).MaxBy(cards => cards.Length)!;
    static readonly CardCatalog catalog = new(CardPoolType.ORIGINAL, new CardPool { Cards = CardRegistry.Game.Ids.Select(id => CardData.From(id, CardRegistry.Game.Create(id))).ToList() });
    static string OfGrade(int grade, int nth = 0) => ids.Where(id => catalog.GetData(id).Grade == grade).ElementAt(nth);

    static readonly YuGiOhDecks yugioh = new();
    static readonly HololiveDecks hololive = new();
    static readonly WeissSchwarzDecks weiss = new();
    static readonly OnePieceDecks onePiece = new();
    static readonly LuckAndLogicDecks luckAndLogic = new();
    static readonly NivelArenaDecks nivelArena = new();

    static DeckEditor Vanguard(int owned)
        => new(new DeckInfo { Name = "Test", ClanId = CardRegistry.GetClan(ids[0]).Id }, new VanguardDecks(() => catalog, () => ids.ToDictionary(id => id, _ => owned)));
    static DeckEditor Empty(DeckGame game) => new(new DeckInfo { Name = "Test" }, game);
    static bool Changed(DeckEdit? edit) => edit is { Changed: true };

    [TestCase]
    public void TakesTheCopiesOwnedUpToFour()
    {
        foreach(var (owned, taken) in new[] { (0, 0), (2, 2), (9, VanguardDeckFormat.CopyLimit) })
        {
            var editor = Vanguard(owned);
            for(int i = 0; i < taken; i++) Check(Changed(editor.Add(ids[0])), $"copy {i + 1} of {owned} owned was refused");
            Check(!editor.CanAdd(ids[0]) && !Changed(editor.Add(ids[0])), $"with {owned} owned it took more than {taken}");
            Same(taken, editor.Deck.GetCount(ids[0]), $"copies with {owned} owned");
            Same(taken > 0, editor.Dirty, "changed");
        }
    }

    [TestCase]
    public void CopiesLeftGoDownAsTheyGoIn()
    {
        foreach(var (owned, left) in new[] { (0, 0), (1, 1), (3, 3), (9, VanguardDeckFormat.CopyLimit) })
        {
            var editor = Vanguard(owned);
            Same(left, editor.CopiesLeft(ids[0]), $"copies left with {owned} owned");
            if(left == 0) continue;
            editor.Add(ids[0]);
            Same(left - 1, editor.CopiesLeft(ids[0]), $"copies left of {owned} owned after adding one");
            editor.Remove(ids[0]);
            Same(left, editor.CopiesLeft(ids[0]), $"copies left of {owned} owned after taking it out");
        }

        var starter = OfGrade(0);
        var led = Vanguard(1);
        led.SetLead(starter);
        Same(0, led.CopiesLeft(starter), "copies left of the only one, the starter");

        var cheers = Empty(hololive);
        var cheer = hololive.PoolOf(cheers.Deck).First(id => hololive.CardOf(id) is CheerCard);
        Check(cheers.CopiesLeft(cheer) is null, "a cheer has a limit");
    }

    [TestCase]
    public void KeepsRoomForTheStarter()
    {
        var editor = Vanguard(4);
        foreach(var id in ids.Where(id => id != OfGrade(0))) if(editor.CanAdd(id)) editor.Fill(id);
        Same(49, editor.Deck.CardCount, "cards without a starter");
        Check(Changed(editor.SetLead(OfGrade(0))), "the starter had no room");
        Same(50, editor.Deck.CardCount, "cards with it");
    }

    [TestCase]
    public void TheStarterIsAGradeZeroTakenFromTheDeckWhenNoOtherIsFree()
    {
        var editor = Vanguard(1);
        var starter = OfGrade(0);
        Check(editor.SetLead(OfGrade(1)) is { Changed: false }, "a grade 1 became the starter");
        Check(!editor.Dirty, "a refusal counts as a change");

        editor.Add(starter);
        Check(Changed(editor.SetLead(starter)), "its only copy, in the deck, couldn't be the starter");
        Same(0, editor.Deck.Cards.Count, "copies left in the deck");
        Check(editor.SetLead(starter) is null, "it was set twice");

        editor.MarkSaved();
        Check(editor.Remove(starter) is null && !editor.Dirty, "removing a copy took the starter");
        Check(Changed(editor.RemoveLead()) && editor.Deck.LeadId is null, "the starter stayed");
    }

    [TestCase]
    public void RenamesToAnotherNameOnly()
    {
        var editor = Vanguard(1);
        Check(editor.Rename("  ") is null && editor.Rename(" Test ") is null && !editor.Dirty, "no name, or the same, changed it");
        Check(Changed(editor.Rename(" New ")), "it wasn't renamed");
        Same("New", editor.Deck.Name, "the name");
    }

    [TestCase]
    public void UndoTakesBackOneChangeAtATime()
    {
        var editor = Empty(yugioh);
        var card = yugioh.PoolOf(editor.Deck).First();
        editor.Fill(card);
        Same(YuGiOhConstants.MaxCopiesPerCard, editor.Deck.GetCount(card), "copies after filling");
        editor.Remove(card);
        editor.Undo();
        Same(YuGiOhConstants.MaxCopiesPerCard, editor.Deck.GetCount(card), "copies after undoing the removal");
        editor.Undo();
        Same(0, editor.Deck.GetCount(card), "copies after undoing the filling");
        Check(!editor.Dirty && !editor.CanUndo && editor.Undo() is null, "there is still something to undo or save");
    }

    [TestCase]
    public void AYuGiOhCardGoesInTheDeckItBelongsTo()
    {
        var editor = Empty(yugioh);
        var extra = yugioh.PoolOf(editor.Deck).Where(id => yugioh.CardOf(id) is YuGiOhExtraDeckMonsterCard).ToList();
        foreach(var id in extra) editor.Fill(id);
        Same(15, yugioh.CountIn(editor.Deck, YuGiOhDeckFormat.ExtraDeck), "cards in the Extra Deck");
        Same(0, yugioh.CountIn(editor.Deck, YuGiOhDeckFormat.MainDeck), "cards in the Main Deck");
    }

    [TestCase]
    public void HololiveHasOneOshiAndTwentyCheersOfAnyKind()
    {
        var editor = Empty(hololive);
        var oshis = hololive.PoolOf(editor.Deck).Where(id => hololive.CardOf(id) is HololiveOshiCard).ToList();
        editor.Add(oshis[0]);
        editor.Add(oshis[1]);
        Same(oshis[1], editor.Deck.LeadId, "the Oshi");
        Same(0, editor.Deck.Cards.Count, "Oshis in the main deck");
        Same(1, editor.MostCopies(oshis[0]), "Oshis a deck may have");

        var cheer = hololive.PoolOf(editor.Deck).First(id => hololive.CardOf(id) is CheerCard);
        editor.Fill(cheer);
        Same(20, editor.Deck.GetCount(cheer), "copies of one cheer");
    }

    [TestCase]
    public void ANivelArenaLeaderDoesNotCountAsACopyOfTheUnitWithItsName()
    {
        var editor = Empty(nivelArena);
        var modernias = nivelArena.PoolOf(editor.Deck).Where(id => nivelArena.CardOf(id).Name == "Modernia").ToList();
        Same(2, modernias.Count, "cards named Modernia");
        var leader = modernias.Single(id => nivelArena.CardOf(id) is NivelArenaLeaderCard);
        var unit = modernias.Single(id => id != leader);
        editor.Add(leader);
        editor.Fill(unit);
        Same(leader, editor.Deck.LeadId, "the Leader");
        Same(3, editor.Deck.GetCount(unit), "copies of the unit");
    }

    [TestCase]
    public void ANivelArenaDeckKeepsToItsLeadersVow()
    {
        var deck = nivelArena.NewDecks().Skip(1).First().Create();
        var other = nivelArena.NewDecks().Skip(2).First().Create();
        deck.LeadId = other.LeadId;
        Check(nivelArena.Problems(deck).Count > 0, "cards of another attribute are outside the Vow");
    }

    [TestCase]
    public void AOnePieceDeckKeepsToItsLeadersColors()
    {
        var decks = onePiece.NewDecks().Skip(1).Select(start => start.Create()).ToList();
        decks[1].LeadId = decks[0].LeadId;
        Check(onePiece.Problems(decks[1]).Count > 0, "yellow cards are outside a green Leader's colors");
    }

    [TestCase]
    public void CardsThatNoLongerExistAreTakenOut()
    {
        var card = weiss.PoolOf(new DeckInfo()).First();
        var editor = new DeckEditor(new DeckInfo { Name = "Old", Cards = new() { [card] = 2, ["Gone.Card"] = 3 } }, weiss);
        Same(1, editor.Missing.Count, "cards missing");
        Same(2, editor.Deck.CardCount, "cards left");
        Check(editor.Dirty, "taking them out isn't something to save");
    }

    [TestCase]
    public void TrialDecksCanBeCopiedAndPlayed()
    {
        Play(yugioh);
        Play(hololive);
        Play(weiss);
        Play(onePiece);
        Play(luckAndLogic);
        Play(nivelArena);

        var vanguard = new VanguardDecks(() => catalog, () => null);
        foreach(var (name, deck) in PlayerProfiles.InitialDecks) PlaySaved(vanguard, DeckInfo.From(name, deck));

        static void Play<TBuilder>(DeckGame<TBuilder> game) where TBuilder : DeckBuilder
        {
            Same(string.Join("; ", game.TrialDecks.Select(trial => trial.Name)), string.Join("; ", game.TrialCopies().Select(copy => copy.Label)), $"{game.Format.Name} trial decks to edit");
            var copies = game.NewDecks().Skip(1).Select(start => start.Create()).ToList();
            Same(game.TrialDecks.Count, copies.Count, $"{game.Format.Name} trial decks");
            foreach(var copy in copies) PlaySaved(game, copy);
        }

        static void PlaySaved<TBuilder>(DeckGame<TBuilder> game, DeckInfo deck) where TBuilder : DeckBuilder
        {
            Same("", string.Join("; ", game.Problems(deck)), $"what's wrong with {deck.Name}");
            Same("", string.Join("; ", game.Build(deck).Problems()), $"what ArC says is wrong with {deck.Name}");
        }
    }

    [TestCase]
    public void ANewProfileOwnsOnlyTheTrialDecksCards()
    {
        var profile = PlayerProfiles.CreateInitial("New");
        var unownedCards = 0;
        foreach(DeckGame game in new DeckGame[] { new YuGiOhDecks(() => profile), new HololiveDecks(() => profile), new WeissSchwarzDecks(() => profile), new OnePieceDecks(() => profile) })
        {
            var trials = game.TrialCopies().Select(trial => trial.Create()).ToList();
            foreach(var trial in trials) Same("", string.Join("; ", game.Problems(trial)), $"what's wrong with {trial.Name}");
            foreach(var id in game.PoolOf(new DeckInfo())) Same(trials.Sum(trial => trial.GetCount(id)), game.Owned(id), $"copies owned of {id}");

            // Some games have no cards but those of their trial decks
            var editor = new DeckEditor(new DeckInfo { Name = "Test" }, game);
            foreach(var id in game.PoolOf(editor.Deck).Where(id => game.Owned(id) is 0))
            {
                unownedCards++;
                Check(!editor.CanAdd(id), $"{id} can be used without owning it");
            }
        }
        Check(unownedCards > 0, "a new profile owns every card");
    }

    [TestCase]
    public void AnOlderProfileGetsTheTrialCardsOnceAndKeepsItsDecksPlayable()
    {
        var profile = new Profile { Name = "Old" };
        var game = new YuGiOhDecks(() => profile);
        var trialCards = game.TrialCopies().SelectMany(trial => trial.Create().GetAllCards().Keys).ToHashSet();
        var unowned = game.PoolOf(new DeckInfo()).First(id => !trialCards.Contains(id));
        game.DecksIn(profile).Add(new DeckInfo { Name = "Mine", Cards = new() { [unowned] = 3 } });

        PlayerProfiles.GiveTrialCards(profile);
        Same(3, game.Owned(unowned), "copies its deck uses");
        var count = profile.CardCount;
        PlayerProfiles.GiveTrialCards(profile);
        Same(count, profile.CardCount, "cards after loading it again");
    }

    [TestCase]
    public void TestDecksCanBeAddedToAProfile()
    {
        var files = new RevDataManager();
        try
        {
            var decks = TestDecks.All(new PlayerDecks(new PlayerProfiles(files), new CardPools(files)));
            var profile = new Profile { Name = "Test" };
            // Adding one again replaces it and gives no more cards
            for(var time = 0; time < 2; time++) foreach(var deck in decks) deck.AddTo(profile, deck.Name);

            Same(5, decks.Select(deck => deck.Game).Distinct().Count(), "games with test decks");
            foreach(var game in decks.GroupBy(deck => deck.Game))
            {
                Same(game.Count(), game.Key.DecksIn(profile).Count, $"{game.Key.Format.Name} decks in the profile");
                // The test's own pool: there may be no generated one here
                DeckGame rules = game.Key is VanguardDecks ? new VanguardDecks(() => catalog, () => profile.OwnedCards) : game.Key;
                foreach(var deck in rules.DecksIn(profile)) Same("", string.Join("; ", rules.Problems(deck)), $"what's wrong with {deck.Name}");
            }
            var most = decks.Select(deck => deck.Game).Distinct().Sum(game => game.DecksIn(profile)
                .SelectMany(deck => deck.GetAllCards()).GroupBy(card => card.Key).Sum(card => card.Max(copies => copies.Value)));
            Same(most, profile.CardCount, "cards given");
        }
        finally
        {
            files.Free();
        }
    }

    [TestCase]
    public void EveryClanHasItsIcon()
    {
        var vanguard = new VanguardDecks(() => catalog, () => null);
        var icons = CardRegistry.Game.Clans.Select(clan => VanguardDecks.IconOf(clan).ResourcePath).ToList();
        Same(icons.Count, icons.Distinct().Count(), "different icons");
        foreach(var start in vanguard.NewDecks()) Same(vanguard.IconOf(start.Create())!.ResourcePath, start.Icon!.ResourcePath, $"{start.Label}'s icon");
        foreach(var (name, build) in vanguard.TrialDecks)
        {
            var deck = build();
            Same(vanguard.IconOf(DeckInfo.From(name, deck))!.ResourcePath, vanguard.TrialIconOf(deck)!.ResourcePath, $"{name}'s icon");
        }
    }

    [TestCase]
    public void EveryCardHasACategoryAndASection()
    {
        foreach(DeckGame game in new DeckGame[] { yugioh, hololive, weiss, onePiece, luckAndLogic, nivelArena })
        {
            var cards = game.PoolOf(new DeckInfo()).Select(game.CardOf).ToList();
            Check(cards.Count > 0, $"{game.Format.Name} has no cards");
            foreach(var card in cards)
            {
                game.CategoryOf(card);
                Check(game.Format.Sections.Any(section => ReferenceEquals(section, game.SectionOf(card))), $"{card.Name} is in no section");
            }
        }
    }
}
