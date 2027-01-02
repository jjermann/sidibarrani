using System;
using System.Collections.Generic;
using System.Linq;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Rooms;

namespace SidiBarrani.Tests;

/// <summary>Short words for the tests: seats as numbers, bids as points and type.</summary>
public static class Examples
{
    public static readonly Seat Anna = new(0);
    public static readonly Seat Beat = new(1);
    public static readonly Seat Carla = new(2);
    public static readonly Seat Dario = new(3);

    /// <summary>The person on Anna's seat, and a friend on Beat's.</summary>
    public static readonly Guid Me = Guid.NewGuid();
    public static readonly Guid Friend = Guid.NewGuid();

    public static Answer Bid(int points, GameType type = GameType.Hearts) => Answer.Say(new Bid(points, type));

    /// <summary>`hearts-6 clubs-ace`</summary>
    public static CardSet Cards(string codes) => CardSet.Of(codes.Split(' ').Select(Card.Parse));

    public static Deal SomeDeal(int seed = 1) => Deal.Shuffled(new Random(seed));

    public static Round SomeRound(RuleSet? rules = null) => Round.Start(rules ?? RuleSet.House, SomeDeal(), Anna);

    /// <summary>Tables that play by very different rules.</summary>
    public static IEnumerable<RuleSet> RuleSets()
    {
        yield return RuleSet.House;
        yield return RuleSet.Published;
        yield return RuleSet.House with
        {
            Doubling = Doubling.None,
            General = General.None,
            BidStep = 5,
            Counting = Counting.Points,
            NoTrumpGames = false
        };
        yield return RuleSet.House with
        {
            SidiChance = SidiChance.InTurn,
            AfterPassing = AfterPassing.OutForThisRound,
            NobodyBids = NobodyBids.SameSeatOpens
        };
        yield return RuleSet.Published with { MatchBonus = false, Bid157 = false, Undertrumping = Undertrumping.Always };
    }

    /// <summary>Anna has bid 60 and leads; nobody wanted more. The deal is the first that fits.</summary>
    public static GameState AfterBidding(GameType type, Func<int, bool>? fits = null)
    {
        int seed = Enumerable.Range(1, 10_000).First(fits ?? (_ => true));

        return GameState.Start(RuleSet.House, SomeDeal(seed), Anna)
            .With(Anna, Bid(60, type))
            .With(Beat, Answer.Pass)
            .With(Dario, Answer.Nothing)
            .With(Carla, Answer.Pass)
            .With(Dario, Answer.Pass);
    }

    /// <summary>Two people who are opponents, each with an AI as partner.</summary>
    public static Room Table() => Room.Open("ABC234", Me, "Anna", isShared: true, isListed: true).Sit(Friend, "Beat", Beat);

    /// <summary>Anna and three AIs, and nobody else can come.</summary>
    public static Room Alone() => Room.Open("ABC234", Me, "", isShared: false, isListed: false);

    public static Room Running(Deal? deal = null, RuleSet? rules = null) =>
        Table().Agree(Me, rules ?? RuleSet.House).Ready(Me).Ready(Friend).Deal(deal ?? SomeDeal(), Anna);

    /// <summary>A game of one round that has come to its end, with the last trick put away.</summary>
    public static Room Finished() => Running(rules: RuleSet.House with { Target = 100 }).AfterBidding().AfterCards(36).Cleared();

    extension(Room room)
    {
        /// <summary>This person agrees to the rules as they are.</summary>
        public Room Ready(Guid person) => room.GetReady(person, isReady: true, room.Rules);

        /// <summary>Lets the seats answer that are asked, whoever holds them.</summary>
        public Room After(params Answer[] answers)
        {
            Room current = room;

            foreach (Answer answer in answers)
            {
                current = current.AnswerFor(current.Game!.Round.Asked, answer);
            }

            return current;
        }

        /// <summary>Whoever is asked plays, for 80 points in hearts unless said otherwise, and nobody doubles. At first that is Anna.</summary>
        public Room AfterBidding(Answer? bid = null)
        {
            Room current = room.After(bid ?? Bid(80));

            while (!current.Game!.Round.Bidding.IsOver)
            {
                current = current.After(current.Game.Round.Question == Question.Speak ? Answer.Pass : Answer.Nothing);
            }

            return current;
        }

        /// <summary>The seats that are asked play the first card they may.</summary>
        public Room AfterCards(int count)
        {
            Room current = room;

            for (int i = 0; i < count; i++)
            {
                Seat seat = current.Game!.Round.Asked;
                current = current.AnswerFor(seat, current.Game.Round.AllowedFor(seat)[0]);
            }

            return current;
        }
    }

    extension(GameState game)
    {
        /// <summary>Whoever is asked gives any of the answers that are allowed.</summary>
        public GameState WithAnyAnswer(Random random)
        {
            IReadOnlyList<Answer> allowed = game.Round.AllowedFor(game.Round.Asked);

            return game.With(game.Round.Asked, allowed[random.Next(allowed.Count)]);
        }

        /// <summary>Plays on at random, over as many rounds as it takes.</summary>
        public GameState AtRandom(Random random, Func<GameState, bool> goesOn)
        {
            GameState current = game;

            while (goesOn(current))
            {
                current = current.NeedsDeal ? current.NextRound(Deal.Shuffled(random)) : current.WithAnyAnswer(random);
            }

            return current;
        }
    }

    extension(Round round)
    {
        /// <summary>Lets the seats answer that are asked, one after the other.</summary>
        public Round After(params Answer[] answers)
        {
            Round current = round;

            foreach (Answer answer in answers)
            {
                current = current.With(current.Asked, answer);
            }

            return current;
        }
    }
}
