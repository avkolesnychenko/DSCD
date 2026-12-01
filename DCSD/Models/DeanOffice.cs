using SessionDiplomacyApp.Interfaces;

namespace SessionDiplomacyApp.Models;

public class DeanOffice : IPrintable
{
    private readonly List<Student> _registeredStudents = new();

    public string Faculty { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

    public string DeanName { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

    public int Strictness { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

    public int Patience { get => throw new NotImplementedException(); private set => throw new NotImplementedException(); }

    public int ResistanceLevel { get => throw new NotImplementedException(); }

    public bool IsOpenForNegotiation { get => throw new NotImplementedException(); }

    public IReadOnlyList<Student> RegisteredStudents { get => throw new NotImplementedException(); }

    public DeanOffice(string faculty, string deanName, int strictness)
    {
        throw new NotImplementedException();
    }

    public bool RegisterStudent(Student student)
    {
        throw new NotImplementedException();
    }

    public List<Student> GetDebtors()
    {
        throw new NotImplementedException();
    }

    public void LosePatience(int amount)
    {
        throw new NotImplementedException();
    }

    public void RestorePatience()
    {
        throw new NotImplementedException();
    }

    public string PrintToDisplay()
    {
        throw new NotImplementedException();
    }
}
