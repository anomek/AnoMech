using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Core.Scenarios.Rolls;

// An assignment a relation can refer to.
public interface IAssignment
{
    // For each copy of `card` here, the relations its holder answers to; holding `card` means
    // satisfying one of these.
    internal IEnumerable<IReadOnlyList<Relation>> RelationsOf(object card);
}

// Deals its cards in order, each to a party member picked with equal chance from those still
// allowed to take it; whoever is left gets none. Pinned cards are dealt first.
public sealed class Assignment<TCard> : Roll<Assigned<TCard>>, IAssignment, IPerPlayer where TCard : notnull
{
    private readonly IReadOnlyList<(TCard Card, Relation? Relation)> deck;
    private readonly IReadOnlyList<TCard> distinctCards;
    private readonly IReadOnlyList<string> cardLabels;
    private readonly string noCardLabel;
    private readonly IReadOnlyList<Relation> relations;

    internal Assignment(IReadOnlyList<(TCard Card, Relation? Relation)> deck, string? label = null,
                        IReadOnlyList<string>? cardLabels = null, string noCardLabel = "None",
                        IReadOnlyList<Relation>? relations = null) : base(label)
    {
        if (deck.Count is 0 or > 8)
            throw new ArgumentException($"An assignment deals 1 to 8 cards, not {deck.Count}.");
        this.deck = deck;
        distinctCards = deck.Select(entry => entry.Card).Distinct().ToList();
        if (cardLabels != null && cardLabels.Count != distinctCards.Count)
            throw new ArgumentException($"{label}: {cardLabels.Count} labels for {distinctCards.Count} cards.");
        this.cardLabels = cardLabels ?? distinctCards.Select(RollLabels.Of).ToList();
        this.noCardLabel = noCardLabel;
        this.relations = relations ?? [];
    }

    // Gives the assignment a settings row: the player's own card. Without card labels it keeps the
    // ones it has.
    public Assignment<TCard> Ui(string label, params string[] cardLabels)
        => new(deck, label, cardLabels.Length == 0 ? this.cardLabels : cardLabels, noCardLabel, relations);

    // Nobody holding one of `cards` in `other` (any card, without them) gets a card here. `other`
    // must be declared first.
    public Assignment<TCard> Except<TOther>(Assignment<TOther> other, params TOther[] cards) where TOther : notnull
        => With(Relation.Except(other, cards));

    // Only someone holding one of `cards` in `other` (any card, without them) gets a card here.
    public Assignment<TCard> Among<TOther>(Assignment<TOther> other, params TOther[] cards) where TOther : notnull
        => With(Relation.Among(other, cards));

    private Assignment<TCard> With(Relation relation) => new(deck, Label, cardLabels, noCardLabel, [.. relations, relation]);

    IEnumerable<IReadOnlyList<Relation>> IAssignment.RelationsOf(object card)
        => deck.Where(entry => Equals(entry.Card, card))
               .Select(entry => (IReadOnlyList<Relation>)relations.Append(entry.Relation).OfType<Relation>().ToList());

    private bool Partial => deck.Count < 8;

    internal override IReadOnlyList<object> Options
        => [.. distinctCards.Cast<object>(), .. Partial ? new[] { RollPins.NoCard } : []];

    internal override IReadOnlyList<string> OptionLabels
        => [.. cardLabels, .. Partial ? new[] { noCardLabel } : []];

