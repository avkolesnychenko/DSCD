using SessionDiplomacyApp.Enums;

namespace SessionDiplomacyApp.Events;

public class DiplomatPromotedEventArgs : EventArgs
{
    public DiplomatPromotedEventArgs(DiplomatRank oldRank, DiplomatRank newRank)
    {
        OldRank = oldRank;
        NewRank = newRank;
    }

    public DiplomatRank OldRank { get; }

    public DiplomatRank NewRank { get; }
}
