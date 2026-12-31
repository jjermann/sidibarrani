using System;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Players.Networks;

/// <summary>A network looking at a bidding. It can look again and again, but only at one at a time.</summary>
public sealed class Look
{
    private const int Suits = 4;
    private const float ShareOfSuits = 0.5f;

    private readonly Network network;
    private readonly Sight sight = new();
    private readonly float[] both;
    private readonly float[] shared;
    private float[][] suits;
    private float[][] nextSuits;
    private float[] table;
    private float[] nextTable;

    public Look(Network network)
    {
        this.network = network;
        both = new float[2 * network.Width];
        shared = new float[network.Width];
        suits = [.. Enumerable.Range(0, Suits).Select(_ => new float[network.Width])];
        nextSuits = [.. suits.Select(suit => new float[suit.Length])];
        table = new float[network.Width];
        nextTable = new float[network.Width];
    }

    /// <summary>Looks at the bidding from a seat, while it goes on or when it is over.</summary>
    public void At(Playout round, Seat own)
    {
        sight.Look(round, own);
        Array.Clear(table);
        network.Table.AddMarks(sight[Suits], table);

        for (int suit = 0; suit < Suits; suit++)
        {
            table.CopyTo(suits[suit], 0);
            network.Suit.AddMarks(sight[suit], suits[suit]);
            Bend(suits[suit]);
        }

        Bend(table);

        foreach (Network.Exchange exchange in network.Exchanges)
        {
            Tell(exchange);
        }

        AddSuitsTo(table);
    }

    /// <summary>What a call will bring.</summary>
    public float ValueOf(Answer call) =>
        call.Bid is not { Type: GameType type } ? network.LastOfTable.Output(table, call.Number - Card.Count)
        : type.HasTrump ? network.LastOfSuit.Output(suits[(int)type], call.Height)
        : network.LastOfTable.Output(table, Network.OtherCalls + ((type - GameType.Obenabe) * Network.Heights) + call.Height);

    /// <summary>The call that will bring most to the seat that is asked.</summary>
    public Answer Best(Playout round)
    {
        At(round, round.Bidding.Asked);
        Answer best = Answer.Pass;
        float highest = float.MinValue;

        foreach (Answer call in round.Bidding.Allowed())
        {
            float value = ValueOf(call);
            best = value > highest ? call : best;
            highest = Math.Max(highest, value);
        }

        return best;
    }

    /// <summary>How likely another seat holds a hidden card, compared with the most likely one.</summary>
    public double LikelihoodOf(Card card, int stepsAfter)
    {
        int first = Network.Heights + ((int)card.Rank * Network.Others);
        float[] three = [.. Enumerable.Range(first, Network.Others).Select(output => network.LastOfSuit.Output(suits[(int)card.Suit], output))];

        return Math.Exp(three[stepsAfter - 1] - three.Max());
    }

    private void Tell(Network.Exchange exchange)
    {
        Array.Clear(both);
        AddSuitsTo(both.AsSpan(0, network.Width));
        table.CopyTo(both, network.Width);
        Array.Clear(shared);
        exchange.ToSuits.AddTo(both, shared);
        Array.Clear(nextTable);
        exchange.ToTable.AddTo(both, nextTable);
        Bend(nextTable);

        for (int suit = 0; suit < Suits; suit++)
        {
            shared.CopyTo(nextSuits[suit], 0);
            exchange.Own.AddTo(suits[suit], nextSuits[suit]);
            Bend(nextSuits[suit]);
        }

        (suits, nextSuits) = (nextSuits, suits);
        (table, nextTable) = (nextTable, table);
    }

    private void AddSuitsTo(Span<float> values)
    {
        foreach (float[] suit in suits)
        {
            NetworkLayer.Add(suit, ShareOfSuits, values);
        }
    }

    // Between two layers what is negative becomes zero: without that all layers together could do no more than one.
    private static void Bend(float[] values)
    {
        Span<Vector<float>> many = MemoryMarshal.Cast<float, Vector<float>>(values.AsSpan());

        for (int i = 0; i < many.Length; i++)
        {
            many[i] = Vector.Max(many[i], Vector<float>.Zero);
        }

        for (int i = many.Length * Vector<float>.Count; i < values.Length; i++)
        {
            values[i] = Math.Max(values[i], 0);
        }
    }
}
