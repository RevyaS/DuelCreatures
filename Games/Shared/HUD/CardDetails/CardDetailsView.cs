using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.Rules;
using Godot;

/// <summary>
/// The root of a card details scene. Each game has its own scene, made of parts (ICardDetailPart) placed and styled
/// freely; <see cref="Show"/> passes the card to every part under it. The game's subclass fills the card's values
/// itself (<see cref="ShowValues"/>, into its scene's unique-named nodes) and provides how its skills read
/// (<see cref="SkillText"/>) to the skill parts.
/// </summary>
public partial class CardDetailsView : Control, IProvide<ISkillTextInterpreter>, IProvide<ISkillButtons>, ISkillButtons,
    IProvide<IDetailActions>, IDetailActions, IProvide<ITextIcons>, IProvide<IAttachedToCard>, IAttachedToCard
{
    /// <summary>How this game's skills read; kinds of skills ("Ignition Skill") unless the game says.</summary>
    protected virtual ISkillTextInterpreter SkillText => SkillKindInterpreter.Instance;

    /// <summary>The icons in this game's skill texts; none unless the game says.</summary>
    protected virtual ITextIcons TextIcons => NoTextIcons.Instance;

    ITextIcons IProvide<ITextIcons>.Value() => TextIcons;

    /// <summary>
    /// Whether <paramref name="skill"/> is activated with a button in these details, for the card where it is now
    /// (<paramref name="detail"/>); otherwise it reads as text. Every effect the player activates, unless the game says.
    /// </summary>
    public virtual bool HasButton(ISkill skill, CardDetail detail) => SkillButtons.ManuallyActivated.HasButton(skill, detail);

    ISkillButtons IProvide<ISkillButtons>.Value() => this;

    /// <summary>What the card can do besides its skills, read and used like a skill (none unless the game says).</summary>
    public virtual IEnumerable<DetailAction> ActionsOf(CardDetail detail) => [];

    IDetailActions IProvide<IDetailActions>.Value() => this;

    /// <summary>The attached cards a CardAttachmentsPart lists for <paramref name="card"/> (none unless the game says).</summary>
    public virtual IEnumerable<CardBase> AttachedTo(CardInPlay card) => [];

    IAttachedToCard IProvide<IAttachedToCard>.Value() => this;

    ISkillTextInterpreter IProvide<ISkillTextInterpreter>.Value() => SkillText;

    /// <summary>How this game's skills read, for other UI (e.g. prompts listing skills).</summary>
    public ISkillTextInterpreter SkillTextInterpreter() => SkillText;

    /// <summary>The cards to show in tabs (%Tabs, a CardDetailTabs) for <paramref name="detail"/>, the first one open: none, just the card, unless the game says.</summary>
    protected virtual IReadOnlyList<DetailTab> TabsOf(CardDetail detail) => [];

    /// <summary>What shows now: of several tabs, the open one's card.</summary>
    public CardDetail? Current { get; private set; }

    CardDetailTabs? tabBar;

    public void Show(CardDetail detail)
    {
        // One skill shown alone is that card's
        var tabs = detail.IsFocused ? [] : TabsOf(detail);
        if(tabBar is null && GetNodeOrNull<CardDetailTabs>("%Tabs") is { } found)
        {
            tabBar = found;
            tabBar.Picked += Fill;
        }
        if(tabBar is null && tabs.Count > 0) throw new InvalidOperationException($"{GetPath()}: {detail.Card.Name} has {tabs.Count} tabs; add a {nameof(CardDetailTabs)} named %Tabs to the scene");
        tabBar?.Show(tabs);
        Fill(tabs.Count > 0 ? tabs[0].Detail : detail);
        Show();
    }

    private void Fill(CardDetail detail)
    {
        Current = detail;
        foreach(var part in this.Descendants<ICardDetailPart>()) part.Show(detail);
        ShowValues(detail);
    }

    /// <summary>Fills the game's values of the card (grade, ATK, HP, ...) into its scene's nodes, each with <see cref="SetValue"/>.</summary>
    protected virtual void ShowValues(CardDetail detail) {}

    /// <summary>Shows <paramref name="value"/> in <paramref name="field"/> (relabelled when <paramref name="label"/> is given), or hides it when the card doesn't have it (null).</summary>
    protected static void SetValue(LabelValueContainer field, string? value, string? label = null)
    {
        field.Visible = value is not null;
        if(value is null) return;
        if(label is not null) field.Label = label;
        field.Value = value;
    }

    /// <summary>Shows <paramref name="text"/> in a single <paramref name="label"/>, or hides it when the card doesn't have it (null).</summary>
    protected static void SetValue(Label label, string? text)
    {
        label.Visible = text is not null;
        if(text is not null) label.Text = text;
    }

    /// <summary>An enum value in words: QUICK_PLAY -> "Quick Play".</summary>
    public static string Words(Enum value) => string.Join(' ', value.ToString().Split('_', StringSplitOptions.RemoveEmptyEntries)
        .Select(word => char.ToUpperInvariant(word[0]) + word[1..].ToLowerInvariant()));
}
