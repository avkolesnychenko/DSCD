using SessionDiplomacyApp.Enums;
using SessionDiplomacyApp.Interfaces;

namespace SessionDiplomacyApp.Models;

public class Negotiation : IPrintable
{
    public const int MaxRounds = 3;

    public const int ExtensionDays = 14;

    public const int PatienceLossPerFailure = 10;

    private readonly List<AcademicDebt> _debts = new();

    private readonly List<Excuse> _usedExcuses = new();

    public int Id { get => throw new NotImplementedException(); }

    public NegotiationStatus Status { get => throw new NotImplementedException(); private set => throw new NotImplementedException(); }

    public ExcuseDiplomat Diplomat { get => throw new NotImplementedException(); }

    public DeanOffice DeanOffice { get => throw new NotImplementedException(); }

    public Student Student { get => throw new NotImplementedException(); }

    public IReadOnlyList<AcademicDebt> Debts { get => throw new NotImplementedException(); }

    public IReadOnlyList<Excuse> UsedExcuses { get => throw new NotImplementedException(); }

    public int RoundsCount { get => throw new NotImplementedException(); private set => throw new NotImplementedException(); }

    internal Negotiation(int id, ExcuseDiplomat diplomat, DeanOffice deanOffice,
                         Student student, IEnumerable<AcademicDebt> debts)
    {
        throw new NotImplementedException();
    }

    public void Start()
    {
        throw new NotImplementedException();
    }
    public bool PresentExcuse(Excuse excuse)
    {
        throw new NotImplementedException();
    }

    public void Cancel()
    {
        throw new NotImplementedException();
    }

    public int GetTotalSeverity()
    {
        throw new NotImplementedException();
    }

    public string PrintToDisplay()
    {
        throw new NotImplementedException();
    }
}
