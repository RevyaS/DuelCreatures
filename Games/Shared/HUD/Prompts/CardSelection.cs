using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames;
using ArC.CardGames.Setup;

/// <summary>
/// The picks of one "pick between <see cref="Minimum"/> and <see cref="Maximum"/>, numbered, then OK" question, in the
/// order they were made: the board's circles (ChooseZones) and a SelectionGrid count and number them the same way.
/// Items are compared by reference. Picking more than the maximum, or picking
/// something not offered, is an error.
/// </summary>
public sealed class CardSelection<T> where T : class
{
    readonly List<T> picks = [];
    readonly Func<IReadOnlyList<T>, bool>? fits;

    /// <summary>The picks answering <paramref name="question"/>: ArC says whether they fit, one by one and together (its CanAnswer).</summary>
    public CardSelection(Choosing<T> question) : this(question.Offered, question.Minimum, question.Maximum, question.CanAnswer) {}

    /// <summary><paramref name="fits"/>: whether the picks fit together, once there are enough; any do when null.</summary>
    public CardSelection(IEnumerable<T> offered, int minimum, int maximum, Func<IReadOnlyList<T>, bool>? fits = null)
    {
        this.fits = fits;
        Offered = offered.ToList();
        if(minimum < 0 || maximum < minimum) throw new ArgumentException($"A selection needs 0 <= minimum <= maximum, got {minimum}-{maximum}");
        Minimum = minimum;
        Maximum = maximum;
    }

    public IReadOnlyList<T> Offered { get; }
    public int Minimum { get; }
    public int Maximum { get; }

    /// <summary>
    /// An item that doesn't fit with the picks so far can't be picked until one is dropped. Only for questions where part of
    /// a right answer is right too (e.g. guards); not where picks fit only once complete (e.g. summon materials).
    /// </summary>
    public bool EachPickMustFit { get; init; }

    /// <summary>The picks, first pick first.</summary>
    public IReadOnlyList<T> Picks => picks;
    public int Count => picks.Count;

    /// <summary>Enough is picked to answer, and the picks fit together. (Too few never do: declining is Cancel's.)</summary>
    public bool CanConfirm => picks.Count >= Minimum && picks.Count <= Maximum && (fits?.Invoke(picks) ?? true);
    /// <summary>Another pick still fits (false: unpicked items can't be picked until one is dropped).</summary>
    public bool CanPickMore => picks.Count < Maximum;

    /// <summary>Picks or drops changed.</summary>
    public event Action? Changed;

    public bool IsPicked(T item) => picks.ContainsSame(item);

    /// <summary>Which pick <paramref name="item"/> was (1, 2, …), or null if it isn't picked.</summary>
    public int? NumberOf(T item)
    {
        var index = picks.FindIndex(pick => pick.IsSame(item));
        return index < 0 ? null : index + 1;
    }

    /// <summary>Whether <paramref name="item"/> could be pressed now: picked ones can be dropped, others picked while there's room (and they fit, with <see cref="EachPickMustFit"/>).</summary>
    public bool CanToggle(T item) => IsPicked(item) || (CanPickMore && Offered.ContainsSame(item) && FitsWithPicks(item));

    private bool FitsWithPicks(T item) => !EachPickMustFit || (fits?.Invoke([ ..picks, item ]) ?? true);

    /// <summary>Drops <paramref name="item"/> if it's picked (later picks move up a number), else picks it. Returns whether it's picked now.</summary>
    public bool Toggle(T item)
    {
        var index = picks.FindIndex(pick => pick.IsSame(item));
        if(index >= 0)
        {
            picks.RemoveAt(index);
            Changed?.Invoke();
            return false;
        }
        if(!Offered.ContainsSame(item)) throw new InvalidOperationException($"{item} isn't one of the {Offered.Count} offered to pick");
        if(!CanPickMore) throw new InvalidOperationException($"{item} can't be picked: {Maximum} already are (the most this asks for)");
        if(!FitsWithPicks(item)) throw new InvalidOperationException($"{item} can't be picked together with {string.Join(", ", picks)}");
        picks.Add(item);
        Changed?.Invoke();
        return true;
    }

    /// <summary>An unpicked item can be picked now: there's room, or only one may be picked and it takes that one's place.</summary>
    public bool CanTakeAnother => CanPickMore || Maximum == 1;

    /// <summary><see cref="Toggle"/>, but where one at most may be picked, another item takes its place.</summary>
    public void Take(T item)
    {
        if(Maximum == 1 && !IsPicked(item)) picks.Clear();
        Toggle(item);
    }

    public void Clear()
    {
        if(picks.Count == 0) return;
        picks.Clear();
        Changed?.Invoke();
    }
}
