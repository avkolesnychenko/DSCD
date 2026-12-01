using SessionDiplomacyApp.Enums;
using SessionDiplomacyApp.Interfaces;

namespace SessionDiplomacyApp.Models;

public class CrisisDiplomacyDepartment : IPrintable
{
    private readonly List<ExcuseDiplomat> _diplomats = new();

    private readonly List<Student> _clients = new();

    private readonly List<Negotiation> _negotiations = new();

    public string Name { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

    public IReadOnlyList<ExcuseDiplomat> Diplomats { get => throw new NotImplementedException(); }

    public IReadOnlyList<Student> Clients { get => throw new NotImplementedException(); }

    public IReadOnlyList<Negotiation> Negotiations { get => throw new NotImplementedException(); }

    public CrisisDiplomacyDepartment(string name)
    {
        throw new NotImplementedException();
    }

    public bool HireDiplomat(ExcuseDiplomat diplomat)
    {
        throw new NotImplementedException();
    }

    public bool FireDiplomat(int diplomatId)
    {
        throw new NotImplementedException();
    }

    public bool AcceptClient(Student student)
    {
        throw new NotImplementedException();
    }

    public Negotiation OpenNegotiation(int diplomatId, DeanOffice deanOffice,
                                       Student student, IEnumerable<AcademicDebt> debts)
    {
        throw new NotImplementedException();
    }

    public Negotiation? FindNegotiation(int id)
    {
        throw new NotImplementedException();
    }

    public List<Negotiation> GetNegotiationsByStatus(NegotiationStatus status)
    {
        throw new NotImplementedException();
    }

    public double GetSuccessRate()
    {
        throw new NotImplementedException();
    }

    public ExcuseDiplomat? FindBestDiplomat()
    {
        throw new NotImplementedException();
    }

    public string PrintToDisplay()
    {
        throw new NotImplementedException();
    }
}
