using System;
using System.Collections.Immutable;
using System.Linq;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Game.Rooms;

/// <summary>
/// A table with its four seats, the agreed settings and the running game. Pure like the game: every command gives a new
/// room or is refused. Time, connections and the AI's answers are the server's business.
/// </summary>
public sealed record Room
{
    private static readonly string[] AiNames =
        ["Vreni", "Köbi", "Trudi", "Ueli", "Heidi", "Ruedi", "Rösli", "Sepp", "Annegret", "Hansruedi", "Margrit", "Fritz"];

    private Room(string code, bool isListed)
    {
        Code = code;
        IsListed = isListed;
    }

    public string Code { get; }

    public bool IsListed { get; }

    public RuleSet Rules { get; private init; } = RuleSet.House;

    public Pace Pace { get; private init; } = new();

    public ImmutableArray<Holder?> Holders { get; private init; } = [null, null, null, null];

    public ImmutableHashSet<Seat> Ready { get; private init; } = [];

    public GameState? Game { get; private init; }

    public bool IsPlaying => Game is { Winner: null };

    public bool IsFull => Holders.All(holder => holder is not null);

    /// <summary>All seats are held, somebody wants to go on and nobody who is there does not: the server deals.</summary>
    public bool NeedsDeal => IsFull && (Game is null || Game.Winner is not null || Game.NeedsDeal) && Ready.Count > 0 && Seat.All.All(HasAgreed);

    /// <summary>A full trick lies on the table until it is put away or the next card is played.</summary>
    public bool HasFullTrick => Game is { Round.IsTrickFull: true } && !IsCleared;

    private bool IsCleared { get; init; }

    private bool IsBetweenGames => !IsPlaying;

    public static Room Open(string code, bool isListed) => new(code, isListed);

    public Holder? HolderOf(Seat seat) => Holders[seat.Number];

    public Seat? SeatOf(Guid person) => Seat.All.Cast<Seat?>().FirstOrDefault(seat => HolderOf(seat!.Value) is PersonHolder holder && holder.Id == person);

    /// <summary>Takes a free seat, or changes to another one. Never in a running game: a seat shows its cards.</summary>
    public Room Sit(Guid person, string name, Seat seat)
    {
        string trimmed = name.Trim();
        Refuse(trimmed.Length is 0 or > 20, Refusal.NameMissing);
        Refuse(IsPlaying, Refusal.GameIsRunning);
        Refuse(HolderOf(seat) is not null, Refusal.SeatTaken);
        Room free = SeatOf(person) is { } old ? With(old, null) : this;

        return free.With(seat, new PersonHolder(person, trimmed)) with { Ready = [] };
    }

    /// <summary>Gives the seat back. In a running game an AI takes over, so that the others can finish.</summary>
    public Room Leave(Guid person)
    {
        Seat seat = SeatOrRefuse(person);

        Holder? successor = IsPlaying ? new Holder(new AiHolder(AiSettings.Default, FreeAiName())) : (Holder?)null;

        return With(seat, successor) with { Ready = Ready.Remove(seat) };
    }

    public Room PutAi(Guid person, Seat seat, AiSettings settings)
    {
        SeatOrRefuse(person);
        Refuse(!settings.IsValid, Refusal.SettingNotPossible);
        Refuse(HolderOf(seat) is PersonHolder, Refusal.SeatTaken);

        // Changing the settings of an AI does not make it somebody else.
        return With(seat, new AiHolder(settings, HolderOf(seat) is AiHolder ai ? ai.Name : FreeAiName()));
    }

    public Room FillWithAi(Guid person, AiSettings settings) =>
        Seat.All.Where(seat => HolderOf(seat) is null).Aggregate(this, (room, seat) => room.PutAi(person, seat, settings));

    /// <summary>Frees a seat that an AI holds, or a person who is no longer there. In a running game an AI takes over.</summary>
    public Room Clear(Guid person, Seat seat)
    {
        SeatOrRefuse(person);
        Refuse(HolderOf(seat) is PersonHolder { IsPresent: true }, Refusal.SeatTaken);
        Refuse(IsPlaying && HolderOf(seat) is AiHolder, Refusal.GameIsRunning);
        Holder? successor = IsPlaying ? new Holder(new AiHolder(AiSettings.Default, FreeAiName())) : (Holder?)null;

        return With(seat, successor) with { Ready = Ready.Remove(seat) };
    }

