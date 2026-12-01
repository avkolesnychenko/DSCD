using SessionDiplomacyApp.Enums;
using SessionDiplomacyApp.Interfaces;

namespace SessionDiplomacyApp.Models;

public class Student : IPerson, IConvincing, IPrintable
{
    public const int ExpulsionRiskDebts = 3;

    private readonly List<AcademicDebt> _debts = new();

    public string FirstName { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

    public string LastName { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

    public string Group { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

    public int Course { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

    public int Charisma { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

    public IReadOnlyList<AcademicDebt> Debts { get => throw new NotImplementedException(); }

    public int OpenDebtsCount { get => throw new NotImplementedException(); }

    public bool IsAtRiskOfExpulsion { get => throw new NotImplementedException(); }

    public Student(string firstName, string lastName, string group, int course)
    {
        throw new NotImplementedException();
    }

    public AcademicDebt AddDebt(string subject, DebtType type, DateTime deadline)
    {
        throw new NotImplementedException();
    }

    public bool CloseDebt(string subject, int score)
    {
        throw new NotImplementedException();
    }

    public List<AcademicDebt> GetOpenDebts()
    {
        throw new NotImplementedException();
    }

    public string GetFullName()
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

    public string PrintToDisplay()
    {
        throw new NotImplementedException();
    }
}
