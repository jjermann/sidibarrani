namespace SidiBarrani.Server.Rooms;

/// <summary>Why a command was not carried out. The app has a text for each.</summary>
public enum Refusal
{
    RoomNotFound,
    TooManyRooms,
    NameMissing,
    SeatTaken,
    NoSeat,
    GameIsRunning,
    SettingNotPossible,
    TooLate,
    NotAllowedNow,
}
