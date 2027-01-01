using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;

namespace SidiBarrani.Server.Rooms;

/// <summary>
/// A table with its four seats, the agreed settings and the running game. Pure like the game: every command gives a new room or is
/// refused. What stands against a command is asked here alone, by the command itself and by the screen that offers it. Time, connections
/// and the AI's answers are the business of <see cref="RoomHost"/>.
/// </summary>
public sealed record Room
{
    private const int LongestName = 20;

    private static readonly ImmutableArray<RuleSet?> Nobody = [null, null, null, null];

    private static readonly string[] AiNames =
        ["Vreni", "Köbi", "Trudi", "Ueli", "Heidi", "Ruedi", "Rösli", "Sepp", "Annegret", "Hansruedi", "Margrit", "Fritz"];

    private Room(string code, bool isListed)
    {
        Code = code;
        IsListed = isListed;
    }

    public string Code { get; }

    public bool IsListed { get; private init; }

    public RuleSet Rules { get; private init; } = RuleSet.House;

    /// <summary>Who has changed the rules last, also if they have left since; null if nobody has.</summary>
    public PersonHolder? RulesBy { get; private init; }

    public Pace Pace { get; private init; } = new();

    public ImmutableArray<Holder?> Holders { get; private init; } = [null, null, null, null];

    /// <summary>
    /// Who wants to go on by the rules as they are. Other rules take that back, and if they are set back it counts again.
    /// </summary>
    public IReadOnlyList<Seat> Ready => [.. Seat.All.Where(IsReady)];

    public GameState? Game { get; private init; }

    public bool IsPlaying => Game is { Winner: null };

    /// <summary>All seats are held, somebody wants to go on and nobody who is there does not: the server deals.</summary>
    public bool NeedsDeal => IsFull && (!IsPlaying || Game!.NeedsDeal) && Ready.Count > 0 && !NotReady.Any();

    /// <summary>
    /// The people who have not agreed yet to the next cards. A game does not begin without somebody who has only gone for a moment; once it
    /// runs, nobody waits for somebody who is away, or who has only come during the round.
    /// </summary>
    public IEnumerable<Seat> NotReady =>
        Seat.All.Where(seat => HolderOf(seat) is PersonHolder
            && (IsPlaying ? !IsReady(seat) && IsThere(seat) && HasCards(seat) : !IsReady(seat) || !IsThere(seat)));

    /// <summary>
    /// The people who are there and keep others waiting: whoever is asked, or is not ready although somebody else is and the table is full.
    /// Whoever plays alone against AIs has all the time in the world.
    /// </summary>
    public IReadOnlyList<Seat> KeepWaiting
    {
        get
        {
            List<Seat> wanted = Game is { Round.IsOver: false } ? AiOf(Game.Round.Asked) is null ? [Game.Round.Asked] : []
                : Ready.Count == 0 || !IsFull ? []
                : [.. NotReady];

            return Seat.All.Any(seat => IsThere(seat) && !wanted.Contains(seat)) ? [.. wanted.Where(IsThere)] : [];
        }
    }

    /// <summary>A full trick lies on the table until it is put away or the next card is played.</summary>
    public bool HasFullTrick => Game is { Round.IsTrickFull: true } && !IsCleared;

    /// <summary>Somebody is there who waits for the next deal. They do not see a full trick, so they cannot put it away.</summary>
    public bool HasNewcomers => Seat.All.Any(seat => IsThere(seat) && !HasCards(seat));

    /// <summary>Somebody is there who sees the cards.</summary>
    public bool HasPlayers => Seat.All.Any(seat => IsThere(seat) && HasCards(seat));

    private bool IsFull => Holders.All(holder => holder is not null);

    private bool IsCleared { get; init; }

    // For every seat the rules by which somebody there wants to play.
    private ImmutableArray<RuleSet?> Agreed { get; init; } = Nobody;

    // Who got the cards at the last deal, seat by seat. Only they ever see them.
    private ImmutableArray<Guid?> DealtTo { get; init; } = [null, null, null, null];

    public static Room Open(string code, bool isListed) => new(code, isListed);

    public Holder? HolderOf(Seat seat) => Holders[seat.Number];

    public Seat? SeatOf(Guid person) =>
        Seat.All.Cast<Seat?>().FirstOrDefault(seat => HolderOf(seat!.Value) is PersonHolder holder && holder.Id == person);

    /// <summary>The seat whose cards somebody was dealt before they left the running game: there they can simply go on.</summary>
    public Seat? LeftBy(Guid person) =>
        IsPlaying && SeatOf(person) is null ? Seat.All.Cast<Seat?>().FirstOrDefault(seat => DealtTo[seat!.Value.Number] == person) : null;

    public bool IsReady(Seat seat) => Agreed[seat.Number] == Rules;

