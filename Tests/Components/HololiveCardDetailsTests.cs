using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using ArC.CardGames.Hololive.Bots;
using GdUnit4;
using Godot;

/// <summary>A member's details list what's attached to it, except its cheers, where there's something to list them on.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed partial class HololiveCardDetailsTests : ComponentTestBase
{
    const string Details = "res://Games/Hololive/HUD/CardDetails/HololiveCardDetails.tscn";

    sealed partial class Lister : Control, IProvide<ICardLister>, ICardLister
    {
        public IReadOnlyList<CardBase>? Listed { get; private set; }
        ICardLister IProvide<ICardLister>.Value() => this;
        public void List(string title, IReadOnlyList<CardBase> cards) => Listed = cards;
        public void List(string title, ICardSpace zone) => Listed = ZoneSnapshot.Of(zone).Cards.Select(card => card.Card).ToList();
    }

    [TestCase(Timeout = 60000)]
    public async Task TheButtonListsWhatIsAttached_ButNotTheCheers()
    {
        var (member, zone) = await MemberWithAttachments();
        var lister = new Lister();
        Stage.AddChild(lister);
        var details = GD.Load<PackedScene>(Details).Instantiate<HololiveCardDetails>();
        lister.AddChild(details);
        details.Position = new(40, 40);
        details.Size = new(900, 400);

        details.Show(new CardDetail(member.Card, zone, []));
        await LaidOut();
        var button = details.Descendants<CardAttachmentsPart>().Single();
        Check(button.IsVisibleInTree(), "no button for a member with cards attached");
        Check(button.GlobalPosition.Y >= details.GetGlobalRect().End.Y, $"the button {button.GetGlobalRect()} covers the details {details.GetGlobalRect()}");
        await Tap(button.GetGlobalRect().GetCenter());
        SameCards([ ..member.Attached(HololiveAttachments.Supports).Cards, ..member.Attached(HololiveAttachments.Stack).Cards.Reverse() ],
            lister.Listed ?? [], "the cards listed");

        details.Show(new CardDetail(member.Card));
        Check(!button.Visible, "a button for a card that isn't in play");
    }

    // Every art deals this much more than printed
    sealed partial class Damages(int more) : Control, IProvide<IArtDamages>, IArtDamages
    {
        IArtDamages IProvide<IArtDamages>.Value() => this;
        public int DamageOf(CardInPlay member, HololiveArt art) => art.Damage + more;
    }

    [TestCase(20, Timeout = 60000)]
    [TestCase(0, Timeout = 60000)]
    public async Task AnArtsDamageCountsEffects_OnTheStageOnly(int more)
    {
        var (member, zone) = await MemberWithAttachments();
        var art = ((HololiveMemberCard)member.Card).Arts[0];
        var damages = new Damages(more);
        Stage.AddChild(damages);
        var bubble = GD.Load<PackedScene>("res://Games/Hololive/HUD/HololiveArtsBubble.tscn").Instantiate<CardBubble>();
        var part = bubble.Descendants<HololiveArtsPart>().Single();
        part.Owner = null;
        part.GetParent().RemoveChild(part);
        bubble.Free();
        damages.AddChild(part);

        part.Show(new CardDetail(member.Card, zone, []));
        ShowsDamage($"{art.Damage + more}", more > 0 ? part.RaisedColor : part.DamageColor);
        part.Show(new CardDetail(member.Card));
        ShowsDamage($"{art.Damage}", part.DamageColor);

        void ShowsDamage(string text, Color color)
        {
            var label = part.GetChildren().First().Descendants<Label>().First(label => label.HorizontalAlignment == HorizontalAlignment.Right);
            Same(text, label.Text, "the damage");
            Same(color, label.GetThemeColor("font_color"), "its colour");
        }
    }

    [TestCase(0)]
    [TestCase(90)]
    [TestCase(180)]
    public async Task ArtsPlusShowsOnTheCard_UprightWhicheverWayItIsTurned(int turned)
    {
        var (member, _) = await MemberWithAttachments();
        var card = (HololiveCardComponent)CardScenes.Create(member.Card);
        Stage.AddChild(card);
        card.RotationDegrees = turned;
        var mark = card.Descendants<ArtsPlusMark>().Single();
        Check(!mark.Visible, "a card not in play has Arts+");

        card.ShowInPlay(new MemberState([], 100, 0, ArtsPlus: 30));
        await LaidOut();
        var value = mark.GetNode<Label>("%Value");
        Check(mark.Visible, "no mark for Arts+30");
        Same("Arts +30", value.Text, "the tag");
        Near(0, value.GetGlobalTransform().Rotation, "the tag's turn on the screen", within: 0.01f);

        card.ShowsStats = false;
        Check(mark.Visible, "it goes where the slot shows the stats");
        card.IsFront = false;
        Check(!mark.Visible, "a face-down card shows it");
        card.IsFront = true;
        card.ShowInPlay(new MemberState([], 100, 0, ArtsPlus: 0));
        Check(!mark.Visible, "it stays once the Arts+ is over");
    }

    [TestCase(Timeout = 60000)]
    public async Task NoButtonWithNothingToListThemOn()
    {
        var (member, zone) = await MemberWithAttachments();
        var details = await Put<HololiveCardDetails>(Details, 900, _ => {});
        details.Show(new CardDetail(member.Card, zone, []));
        Check(!details.Descendants<CardAttachmentsPart>().Single().Visible, "a button that does nothing");
    }

    // A game may end, or go on, without one: a few are played
    private static async Task<(CardInPlay Member, IFieldSpace Zone)> MemberWithAttachments()
    {
        for(int game = 0; game < 20; game++)
        {
            var session = new HololiveSessionBuilder()
                .Player1(TokinoSoraDeckBot.Profile(), services => new TokinoSoraDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
                .Player2(AZKiDeckBot.Profile(), services => new AZKiDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
                .Build().Session;
            await session.StartGame();
            for(int phase = 0; phase < 100 && !session.IsGameOver(); phase++)
            {
                await session.ExecutePhase();
                foreach(var zone in new[] { session.Game.Board.Player1Area, session.Game.Board.Player2Area }.SelectMany(area => area.Zones).OfType<IFieldSpace>())
                {
                    var member = zone.CardsInPlay.FirstOrDefault(card => card.Card is HololiveMemberCard
                        && card.Attached(HololiveAttachments.Cheers).Count > 0
                        && card.Attached(HololiveAttachments.Supports).Count + card.Attached(HololiveAttachments.Stack).Count > 0);
                    if(member is not null) return (member, zone);
                }
            }
        }
        throw new System.InvalidOperationException("No member got a cheer and another card");
    }
}
