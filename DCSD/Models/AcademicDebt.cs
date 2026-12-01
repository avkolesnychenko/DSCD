using SessionDiplomacyApp.Enums;
using SessionDiplomacyApp.Interfaces;

namespace SessionDiplomacyApp.Models;

public class AcademicDebt : IPrintable
{
    public const int MaxExtensions = 2;

    public const int PassingScore = 60;

    public string Subject { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

    public DebtType Type { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

    public DateTime Deadline { get => throw new NotImplementedException(); private set => throw new NotImplementedException(); }

    public DebtStatus Status { get => throw new NotImplementedException(); private set => throw new NotImplementedException(); }

    public int ExtensionsCount { get => throw new NotImplementedException(); private set => throw new NotImplementedException(); }

    public int? Score { get => throw new NotImplementedException(); private set => throw new NotImplementedException(); }

    internal AcademicDebt(string subject, DebtType type, DateTime deadline)
    {
        throw new NotImplementedException();
    }

    public void MarkUnderNegotiation()
    {
        throw new NotImplementedException();
    }

    public void Extend(int days)
    {
        throw new NotImplementedException();
    }

    public void Close(int score)
    {
        throw new NotImplementedException();
    }

    public bool IsOverdue(DateTime onDate)
    {
        throw new NotImplementedException();
    }

    public int GetSeverity()
    {
        throw new NotImplementedException();
    }

    public string PrintToDisplay()
    {
        throw new NotImplementedException();
    }
}
