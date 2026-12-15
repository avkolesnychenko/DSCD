using SessionDiplomacyApp.Enums;
using SessionDiplomacyApp.Events;
using SessionDiplomacyApp.Interfaces;

namespace SessionDiplomacyApp.Models;

public class Negotiation : IPrintable
{
    public const int MaxRounds = 3;

    public const int ExtensionDays = 14;

    public const int PatienceLossPerFailure = 10;

    private readonly List<AcademicDebt> _debts;

    private readonly List<Excuse> _usedExcuses = new();

    internal Negotiation(int id, ExcuseDiplomat diplomat, DeanOffice deanOffice,
                         Student student, IEnumerable<AcademicDebt> debts)
    {
        ArgumentNullException.ThrowIfNull(diplomat);
        ArgumentNullException.ThrowIfNull(deanOffice);
        ArgumentNullException.ThrowIfNull(student);
        ArgumentNullException.ThrowIfNull(debts);

        if (id <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(id), id, "Ідентифікатор має бути додатним.");
        }

        List<AcademicDebt> list = debts.ToList();

        if (list.Count == 0)
        {
            throw new ArgumentException("Потрібен хоча б один «хвіст».", nameof(debts));
        }

        if (list.Any(d => d is null) || list.Distinct().Count() != list.Count)
        {
            throw new ArgumentException("Список «хвостів» містить null або повтори.", nameof(debts));
        }

        if (!list.All(student.OwnsDebt))
        {
            throw new ArgumentException("Усі «хвости» мають належати студенту, за якого ведуться переговори.", nameof(debts));
        }

        if (list.Any(d => d.Status == DebtStatus.Closed))
        {
            throw new ArgumentException("Про закритий «хвіст» домовлятися нема про що.", nameof(debts));
        }

        if (list.Any(d => !d.CanBeExtended))
        {
            throw new ArgumentException($"Деякі «хвости» вже продовжено {AcademicDebt.MaxExtensions} рази.", nameof(debts));
        }

        if (!deanOffice.IsRegistered(student))
        {
            throw new ArgumentException("Студента не зареєстровано в цьому деканаті.", nameof(student));
        }

        Id = id;
        Diplomat = diplomat;
        DeanOffice = deanOffice;
        Student = student;
        _debts = list;
        Status = NegotiationStatus.Planned;
    }

    public int Id { get; }

    public NegotiationStatus Status { get; private set; }

    public ExcuseDiplomat Diplomat { get; }

    public DeanOffice DeanOffice { get; }

    public Student Student { get; }

    public IReadOnlyList<AcademicDebt> Debts => _debts.AsReadOnly();

    public IReadOnlyList<Excuse> UsedExcuses => _usedExcuses.AsReadOnly();

    public int RoundsCount { get; private set; }

    public bool IsActive => Status is NegotiationStatus.Planned or NegotiationStatus.InProgress;

    public bool IsFinished => Status is NegotiationStatus.Succeeded or NegotiationStatus.Failed;

    public void Start()
    {
        if (Status != NegotiationStatus.Planned)
        {
            throw new InvalidOperationException($"Почати можна лише заплановані переговори (зараз {Status}).");
        }

        if (!DeanOffice.IsOpenForNegotiation)
        {
            throw new InvalidOperationException("Деканат втратив терпіння і переговорів не веде.");
        }

        if (_debts.Any(d => d.Status == DebtStatus.UnderNegotiation))
        {
            throw new InvalidOperationException("Щодо деяких «хвостів» уже тривають інші переговори.");
        }

        if (_debts.Any(d => !d.CanBeExtended))
        {
            throw new InvalidOperationException("Деякі «хвости» вже закрито або вичерпано їхні продовження.");
        }

        foreach (AcademicDebt debt in _debts)
        {
            debt.MarkUnderNegotiation();
        }

        Status = NegotiationStatus.InProgress;
    }

    public event EventHandler<NegotiationRoundEventArgs>? RoundCompleted;

    public event EventHandler? Finished;

    public bool PresentExcuse(Excuse excuse)
    {
        ArgumentNullException.ThrowIfNull(excuse);

        if (Status != NegotiationStatus.InProgress)
        {
            throw new InvalidOperationException($"Подавати відмазки можна лише під час переговорів (зараз {Status}).");
        }

        if (!Diplomat.OwnsExcuse(excuse))
        {
            throw new ArgumentException("Подати можна лише відмазку дипломата, що веде переговори.", nameof(excuse));
        }

        if (_usedExcuses.Contains(excuse))
        {
            throw new InvalidOperationException("Цю відмазку вже подано в цих переговорах.");
        }

        IConvincing negotiator = Diplomat;
        int power = negotiator.CalculatePersuasionPower(excuse);
        int resistance = DeanOffice.ResistanceLevel;
        bool convinced = negotiator.TryConvince(DeanOffice, excuse);

        RoundsCount++;
        _usedExcuses.Add(excuse);

        if (convinced)
        {
            foreach (AcademicDebt debt in _debts)
            {
                debt.Extend(ExtensionDays);
            }

            Diplomat.RegisterSuccess();
            Status = NegotiationStatus.Succeeded;
        }
        else
        {
            DeanOffice.LosePatience(PatienceLossPerFailure);

            if (RoundsCount >= MaxRounds || !DeanOffice.IsOpenForNegotiation)
            {
                ReleaseDebts();
                Status = NegotiationStatus.Failed;
            }
        }

        RoundCompleted?.Invoke(this, new NegotiationRoundEventArgs(RoundsCount, excuse, power, resistance, convinced));

        if (IsFinished)
        {
            Finished?.Invoke(this, EventArgs.Empty);
        }

        return convinced;
    }

    public void Cancel()
    {
        if (!IsActive)
        {
            throw new InvalidOperationException($"Скасувати можна лише незавершені переговори (зараз {Status}).");
        }

        if (Status == NegotiationStatus.InProgress)
        {
            ReleaseDebts();
        }

        Status = NegotiationStatus.Cancelled;
        Finished?.Invoke(this, EventArgs.Empty);
    }

    public int GetTotalSeverity() => _debts.Sum(d => d.GetSeverity());

    public string PrintToDisplay() =>
        $"Переговори #{Id} [{Status}] | дипломат {Diplomat.GetFullName()} ({Diplomat.Rank}), " +
        $"студент {Student.GetFullName()}, деканат «{DeanOffice.Faculty}» | " +
        $"раундів {RoundsCount}/{MaxRounds}, «хвостів» {_debts.Count} (вага {GetTotalSeverity()})";

    public override string ToString() => PrintToDisplay();

    private void ReleaseDebts()
    {
        foreach (AcademicDebt debt in _debts)
        {
            debt.ReleaseFromNegotiation();
        }
    }
}
