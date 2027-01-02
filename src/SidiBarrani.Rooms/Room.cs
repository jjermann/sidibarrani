using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;

namespace SidiBarrani.Rooms;

/// <summary>
/// A table with its four seats, the agreed settings and the running game. A seat belongs to a person or is free, and on a free one an AI
/// plays until somebody comes. Pure like the game: every command gives a new room or is refused. What stands against a command is asked
/// here alone, by the command itself and by the screen that offers it. Time, connections and the AI's answers are the business of
/// <see cref="RoomHost"/>.
/// </summary>
public sealed record Room
{
    private const int LongestName = 20;

    private static readonly ImmutableArray<RuleSet?> Nobody = [null, null, null, null];

    private static readonly string[] AiNames =
        ["Fritz", "Vreni", "Köbi", "Trudi", "Ueli", "Heidi", "Ruedi", "Rösli", "Sepp", "Annegret", "Hansruedi", "Margrit"];

    private Room(string code, Holder opener, bool isShared)
    {
        Code = code;
        IsShared = isShared;
        RulesBy = opener;
        CountAlongBy = opener;
        Holders = [opener, null, null, null];
    }

    public string Code { get; }

    /// <summary>Whether others can come. A table that is not shared is for one person and three AIs.</summary>
    public bool IsShared { get; }

    public bool IsListed { get; private init; }

    public RuleSet Rules { get; private init; } = RuleSet.House;

    /// <summary>Who has chosen the rules, also if they have left since.</summary>
    public Holder RulesBy { get; private init; }

    /// <summary>For every seat how well its AI plays.</summary>
    public ImmutableArray<AiLevel> Levels { get; private init; } = [AiLevel.Strong, AiLevel.Strong, AiLevel.Strong, AiLevel.Strong];

    public Pace Pace { get; private init; } = new();

    /// <summary>Who has switched the counting aid last, also if they have left since.</summary>
    public Holder CountAlongBy { get; private init; }

    /// <summary>For every seat the person who holds it, or null: it is free.</summary>
    public ImmutableArray<Holder?> Holders { get; private init; }

    /// <summary>
    /// Who wants to go on by the rules as they are. Other rules take that back, and if they are set back it counts again.
    /// </summary>
    public IReadOnlyList<Seat> Ready => [.. Seat.All.Where(IsReady)];

    public GameState? Game { get; private init; }

    public bool IsPlaying => Game is { Winner: null };

    /// <summary>Somebody wants to go on and nobody who is there does not: <see cref="RoomHost"/> deals.</summary>
    public bool NeedsDeal => (!IsPlaying || Game!.NeedsDeal) && Ready.Count > 0 && !NotReady.Any();

    /// <summary>
    /// The people who have not agreed yet to the next cards. A game does not begin without somebody who has only gone for a moment; once it
    /// runs, nobody waits for somebody who is away, or who has only come during the round.
    /// </summary>
    public IEnumerable<Seat> NotReady =>
        Seat.All.Where(seat => HolderOf(seat) is not null
            && (IsPlaying ? !IsReady(seat) && IsThere(seat) && HasCards(seat) : !IsReady(seat) || !IsThere(seat)));

    /// <summary>
    /// The people who are there and keep others waiting: whoever is asked, or is not ready although somebody else is. Whoever plays alone
    /// against AIs has all the time in the world.
    /// </summary>
    public IReadOnlyList<Seat> KeepWaiting
    {
        get
        {
            List<Seat> wanted = Game is { Round.IsOver: false } ? AiOf(Game.Round.Asked) is null ? [Game.Round.Asked] : []
                : Ready.Count > 0 ? [.. NotReady]
                : [];

            return Seat.All.Any(seat => IsThere(seat) && !wanted.Contains(seat)) ? [.. wanted.Where(IsThere)] : [];
        }
    }

    /// <summary>The one person this table was for has left it: nobody will come any more.</summary>
    public bool IsDeserted => !IsShared && Holders.All(holder => holder is null);

    /// <summary>
    /// The seats that are strangers to the AIs: where a person played when the cards were dealt. That holds for the whole round, also if an
    /// AI goes on there, because what was bid before still was a person's.
    /// </summary>
    public IReadOnlyList<Seat> Strangers { get; private init; } = [];

    /// <summary>A full trick lies on the table until it is put away or the next card is played.</summary>
    public bool HasFullTrick => Game is { Round.IsTrickFull: true } && !IsCleared;

    /// <summary>Somebody is there who waits for the next deal. They do not see a full trick, so they cannot put it away.</summary>
    public bool HasNewcomers => Seat.All.Any(seat => IsThere(seat) && !HasCards(seat));

    /// <summary>Somebody is there who sees the cards.</summary>
    public bool HasPlayers => Seat.All.Any(seat => IsThere(seat) && HasCards(seat));

    private bool IsCleared { get; init; }

    // For every seat the rules by which somebody there wants to play.
    private ImmutableArray<RuleSet?> Agreed { get; init; } = Nobody;

