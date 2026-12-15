using System.Text.RegularExpressions;
using SessionDiplomacyApp.Interfaces;

namespace SessionDiplomacyApp.Models;

public abstract class Person : IPerson, IConvincing, IPrintable, IComparable<Person>
{
    public const int MinCharisma = 0;

    public const int MaxCharisma = 100;

    public const double CredibilityFactor = 0.5;

    private static readonly Regex NamePattern = new(@"^\p{L}+(['’\-]\p{L}+)*$", RegexOptions.Compiled);

    private string _firstName = string.Empty;
    private string _lastName = string.Empty;
    private int _charisma;

    protected Person(string firstName, string lastName, int charisma)
    {
        FirstName = firstName;
        LastName = lastName;
        Charisma = charisma;
    }

    public string FirstName
    {
        get => _firstName;
        set => _firstName = ValidateName(value, nameof(FirstName));
    }

    public string LastName
    {
        get => _lastName;
        set => _lastName = ValidateName(value, nameof(LastName));
    }

    public int Charisma
    {
        get => _charisma;
        set
        {
            if (value < MinCharisma || value > MaxCharisma)
            {
                throw new ArgumentOutOfRangeException(nameof(Charisma), value,
                    $"Харизма має бути в межах {MinCharisma}–{MaxCharisma}.");
            }

            _charisma = value;
        }
    }

    public abstract string Role { get; }

    public abstract double CharismaFactor { get; }

    public abstract string GetStatus();

    public string GetFullName() => $"{LastName} {FirstName}";

    public virtual int CalculatePersuasionPower(Excuse excuse)
    {
        ArgumentNullException.ThrowIfNull(excuse);

        double power = Charisma * CharismaFactor + excuse.Credibility * CredibilityFactor;
        return (int)Math.Floor(power + 1e-9);
    }

    public virtual bool TryConvince(DeanOffice deanOffice, Excuse excuse)
    {
        ArgumentNullException.ThrowIfNull(deanOffice);
        ArgumentNullException.ThrowIfNull(excuse);

        if (!deanOffice.IsOpenForNegotiation)
        {
            throw new InvalidOperationException("Деканат втратив терпіння і переговорів більше не веде.");
        }

        int power = CalculatePersuasionPower(excuse);
        bool convinced = power > deanOffice.ResistanceLevel;
        excuse.Use();
        return convinced;
    }

    public virtual string PrintToDisplay() =>
        $"{Role} {GetFullName()} | харизма {Charisma} | {GetStatus()}";

    public int CompareTo(Person? other)
    {
        if (other is null)
        {
            return 1;
        }

        int byLastName = string.Compare(LastName, other.LastName, StringComparison.CurrentCultureIgnoreCase);
        return byLastName != 0
            ? byLastName
            : string.Compare(FirstName, other.FirstName, StringComparison.CurrentCultureIgnoreCase);
    }

    public override string ToString() => PrintToDisplay();

    public static bool IsValidName(string? value) => NamePattern.IsMatch(value?.Trim() ?? string.Empty);

    private static string ValidateName(string? value, string paramName)
    {
        string trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length == 0 || !NamePattern.IsMatch(trimmed))
        {
            throw new ArgumentException("Ім'я та прізвище мають складатися з літер (допускаються дефіс і апостроф).", paramName);
        }

        return trimmed;
    }
}
