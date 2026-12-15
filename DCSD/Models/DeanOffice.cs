using SessionDiplomacyApp.Interfaces;

namespace SessionDiplomacyApp.Models;

public class DeanOffice : IPrintable
{
    public const int MinStrictness = 1;

    public const int MaxStrictness = 10;

    public const int MaxPatience = 100;

    private readonly List<Student> _registeredStudents = new();

    private string _faculty = string.Empty;
    private string _deanName = string.Empty;
    private int _strictness;

    public DeanOffice(string faculty, string deanName, int strictness)
    {
        Faculty = faculty;
        DeanName = deanName;
        Strictness = strictness;
        Patience = MaxPatience;
    }

    public string Faculty
    {
        get => _faculty;
        set => _faculty = RequireText(value, nameof(Faculty), "Назва факультету не може бути порожньою.");
    }

    public string DeanName
    {
        get => _deanName;
        set => _deanName = RequireText(value, nameof(DeanName), "Ім'я декана не може бути порожнім.");
    }

    public int Strictness
    {
        get => _strictness;
        set
        {
            if (value < MinStrictness || value > MaxStrictness)
            {
                throw new ArgumentOutOfRangeException(nameof(Strictness), value,
                    $"Суворість має бути в межах {MinStrictness}–{MaxStrictness}.");
            }

            _strictness = value;
        }
    }

    public int Patience { get; private set; }

    public int ResistanceLevel => Strictness * 10 + (MaxPatience - Patience) / 2;

    public bool IsOpenForNegotiation => Patience > 0;

    public IReadOnlyList<Student> RegisteredStudents => _registeredStudents.AsReadOnly();

    public event EventHandler? PatienceExhausted;

    public bool RegisterStudent(Student student)
    {
        ArgumentNullException.ThrowIfNull(student);

        if (_registeredStudents.Contains(student))
        {
            return false;
        }

        _registeredStudents.Add(student);
        return true;
    }

    public bool UnregisterStudent(Student student)
    {
        ArgumentNullException.ThrowIfNull(student);
        return _registeredStudents.Remove(student);
    }

    public bool IsRegistered(Student student) => _registeredStudents.Contains(student);

    public List<Student> GetDebtors() => FindStudents(s => s.OpenDebtsCount > 0);

    public List<Student> FindStudents(Func<Student, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        return _registeredStudents.Where(predicate).ToList();
    }

    public void LosePatience(int amount)
    {
        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Втрата терпіння має бути додатною.");
        }

        bool wasOpen = IsOpenForNegotiation;
        Patience = Math.Max(0, Patience - amount);

        if (wasOpen && !IsOpenForNegotiation)
        {
            PatienceExhausted?.Invoke(this, EventArgs.Empty);
        }
    }

    public void RestorePatience() => Patience = MaxPatience;

    public void RecoverPatience(int amount)
    {
        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Відновлення терпіння має бути додатним.");
        }

        Patience = Math.Min(MaxPatience, Patience + amount);
    }

    public string PrintToDisplay() =>
        $"Деканат «{Faculty}», декан {DeanName} | суворість {Strictness}, терпіння {Patience}, опір {ResistanceLevel}" +
        $" | студентів {_registeredStudents.Count}" +
        (IsOpenForNegotiation ? string.Empty : " — ПЕРЕГОВОРІВ НЕ ВЕДЕ");

    public override string ToString() => PrintToDisplay();

    private static string RequireText(string? value, string paramName, string message)
    {
        string trimmed = value?.Trim() ?? string.Empty;
        return trimmed.Length == 0 ? throw new ArgumentException(message, paramName) : trimmed;
    }
}