    // Who got the cards at the last deal, seat by seat. Only they ever see them.
    private ImmutableArray<Guid?> DealtTo { get; init; } = [null, null, null, null];

    /// <summary>A new table. Whoever opens it has the first seat; alone they need no name, because nobody else reads it.</summary>
    public static Room Open(string code, Guid person, string name, bool isShared, bool isListed) =>
        new(code, new Holder(person, isShared ? NameOrRefuse(name) : ""), isShared) { IsListed = isShared && isListed };

    public Holder? HolderOf(Seat seat) => Holders[seat.Number];

    public Seat? SeatOf(Guid person) => Seat.All.Cast<Seat?>().FirstOrDefault(seat => HolderOf(seat!.Value)?.Id == person);

    /// <summary>The seat whose cards somebody was dealt before they left the running game: there they can simply go on.</summary>
    public Seat? LeftBy(Guid person) =>
        IsPlaying && SeatOf(person) is null ? Seat.All.Cast<Seat?>().FirstOrDefault(seat => DealtTo[seat!.Value.Number] == person) : null;

    /// <summary>What the AI of a seat is called. The code says where the list begins, so that not every table has the same AIs.</summary>
    public string AiNameOf(Seat seat) => AiNames[(Code.Sum(letter => letter) + seat.Number) % AiNames.Length];

    public bool IsReady(Seat seat) => Agreed[seat.Number] == Rules;

    /// <summary>
    /// The game as this person may see it, or null. Whoever comes during a round sees nothing of it: otherwise one could sit down for a
    /// look at the cards of every AI, one after the other.
    /// </summary>
    public GameView? ViewFor(Guid person) =>
        Game is { } game && SeatOf(person) is { } seat && DealtTo[seat.Number] == person ? GameView.Of(game, seat) : null;

    public Room Do(Guid person, RoomCommand command) =>
        command switch
        {
            Rooms.Sit sit => Sit(person, sit.Name, sit.Seat),
            Rooms.Leave => Leave(person),
            Rooms.GetReady ready => GetReady(person, ready.IsReady, ready.Rules),
            Rooms.GiveAnswer give => Answer(person, new Answer(give.Answer), give.Moment),
            Rooms.ClearTable clear => ClearTable(person, clear.Moment),
            Rooms.ChangePace change => ChangePace(person, change.Pace),
            Rooms.ChangeListing change => ChangeListing(person, change.IsListed),
            Rooms.ChangeRules change => Agree(person, change.Rules),
            Rooms.ChangeLevels change => ChangeLevels(person, change.Levels),
            Rooms.ClearSeat clear => Clear(person, clear.Seat),
            Rooms.StandIn standIn => StandIn(person, standIn.Seat),
        };

    /// <summary>
    /// What stands against taking a seat: a person holds it, before a game as in a running one. Whoever plays stays where they are, and a
    /// table that is not shared is nobody else's business.
    /// </summary>
    public Refusal? AgainstSitting(Guid person, Seat seat) =>
        !IsShared || HolderOf(seat) is not null ? Refusal.SeatTaken
        : IsPlaying && SeatOf(person) is not null ? Refusal.GameIsRunning
        : null;

    /// <summary>
    /// Takes a free seat, or changes to another one. In a running game its AI plays the round to its end, and the next cards are theirs.
    /// </summary>
    public Room Sit(Guid person, string name, Seat seat)
    {
        Refuse(AgainstSitting(person, seat));
        Holder holder = new(person, NameOrRefuse(name)) { HasStandIn = IsPlaying && DealtTo[seat.Number] != person };
        Room free = SeatOf(person) is { } old ? With(old, null) with { Agreed = Agreed.SetItem(old.Number, null) } : this;

        return free.With(seat, holder);
    }

    /// <summary>Gives the seat back. In a running game its AI goes on, so that the others can finish.</summary>
    public Room Leave(Guid person) => Freed(SeatOrRefuse(person));

    /// <summary>What stands against taking somebody off. Who lost the connection keeps the seat as long as the game runs.</summary>
    public Refusal? AgainstClearing(Guid person, Seat seat) =>
        SeatOf(person) is null ? Refusal.NoSeat
        : IsPlaying ? Refusal.GameIsRunning
        : SeatOf(person) != seat && HolderOf(seat) is { IsPresent: false } ? null
        : Refusal.NotAllowedNow;

    /// <summary>Frees the seat of somebody who is no longer there.</summary>
    public Room Clear(Guid person, Seat seat)
    {
        Refuse(AgainstClearing(person, seat));

        return Freed(seat);
    }

    /// <summary>What stands against changing the rules and the AIs: they are settled between two games.</summary>
    public Refusal? AgainstSettingUp(Guid person) =>
        SeatOf(person) is null ? Refusal.NoSeat : IsPlaying ? Refusal.GameIsRunning : null;

    /// <summary>Changes the settings between two games. Everybody has to agree to them, also whoever changes them.</summary>
    public Room Agree(Guid person, RuleSet rules)
    {
        Refuse(AgainstSettingUp(person));
        RuleSet changed = Changed(Rules, rules);
        Seat seat = SeatOrRefuse(person);

        return changed == Rules
            ? this
            : this with { Rules = changed, RulesBy = HolderOf(seat)!, Agreed = Agreed.SetItem(seat.Number, null) };
    }

