using System;
using System.Collections.Generic;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rooms;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;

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

    public static Deal SomeDeal(int seed = 1) => Deal.Shuffled(new Random(seed));

    public static Round SomeRound(RuleSet? rules = null) => Round.Start(rules ?? RuleSet.House, SomeDeal(), Anna);

    /// <summary>Two people and two AIs, partners of different kinds.</summary>
    public static Room Table() => Room.Open("ABC234", isListed: true)
        .Sit(Me, "Anna", Anna).Sit(Friend, "Beat", Beat).FillWithAi(Me, AiSettings.Default);

    public static Room Running() => Table().GetReady(Me, isReady: true).GetReady(Friend, isReady: true).Deal(SomeDeal(), Anna);

    extension(Room room)
    {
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

        /// <summary>Anna plays for 80 points in hearts, and nobody doubles.</summary>
        public Room AfterBidding() => room.After(Bid(80), Answer.Pass, Answer.Nothing, Answer.Pass, Answer.Pass);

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
