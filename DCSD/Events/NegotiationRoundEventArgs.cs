using SessionDiplomacyApp.Models;

namespace SessionDiplomacyApp.Events;

public class NegotiationRoundEventArgs : EventArgs
{
    public NegotiationRoundEventArgs(int roundNumber, Excuse excuse, int power, int resistance, bool convinced)
    {
        RoundNumber = roundNumber;
        Excuse = excuse;
        Power = power;
        Resistance = resistance;
        Convinced = convinced;
    }

    public int RoundNumber { get; }

    public Excuse Excuse { get; }

    public int Power { get; }

    public int Resistance { get; }

    public bool Convinced { get; }
}
