using SessionDiplomacyApp.Models;

namespace SessionDiplomacyApp.Interfaces;

public interface IConvincing
{
    int Charisma { get; set; }

    int CalculatePersuasionPower(Excuse excuse);

    bool TryConvince(DeanOffice deanOffice, Excuse excuse);
}
