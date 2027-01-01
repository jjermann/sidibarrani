using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;
using SidiBarrani.Players.Networks;

namespace SidiBarrani.Training;

/// <summary>
/// A stranger to practise with: somebody who simply bids what the hand is worth, without agreements. Whoever bids a type first says with
/// its height what they expect of it, and whoever raises it that their hand brings more than usual. Only one sign is common among people:
/// with the Puur of the partner's suit one raises by two steps instead of one.
/// </summary>
/// <param name="cards">Plays the cards for them; what that one would bid does not matter.</param>
public sealed class PlainPerson(IBrain cards) : IBrain
{
    // As long as nobody forces more, a bid stays so many points below what one expects, and that is how the partner reads it.
    private const double Reserve = 40;

    // Whoever expects less than that passes.
    private const double Least = 85;

    // The steps of a raise that tells of the Puur, or of a very strong hand.
    private const int Jump = 2;

    // By so much a bid of the others has to be too high for a Sidi, and the own one too low for a Barrani.
    private const double ForSidi = 15;
    private const double ForBarrani = 30;

    // Everybody is a bit different, and expects up to so much more or less than the sum says.
    private const double MostBoldness = 10;

    // What the words of the others tell, in points: whoever had to go over the other team has kept less back, and each step of a raise
    // stands for a better hand. The other team makes more the higher it bids, and less the better the own hand is in its type. Measured on
    // 100,000 deals among four such people, by what a type brings if it is played as things stand, so that they are right on average.
    private const double ReserveWhenForced = 25;
    private const double PerStep = 15;
    private const double OtherTeamAtLeast = 85;
    private const double PerPointTheyBid = 0.3;
    private const double TakenByOwnHand = 0.8;

    private IBrain Cards { get; } = cards;

    public float[] ValuesOfCalls(IReadOnlyList<PracticeRound> asked, SightBuffer sights)
    {
        float[] values = new float[asked.Count * Network.Calls];
        Parallel.For(0, asked.Count, i =>
        {
            Answer call = CallOf(asked[i].Round, asked[i].Calls);
            values[(i * Network.Calls) + call.Number - Card.Count] = 1;
        });

        return values;
    }

    public byte[] BestCards(SightBuffer sights, long[] allowed) => Cards.BestCards(sights, allowed);

    /// <summary>What the person says who is asked, by nothing but their own hand, the rules and what everybody has heard.</summary>
    /// <param name="round">The round, still in the bidding.</param>
    /// <param name="allowed">What may be said: first how to stay silent, at the end the bids from low to high.</param>
    public static Answer CallOf(Playout round, IReadOnlyList<Answer> allowed)
    {
        CardSet hand = round.DealtTo(round.Asked);
        double boldness = BoldnessOf(hand);

        if (round.Bidding.Highest is { } bid)
        {
            if (allowed.Contains(Answer.Sidi) && IsTooHigh(round, hand, bid, boldness))
            {
                return Answer.Sidi;
            }

            if (allowed.Contains(Answer.Barrani) && Expected(round, hand, bid.Type) - bid.Points + boldness > ForBarrani)
            {
                return Answer.Barrani;
            }
        }

        return BidOf(round, allowed, hand, boldness) is { } own ? Answer.Say(own) : allowed[0];
    }

    // Whoever bids a Match mostly has it, and a single trick brings it down: so it takes one that is sure.
    private static bool IsTooHigh(Playout round, CardSet hand, Bid bid, double boldness) =>
        bid.Points > CardValues.AllPoints
            ? HandWorth.HasSureTrick(hand, bid.Type, leads: round.Bidding.FirstLeader == round.Asked)
            : bid.Points - ExpectedByOthers(bid, hand) + boldness > ForSidi;