    /// <summary>
    /// The game as this person may see it, or null. Whoever comes during a round sees nothing of it: otherwise one could sit down for a
    /// look at the cards of every AI, one after the other.
    /// </summary>
    public GameView? ViewFor(Guid person) =>
        Game is { } game && SeatOf(person) is { } seat && DealtTo[seat.Number] == person ? GameView.Of(game, seat) : null;

    /// <summary>
    /// What stands against taking a seat. Before a game it has to be free, in a running one somebody new can take over from an AI.
    /// </summary>
    public Refusal? AgainstSitting(Guid person, Seat seat) =>
        IsPlaying && SeatOf(person) is not null ? Refusal.GameIsRunning
        : HolderOf(seat) is PersonHolder || (!IsPlaying && HolderOf(seat) is not null) ? Refusal.SeatTaken
        : null;

    /// <summary>
    /// Takes a seat, or changes to another one. In a running game the AI plays the round to its end, and the next cards are theirs.
    /// </summary>
    public Room Sit(Guid person, string name, Seat seat)
    {
        string trimmed = name.Trim();
        Refuse(trimmed.Length is 0 or > LongestName ? Refusal.NameMissing : AgainstSitting(person, seat));
        Room free = SeatOf(person) is { } old ? With(old, null) with { Agreed = Agreed.SetItem(old.Number, null) } : this;
        PersonHolder holder = new(person, trimmed) { StandIn = DealtTo[seat.Number] == person ? null : AiOf(seat) };

        return free.With(seat, holder);
    }

    /// <summary>Gives the seat back. In a running game an AI takes over, so that the others can finish.</summary>
    public Room Leave(Guid person)
    {
        Seat seat = SeatOrRefuse(person);
        AiSettings settings = PersonAt(seat)?.StandIn ?? AiSettings.Default;
        Holder? successor = IsPlaying ? new Holder(new AiHolder(settings, FreeAiName())) : (Holder?)null;

        return With(seat, successor) with { Agreed = Agreed.SetItem(seat.Number, null) };
    }

    public Refusal? AgainstAi(Guid person, Seat seat) =>
        SeatOf(person) is null ? Refusal.NoSeat
        : IsPlaying ? Refusal.GameIsRunning
        : HolderOf(seat) is PersonHolder ? Refusal.SeatTaken
        : null;

    public Room PutAi(Guid person, Seat seat, AiSettings settings)
    {
        Refuse(AgainstAi(person, seat) ?? (settings.IsValid ? null : Refusal.SettingNotPossible));

        // Changing the settings of an AI does not make it somebody else.
        return With(seat, new AiHolder(settings, HolderOf(seat) is AiHolder ai ? ai.Name : FreeAiName()));
    }

    public Room FillWithAi(Guid person, AiSettings settings) =>
        Seat.All.Where(seat => HolderOf(seat) is null).Aggregate(this, (room, seat) => room.PutAi(person, seat, settings));

    /// <summary>What stands against freeing a seat. Somebody who lost the connection keeps theirs as long as the game runs.</summary>
    public Refusal? AgainstClearing(Guid person, Seat seat) =>
        SeatOf(person) is null ? Refusal.NoSeat
        : IsPlaying ? Refusal.GameIsRunning
        : HolderOf(seat) is null || SeatOf(person) == seat ? Refusal.NotAllowedNow
        : IsThere(seat) ? Refusal.SeatTaken
        : null;

    /// <summary>Frees a seat that an AI holds, or a person who is no longer there.</summary>
    public Room Clear(Guid person, Seat seat)
    {
        Refuse(AgainstClearing(person, seat));

        return With(seat, null) with { Agreed = Agreed.SetItem(seat.Number, null) };
    }

    public Refusal? AgainstChangingRules(Guid person) =>
        SeatOf(person) is null ? Refusal.NoSeat : IsPlaying ? Refusal.GameIsRunning : null;

    /// <summary>Changes the settings between two games. Everybody has to agree to them, also whoever changes them.</summary>
    public Room Agree(Guid person, RuleSet rules)
    {
        RuleSet changed = rules.ChangedFrom(Rules);
        Refuse(AgainstChangingRules(person) ?? (changed.FirstProblem() is null ? null : Refusal.SettingNotPossible));

        Seat seat = SeatOrRefuse(person);

        return changed == Rules
            ? this
            : this with { Rules = changed, RulesBy = PersonAt(seat), Agreed = Agreed.SetItem(seat.Number, null) };
    }

    public Room ChangePace(Guid person, Pace pace)
    {
        SeatOrRefuse(person);

        return this with { Pace = pace };
    }

    /// <summary>Whether the lobby shows the table to everybody, or only its link leads here.</summary>
    public Room ChangeListing(Guid person, bool isListed)
    {
        SeatOrRefuse(person);

        return this with { IsListed = isListed };
    }

    public Refusal? AgainstGettingReady(Guid person) =>
        SeatOf(person) is null ? Refusal.NoSeat : IsPlaying && !Game!.NeedsDeal ? Refusal.NotAllowedNow : null;

