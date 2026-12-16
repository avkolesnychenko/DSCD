using System.Globalization;
using SessionDiplomacyApp.Delegates;
using SessionDiplomacyApp.Enums;
using SessionDiplomacyApp.Interfaces;

namespace SessionDiplomacyApp.Models;

public class AcademicDebt : IPrintable, IComparable<AcademicDebt>
{
    public const int MaxExtensions = 2;

    public const int PassingScore = 60;

    public const int MaxScore = 100;

    public const int MinExtensionDays = 1;

    public const int MaxExtensionDays = 30;

    internal AcademicDebt(string subject, DebtType type, DateTime deadline)
    {
        string trimmed = subject?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            throw new ArgumentException("Назва дисципліни не може бути порожньою.", nameof(subject));
        }

        if (!Enum.IsDefined(type))
        {
            throw new ArgumentOutOfRangeException(nameof(type), type, "Невідомий тип «хвоста».");
        }

        Subject = trimmed;
        Type = type;
        Deadline = deadline.Date;
        Status = DebtStatus.Open;
    }

    public string Subject { get; }

    public DebtType Type { get; }

    public DateTime Deadline { get; private set; }

    public DebtStatus Status { get; private set; }

    public event DebtStatusChangedHandler? StatusChanged;

    public int ExtensionsCount { get; private set; }

    public int? Score { get; private set; }

    public bool CanBeExtended => Status != DebtStatus.Closed && ExtensionsCount < MaxExtensions;

    internal void MarkUnderNegotiation()
    {
        if (Status == DebtStatus.Closed)
        {
            throw new InvalidOperationException("Про закритий «хвіст» домовлятися нема про що.");
        }

        if (Status == DebtStatus.UnderNegotiation)
        {
            throw new InvalidOperationException("Щодо цього «хвоста» вже ведуться інші переговори.");
        }

        ChangeStatus(DebtStatus.UnderNegotiation);
    }

    internal void ReleaseFromNegotiation()
    {
        if (Status == DebtStatus.UnderNegotiation)
        {
            ChangeStatus(ExtensionsCount > 0 ? DebtStatus.Extended : DebtStatus.Open);
        }
    }

    internal void Extend(int days)
    {
        if (days < MinExtensionDays || days > MaxExtensionDays)
        {
            throw new ArgumentOutOfRangeException(nameof(days), days,
                $"Продовжити можна на {MinExtensionDays}–{MaxExtensionDays} днів.");
        }

        if (Status == DebtStatus.Closed)
        {
            throw new InvalidOperationException("Закритий «хвіст» продовжувати не потрібно.");
        }

        if (ExtensionsCount >= MaxExtensions)
        {
            throw new InvalidOperationException($"Деканат не продовжує «хвіст» більше {MaxExtensions} разів.");
        }

        Deadline = Deadline.AddDays(days);
        ExtensionsCount++;
        ChangeStatus(DebtStatus.Extended);
    }

    internal void Close(int score)
    {
        if (score < PassingScore || score > MaxScore)
        {
            throw new ArgumentOutOfRangeException(nameof(score), score,
                $"Закрити «хвіст» можна балом {PassingScore}–{MaxScore}.");
        }

        if (Status == DebtStatus.Closed)
        {
            throw new InvalidOperationException("«Хвіст» уже закрито.");
        }

        if (Status == DebtStatus.UnderNegotiation)
        {
            throw new InvalidOperationException("Щодо «хвоста» тривають переговори — спершу завершіть або скасуйте їх.");
        }

        Score = score;
        ChangeStatus(DebtStatus.Closed);
    }

    public bool IsOverdue(DateTime onDate) => Status != DebtStatus.Closed && onDate.Date > Deadline;

    public int GetSeverity() => Type switch
    {
        DebtType.Lab => 1,
        DebtType.Credit => 2,
        DebtType.CourseWork => 3,
        DebtType.Exam => 4,
        _ => throw new InvalidOperationException("Невідомий тип «хвоста».")
    };

    public int CompareTo(AcademicDebt? other)
    {
        if (other is null)
        {
            return 1;
        }

        int byDeadline = Deadline.CompareTo(other.Deadline);
        return byDeadline != 0 ? byDeadline : other.GetSeverity().CompareTo(GetSeverity());
    }

    public string PrintToDisplay()
    {
        string deadline = Deadline.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
        string text = $"{Subject} [{Type}] до {deadline} — {Status}";

        if (ExtensionsCount > 0)
        {
            text += $", продовжень {ExtensionsCount}/{MaxExtensions}";
        }

        if (Score.HasValue)
        {
            text += $", бал {Score}";
        }

        return text;
    }

    public override string ToString() => PrintToDisplay();

    private void ChangeStatus(DebtStatus newStatus)
    {
        DebtStatus oldStatus = Status;
        Status = newStatus;

        if (oldStatus != newStatus)
        {
            StatusChanged?.Invoke(this, oldStatus, newStatus);
        }
    }
}