    /// <summary>Changes the settings between two games. Everybody has to agree again.</summary>
    public Room Agree(Guid person, RuleSet rules)
    {
        SeatOrRefuse(person);
        Refuse(!IsBetweenGames, Refusal.GameIsRunning);
        Refuse(rules.FirstProblem() is not null, Refusal.SettingNotPossible);

        return this with { Rules = rules, Ready = [] };
    }

    public Room ChangePace(Guid person, Pace pace)
    {
        SeatOrRefuse(person);

        return this with { Pace = pace };
    }

    /// <summary>"I am ready": for the first round, the next round or another game.</summary>
    public Room GetReady(Guid person, bool isReady)
    {
        Seat seat = SeatOrRefuse(person);
        Refuse(IsPlaying && !Game!.NeedsDeal, Refusal.NotAllowedNow);

        return this with { Ready = isReady ? Ready.Add(seat) : Ready.Remove(seat) };
    }

    public Room Deal(Deal deal, Seat firstOpener) =>
        this with { Ready = [], IsCleared = false, Game = IsPlaying ? Game!.NextRound(deal) : GameState.Start(Rules, deal, firstOpener) };

    public Room Answer(Guid person, Answer answer, int moment)
    {
        Seat seat = SeatOrRefuse(person);
        Refuse(Game is null || Game.Moment != moment, Refusal.TooLate);

        return AnswerFor(seat, answer);
    }

    /// <summary>An answer that does not come from a person: from an AI, or "nothing" for somebody who stays silent.</summary>
    public Room AnswerFor(Seat seat, Answer answer)
    {
        Refuse(Game is null || !Game.Round.AllowedFor(seat).Contains(answer), Refusal.NotAllowedNow);

        return this with { IsCleared = false, Game = Game!.With(seat, answer) };
    }

    /// <summary>Puts the full trick of that moment away. There is one table: whoever does it does it for all, and nobody is too late.</summary>
    public Room ClearTable(Guid person, int moment)
    {
        SeatOrRefuse(person);

        return HasFullTrick && Game!.Moment == moment ? Cleared() : this;
    }

    /// <summary>The same when time is up.</summary>
    public Room Cleared() => this with { IsCleared = true };

    public Room SetPresence(Guid person, bool isPresent) =>
        SeatOf(person) is { } seat && HolderOf(seat) is PersonHolder holder
            ? With(seat, holder with { IsPresent = isPresent, HasStandIn = holder.HasStandIn && !isPresent })
            : this;

    /// <summary>Lets an AI answer for a person who is away. It ends by itself when they are back.</summary>
    public Room StandIn(Guid person, Seat seat)
    {
        SeatOrRefuse(person);

        return HolderOf(seat) is PersonHolder { IsPresent: false } holder
            ? With(seat, holder with { HasStandIn = true })
            : throw new RefusedException(Refusal.NotAllowedNow);
    }

    /// <summary>The settings of the AI that answers for a seat, or null if a person does.</summary>
    public AiSettings? AiOf(Seat seat) =>
        HolderOf(seat) switch
        {
            AiHolder ai => ai.Settings,
            PersonHolder { HasStandIn: true } => AiSettings.Default,
            _ => null,
        };

    private static void Refuse(bool condition, Refusal refusal)
    {
        if (condition)
        {
            throw new RefusedException(refusal);
        }
    }

    // The code decides where the list begins, so that not every table has the same AIs.
    private string FreeAiName() =>
        Enumerable.Range(Code.Sum(letter => letter), AiNames.Length)
            .Select(number => AiNames[number % AiNames.Length])
            .First(name => !Holders.Any(holder => holder is AiHolder ai && ai.Name == name));

    private bool HasAgreed(Seat seat) => Ready.Contains(seat) || HolderOf(seat) is AiHolder || (IsPlaying && HolderOf(seat) is PersonHolder { IsPresent: false });

    private Seat SeatOrRefuse(Guid person) => SeatOf(person) ?? throw new RefusedException(Refusal.NoSeat);

    private Room With(Seat seat, Holder? holder) => this with { Holders = Holders.SetItem(seat.Number, holder) };
}