    /// <summary>"I am ready": for the first round, the next round or another game, by the rules this person has seen.</summary>
    public Room GetReady(Guid person, bool isReady, RuleSet rules)
    {
        Refuse(AgainstGettingReady(person) ?? (isReady && rules != Rules ? Refusal.TooLate : null));

        return this with { Agreed = Agreed.SetItem(SeatOrRefuse(person).Number, isReady ? rules : null) };
    }

    public Room Deal(Deal deal, Seat firstOpener) => this with
    {
        Agreed = Nobody,
        IsCleared = false,
        Holders =
        [
            .. Holders.Select(holder => holder is PersonHolder { IsPresent: true } person ? person with { StandIn = null } : holder)
        ],
        DealtTo = [.. Seat.All.Select(seat => PersonAt(seat)?.Id)],
        Game = IsPlaying ? Game!.NextRound(deal) : GameState.Start(Rules, deal, firstOpener),
    };

    public Room Answer(Guid person, Answer answer, int moment)
    {
        Seat seat = SeatOrRefuse(person);

        // Whoever does not see the cards must not play them either.
        Refuse(Game is null || Game.Moment != moment ? Refusal.TooLate : AiOf(seat) is not null ? Refusal.NotAllowedNow : null);

        return AnswerFor(seat, answer);
    }

    /// <summary>An answer that does not come from a person: from an AI, or "nothing" for somebody who stays silent.</summary>
    public Room AnswerFor(Seat seat, Answer answer)
    {
        Refuse(Game is null || !Game.Round.AllowedFor(seat).Contains(answer) ? Refusal.NotAllowedNow : null);

        return this with { IsCleared = false, Game = Game!.With(seat, answer) };
    }

    /// <summary>
    /// Puts the full trick of that moment away. There is one table: whoever does it does it for all, and nobody is too late.
    /// </summary>
    public Room ClearTable(Guid person, int moment)
    {
        SeatOrRefuse(person);

        return HasFullTrick && Game!.Moment == moment ? Cleared() : this;
    }

    /// <summary>The same when time is up.</summary>
    public Room Cleared() => this with { IsCleared = true };

    /// <summary>Notes who is there and who is not. A stand-in ends by itself when its person is back.</summary>
    public Room SetPresence(Guid person, bool isPresent) =>
        SeatOf(person) is { } seat && HolderOf(seat) is PersonHolder holder
            ? With(seat, holder with { IsPresent = isPresent, StandIn = isPresent && HasCards(seat) ? null : holder.StandIn })
            : this;

    /// <summary>Whoever keeps the others waiting for too long counts as away, although the connection may still look alive.</summary>
    public Room GiveUpWaiting() =>
        KeepWaiting.Aggregate(
            this,
            (room, seat) => HolderOf(seat) is PersonHolder person ? room.SetPresence(person.Id, isPresent: false) : room);

    public Refusal? AgainstStandIn(Guid person, Seat seat) =>
        SeatOf(person) is null ? Refusal.NoSeat
        : IsPlaying && SeatOf(person) != seat && HolderOf(seat) is PersonHolder { IsPresent: false } && AiOf(seat) is null ? null
        : Refusal.NotAllowedNow;

    /// <summary>Lets an AI answer for a person who is away.</summary>
    public Room StandIn(Guid person, Seat seat)
    {
        Refuse(AgainstStandIn(person, seat));

        return With(seat, PersonAt(seat)! with { StandIn = AiSettings.Default });
    }

    /// <summary>The settings of the AI that answers for a seat, or null if a person does.</summary>
    public AiSettings? AiOf(Seat seat) =>
        HolderOf(seat) switch
        {
            AiHolder ai => ai.Settings,
            PersonHolder person when IsPlaying => person.StandIn,
            _ => null,
        };

    private PersonHolder? PersonAt(Seat seat) => HolderOf(seat) is PersonHolder person ? person : null;

    // Whether whoever holds the seat was dealt its cards, and did not only come since.
    private bool HasCards(Seat seat) => PersonAt(seat) is { } person && DealtTo[seat.Number] == person.Id;

    private bool IsThere(Seat seat) => HolderOf(seat) is PersonHolder { IsPresent: true };

    private static void Refuse(Refusal? refusal)
    {
        if (refusal is { } reason)
        {
            throw new RefusedException(reason);
        }
    }

    // The code decides where the list begins, so that not every table has the same AIs.
    private string FreeAiName() =>
        Enumerable.Range(Code.Sum(letter => letter), AiNames.Length)
            .Select(number => AiNames[number % AiNames.Length])
            .First(name => !Holders.Any(holder => holder is AiHolder ai && ai.Name == name));

    private Seat SeatOrRefuse(Guid person) => SeatOf(person) ?? throw new RefusedException(Refusal.NoSeat);

    private Room With(Seat seat, Holder? holder) => this with { Holders = Holders.SetItem(seat.Number, holder) };
}