    /// <summary>What becomes of rules that somebody changes: what does not go with the change gives way.</summary>
    public static RuleSet Changed(RuleSet before, RuleSet after)
    {
        RuleSet changed = after.ChangedFrom(before);
        Refuse(changed.FirstProblem() is null ? null : Refusal.SettingNotPossible);

        return changed;
    }

    /// <summary>Changes how well the AIs play, seat by seat. Nobody has to agree to that again: the rules stay what they are.</summary>
    public Room ChangeLevels(Guid person, IReadOnlyList<AiLevel> levels)
    {
        Refuse(AgainstSettingUp(person) ?? (levels.Count == Seat.Count ? null : Refusal.SettingNotPossible));

        return this with { Levels = [.. levels] };
    }

    public Room ChangePace(Guid person, Pace pace)
    {
        Seat seat = SeatOrRefuse(person);

        return this with { Pace = pace, CountAlongBy = pace.CountAlong == Pace.CountAlong ? CountAlongBy : HolderOf(seat)! };
    }

    public Refusal? AgainstInviting(Guid person) =>
        SeatOf(person) is null ? Refusal.NoSeat : IsShared ? null : Refusal.NotAllowedNow;

    /// <summary>Whether the start page shows the table to everybody, or only its link and its code lead here.</summary>
    public Room ChangeListing(Guid person, bool isListed)
    {
        Refuse(AgainstInviting(person));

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

    public Room Deal(Deal deal, Seat firstOpener)
    {
        Room dealt = this with
        {
            Agreed = Nobody,
            IsCleared = false,
            Holders = [.. Holders.Select(holder => holder is { IsPresent: true } ? holder with { HasStandIn = false } : holder)],
            DealtTo = [.. Holders.Select(holder => holder?.Id)],
            Game = IsPlaying ? Game!.NextRound(deal) : GameState.Start(Rules, deal, firstOpener),
        };

        return dealt with { Strangers = [.. Seat.All.Where(seat => dealt.AiOf(seat) is null)] };
    }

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
        SeatOf(person) is { } seat && HolderOf(seat) is { } holder
            ? With(seat, holder with { IsPresent = isPresent, HasStandIn = holder.HasStandIn && !(isPresent && HasCards(seat)) })
            : this;

    /// <summary>Whoever of these still keeps the others waiting counts as away, although the connection may still look alive.</summary>
    public Room GiveUp(IReadOnlyList<Seat> waitedFor) =>
        KeepWaiting.Intersect(waitedFor).Aggregate(this, (room, seat) => room.SetPresence(HolderOf(seat)!.Id, isPresent: false));

    public Refusal? AgainstStandIn(Guid person, Seat seat) =>
        SeatOf(person) is null ? Refusal.NoSeat
        : IsPlaying && SeatOf(person) != seat && HolderOf(seat) is { IsPresent: false, HasStandIn: false } ? null
        : Refusal.NotAllowedNow;

    /// <summary>Lets the AI of the seat answer for a person who is away.</summary>
    public Room StandIn(Guid person, Seat seat)
    {
        Refuse(AgainstStandIn(person, seat));

        return With(seat, HolderOf(seat)! with { HasStandIn = true });
    }

    /// <summary>How the AI plays that answers for a seat, or null if a person does.</summary>
    public AiSettings? AiOf(Seat seat) =>
        HolderOf(seat) is not { } holder || (holder.HasStandIn && IsPlaying) ? Levels[seat.Number].Settings : null;

    /// <summary>Whether somebody has come during this round: the cards of their seat are not theirs, and the next ones will be.</summary>
    public bool IsNew(Seat seat) => IsPlaying && HolderOf(seat) is not null && !HasCards(seat);

    // Whether whoever holds the seat was dealt its cards, and did not only come since.
    private bool HasCards(Seat seat) => HolderOf(seat) is { } holder && DealtTo[seat.Number] == holder.Id;

    private bool IsThere(Seat seat) => HolderOf(seat) is { IsPresent: true };

    private static void Refuse(Refusal? refusal)
    {
        if (refusal is { } reason)
        {
            throw new RefusedException(reason);
        }
    }

    private static string NameOrRefuse(string name) =>
        name.Trim() is { Length: > 0 and <= LongestName } trimmed ? trimmed : throw new RefusedException(Refusal.NameMissing);

    private Seat SeatOrRefuse(Guid person) => SeatOf(person) ?? throw new RefusedException(Refusal.NoSeat);

    private Room With(Seat seat, Holder? holder) => this with { Holders = Holders.SetItem(seat.Number, holder) };

    // Before a game everybody who is ready wants to play with whoever was there. With one more AI they decide anew: otherwise cards would
    // be dealt because somebody goes.
    private Room Freed(Seat seat) => With(seat, null) with { Agreed = IsPlaying ? Agreed.SetItem(seat.Number, null) : Nobody };
}
