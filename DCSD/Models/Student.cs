using SessionDiplomacyApp.Enums;
using SessionDiplomacyApp.Interfaces;
using System.Text;
using System.Text.RegularExpressions;

namespace SessionDiplomacyApp.Models;

public class Student : Person
{
    public const int ExpulsionRiskDebts = 3;

    public const int DefaultCharisma = 20;

    public const int MinCourse = 1;

    public const int MaxCourse = 6;

    private static readonly Regex GroupPattern = new(@"^\d{3}\p{L}?$", RegexOptions.Compiled);

    private readonly List<AcademicDebt> _debts = new();

    private string _group = string.Empty;
    private int _course;

    public Student(string firstName, string lastName, string group, int course, int charisma = DefaultCharisma)
        : base(firstName, lastName, charisma)
    {
        Group = group;
        Course = course;
    }

    public string Group
    {
        get => _group;
        set
        {
            string normalized = value?.Trim().ToLowerInvariant() ?? string.Empty;
            if (!GroupPattern.IsMatch(normalized))
            {
                throw new ArgumentException("Група має формат «три цифри + необов'язкова літера», наприклад 621п.", nameof(Group));
            }

            _group = normalized;
        }
    }

    public int Course
    {
        get => _course;
        set
        {
            if (value < MinCourse || value > MaxCourse)
            {
                throw new ArgumentOutOfRangeException(nameof(Course), value, $"Курс має бути в межах {MinCourse}–{MaxCourse}.");
            }

            _course = value;
        }
    }

    public static bool IsValidGroup(string? value) => GroupPattern.IsMatch(value?.Trim().ToLowerInvariant() ?? string.Empty);

    public IReadOnlyList<AcademicDebt> Debts => _debts.AsReadOnly();

    public int OpenDebtsCount => _debts.Count(d => d.Status != DebtStatus.Closed);

    public bool IsAtRiskOfExpulsion => OpenDebtsCount >= ExpulsionRiskDebts;

    public override string Role => "Студент";

    public override double CharismaFactor => 0.25;

    public AcademicDebt AddDebt(string subject, DebtType type, DateTime deadline)
    {
        AcademicDebt debt = new(subject, type, deadline);

        bool duplicate = _debts.Any(d => d.Status != DebtStatus.Closed
                                         && d.Type == debt.Type
                                         && string.Equals(d.Subject, debt.Subject, StringComparison.CurrentCultureIgnoreCase));
        if (duplicate)
        {
            throw new InvalidOperationException($"Незакритий «хвіст» «{debt.Subject}» ({debt.Type}) уже є.");
        }

        _debts.Add(debt);
        return debt;
    }

    public bool CloseDebt(string subject, int score)
    {
        AcademicDebt? debt = _debts.FirstOrDefault(d => d.Status != DebtStatus.Closed
                                                       && string.Equals(d.Subject, subject?.Trim(), StringComparison.CurrentCultureIgnoreCase));
        if (debt is null)
        {
            return false;
        }

        debt.Close(score);
        return true;
    }

    public List<AcademicDebt> GetOpenDebts() => FindDebts(d => d.Status != DebtStatus.Closed);

    public List<AcademicDebt> FindDebts(Func<AcademicDebt, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        return _debts.Where(predicate).Order().ToList();
    }

    public bool OwnsDebt(AcademicDebt debt) => _debts.Contains(debt);

    public override string GetStatus() =>
        $"група {Group}, курс {Course}, відкритих «хвостів»: {OpenDebtsCount}" +
        (IsAtRiskOfExpulsion ? " — ПІД ЗАГРОЗОЮ ВІДРАХУВАННЯ" : string.Empty);

    public override string PrintToDisplay()
    {
        StringBuilder text = new(base.PrintToDisplay());
        foreach (AcademicDebt debt in GetOpenDebts())
        {
            text.AppendLine().Append("    • ").Append(debt.PrintToDisplay());
        }

        return text.ToString();
    }
}