    internal override object Draw(RollContext context)
    {
        var name = Label ?? typeof(TCard).Name;
        var demands = context.Demands(this);

        bool Allowed(PartyRole role, (TCard Card, Relation? Relation) entry)
            => relations.Append(entry.Relation).OfType<Relation>().All(relation => relation.Allows(context.Held(relation.Other, role)))
               && demands.Where(demand => demand.Role == role)
                         .All(demand => demand.Copies.Any(copy => copy.All(relation => relation.Allows(entry.Card))));

        var left = deck.ToList();
        var dealt = new Dictionary<PartyRole, object>();

        void Deal(PartyRole role, (TCard Card, Relation? Relation) entry)
        {
            left.Remove(entry);
            dealt[role] = entry.Card;
        }

        foreach (var (role, card) in context.Pins.Seats(this, context.Player))
        {
            if (card == RollPins.NoCard)
            {
                dealt[role] = card;
                continue;
            }
            var fitting = left.Where(entry => Equals(entry.Card, card) && Allowed(role, entry)).ToList();
            if (fitting.Count == 0)
                throw new InvalidOperationException($"{name}: {role} can't be pinned to {card}.");
            Deal(role, fitting[0]);
        }

        // A member pinned in a later roll that only takes holders of some card here gets one of those first.
        foreach (var role in demands.Where(demand => demand.Copies.All(copy => copy.Any(relation => relation.IsAmong)))
                                    .Select(demand => demand.Role).Distinct())
        {
            if (dealt.ContainsKey(role)) continue;
            var fitting = left.Where(entry => Allowed(role, entry)).ToList();
            if (fitting.Count == 0)
                throw new InvalidOperationException($"{name}: nothing is left that {role}'s later pins need.");
            Deal(role, fitting[context.Rng.Next(fitting.Count)]);
        }

        // A card nobody can take means the assignment's relations are wrong, not bad luck.
        foreach (var entry in left.ToList())
        {
            var candidates = Enum.GetValues<PartyRole>().Where(role => !dealt.ContainsKey(role) && Allowed(role, entry)).ToList();
            if (candidates.Count == 0)
                throw new InvalidOperationException($"{name}: nobody left can take {entry.Card}.");
            Deal(candidates[context.Rng.Next(candidates.Count)], entry);
        }

        var order = context.Rng.Shuffle(Enum.GetValues<PartyRole>()).ToList();
        PlacePinnedCopies(order, dealt, context.Pins.Copies(this), name);
        return new Assigned<TCard>(order, dealt.Where(d => d.Value != RollPins.NoCard).ToDictionary(d => d.Key, d => (TCard)d.Value));
    }

    // Moves a seat pinned to a particular copy of its card to that place among the card's holders;
    // the others keep their random places around it.
    private static void PlacePinnedCopies(List<PartyRole> order, IReadOnlyDictionary<PartyRole, object> dealt,
                                          IReadOnlyDictionary<PartyRole, int> pinned, string name)
    {
        foreach (var card in pinned.Keys.Select(role => dealt[role]).Distinct())
        {
            var places = Enumerable.Range(0, order.Count).Where(i => Equals(dealt.GetValueOrDefault(order[i]), card)).ToList();
            var arranged = new PartyRole?[places.Count];
            foreach (var (role, index) in pinned.Where(p => Equals(dealt[p.Key], card)))
            {
                if (index < 0 || index >= places.Count || arranged[index] != null)
                    throw new InvalidOperationException($"{name}: {role} can't hold copy {index} of {card}.");
                arranged[index] = role;
            }
            var rest = new Queue<PartyRole>(places.Select(i => order[i]).Where(role => !arranged.Contains(role)));
            for (var k = 0; k < places.Count; k++)
                order[places[k]] = arranged[k] ?? rest.Dequeue();
        }
    }
}

internal interface IAssigned
{
    // Null: no card.
    object? CardOf(PartyRole role);
}

// Who got which card. Holders come in a random order of their own, for a mechanic that ranks them;
// enumerating gives each holder with their card in that order.
public sealed class Assigned<TCard> : IAssigned, IEnumerable<(PartyRole Role, TCard Card)> where TCard : notnull
{
    private readonly IReadOnlyList<PartyRole> order;
    private readonly IReadOnlyDictionary<PartyRole, TCard> cards;

    internal Assigned(IReadOnlyList<PartyRole> order, IReadOnlyDictionary<PartyRole, TCard> cards)
    {
        this.order = order;
        this.cards = cards;
    }

    public bool Holds(PartyRole role) => cards.ContainsKey(role);

    public bool Holds(PartyRole role, TCard card) => cards.TryGetValue(role, out var held) && Equals(held, card);

    public bool TryGet(PartyRole role, out TCard card) => cards.TryGetValue(role, out card!);

    object? IAssigned.CardOf(PartyRole role) => cards.TryGetValue(role, out var card) ? card : null;

    public IReadOnlyList<PartyRole> Holders() => order.Where(cards.ContainsKey).ToList();

    public IEnumerator<(PartyRole Role, TCard Card)> GetEnumerator()
        => Holders().Select(role => (role, cards[role])).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public override string ToString()
        => string.Join(", ", Holders().Select(role => $"{role} {RollLabels.Of(cards[role])}"));

    public IReadOnlyList<PartyRole> Holders(TCard card) => order.Where(role => Holds(role, card)).ToList();

    // Every holder, card by card in `cards`' order.
    public IReadOnlyList<PartyRole> HoldersInOrder(params TCard[] cards) => cards.SelectMany(Holders).ToList();

    public PartyRole Holder(TCard card)
        => Holders(card) is [var only] ? only : throw new InvalidOperationException($"{card} is dealt more than once.");

    // The one member dealt a card, for an assignment of a single card.
    public PartyRole Holder()
        => Holders() is [var only] ? only : throw new InvalidOperationException("More than one member holds a card.");
}
