using SessionDiplomacyApp.Enums;
using SessionDiplomacyApp.Interfaces;

namespace SessionDiplomacyApp.Models;

public class ExcuseDiplomat : IPerson, IConvincing, IPrintable
{
    public const int SuccessesPerRank = 5;

    private readonly List<Excuse> _excuses = new();

    public int Id { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

    public string FirstName { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

    public string LastName { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

    public DiplomatRank Rank { get => throw new NotImplementedException(); private set => throw new NotImplementedException(); }

    public int Charisma { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

    public int SuccessfulNegotiations { get => throw new NotImplementedException(); private set => throw new NotImplementedException(); }

    public IReadOnlyList<Excuse> Excuses { get => throw new NotImplementedException(); }

    public bool IsEligibleForPromotion { get => throw new NotImplementedException(); }

    public ExcuseDiplomat(int id, string firstName, string lastName, DiplomatRank rank, int charisma)
    {
        throw new NotImplementedException();
    }

    public double GetRankMultiplier()
    {
        throw new NotImplementedException();
    }

    public Excuse InventExcuse(string text, ExcuseType type, int credibility)
    {
        throw new NotImplementedException();
    }

    public bool RemoveExcuse(string text)
    {
        throw new NotImplementedException();
    }

    public Excuse? GetBestExcuse()
    {
        throw new NotImplementedException();
    }

    public int CalculatePersuasionPower(Excuse excuse)
    {
        throw new NotImplementedException();
    }

    public bool TryConvince(DeanOffice deanOffice, Excuse excuse)
    {
        throw new NotImplementedException();
    }

    public void RegisterSuccess()
    {
        throw new NotImplementedException();
    }

    public void Promote()
    {
        throw new NotImplementedException();
    }

    public string GetFullName()
    {
        throw new NotImplementedException();
    }

    public string PrintToDisplay()
    {
        throw new NotImplementedException();
    }
}