    private static Bid? BidOf(Playout round, IReadOnlyList<Answer> allowed, CardSet hand, double boldness)
    {
        ILookup<GameType, Bid> bids = allowed.Select(answer => answer.Bid).OfType<Bid>().ToLookup(bid => bid.Type);
        (double expected, GameType type) = bids
            .Select(ofType => (Expected(round, hand, ofType.Key) + boldness, ofType.Key))
            .DefaultIfEmpty()
            .Max();

        if (expected < Least)
        {
            return null;
        }

        if (HandWorth.IsEverything(hand, type))
        {
            return bids[type].Last();
        }

        Seat own = round.Asked;
        Bid[] steps = [.. bids[type].Where(bid => bid.Points <= RuleSet.HighestPlainBid)];
        int natural = steps.Count(bid => bid.Points <= expected - Reserve);
        int most = steps.Count(bid => bid.Points <= expected);
        bool isOurs = round.Bidding.Highest is not null && round.Bidding.HighestBy.Team == own.Team;
        bool isOwn = round.Calls.Any(call => IsBid(call, own, type));
        bool isPartners = !isOwn && round.Calls.Any(call => IsBid(call, own.Partner, type));
        bool hasPuur = isPartners && type.HasTrump && hand.Contains(Card.Of((Suit)type, Rank.Jack));

        // Whoever bids a type first says at once what it is worth to them; after that it goes up step by step, unless there is a reason to
        // jump. To go over the others, or to tell of the Puur, one goes as far as the hand carries, otherwise only as far as is natural.
        int wanted = isOwn ? 1 : !isPartners ? Math.Max(1, natural) : hasPuur || natural > Jump ? Jump : 1;
        int step = Math.Min(wanted, isOurs && !hasPuur ? natural : most);

        return step > 0 ? steps[step - 1] : null;
    }

    // What the own team makes in a type, by the own hand and what was said about it.
    private static double Expected(Playout round, CardSet hand, GameType type)
    {
        Seat own = round.Asked;

        if (round.Bidding.Highest is { } highest && highest.Type == type && round.Bidding.HighestBy.Team != own.Team)
        {
            return CardValues.AllPoints - ExpectedByOthers(highest, hand);
        }

        List<Step> bids = [.. round.Calls.Where(call => call.Answer.Kind == AnswerKind.Bid)];
        int ownFirst = bids.FindIndex(bid => IsBid(bid, own, type));
        int shown = bids.FindLastIndex(ownFirst < 0 ? bids.Count - 1 : ownFirst, bid => IsBid(bid, own.Partner, type));

        if (shown >= 0)
        {
            bool isForced = shown > 0 && bids[shown - 1].Seat.Team != own.Team;

            return PointsOf(bids[shown]) + (isForced ? ReserveWhenForced : Reserve) + HandWorth.BeyondUsual(hand, type);
        }

        int raise = ownFirst < 0 ? -1 : bids.FindIndex(ownFirst, bid => IsBid(bid, own.Partner, type));
        int raisedBy = raise < 0 ? 0 : (PointsOf(bids[raise]) - PointsOf(bids[raise - 1])) / round.Rules.BidStep;

        return HandWorth.Of(hand, type) + (PerStep * Math.Min(Jump, raisedBy));
    }

    private static double ExpectedByOthers(Bid bid, CardSet hand) =>
        OtherTeamAtLeast + (PerPointTheyBid * bid.Points) - (TakenByOwnHand * HandWorth.BeyondUsual(hand, bid.Type));

    private static bool IsBid(Step call, Seat by, GameType type) => call.Seat == by && call.Answer.Bid?.Type == type;

    private static int PointsOf(Step bid) => bid.Answer.Bid?.Points ?? 0;

    // Drawn from the cards of the hand: so it stays the same through a round, and in all rounds that go on from it.
    private static double BoldnessOf(CardSet hand)
    {
        const ulong Shuffle = 0x9E3779B97F4A7C15;

        return MostBoldness * ((2.0 * (hand.Bits * Shuffle) / ulong.MaxValue) - 1);
    }
}
