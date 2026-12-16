using SessionDiplomacyApp.Delegates;
using SessionDiplomacyApp.Enums;
using SessionDiplomacyApp.Events;
using SessionDiplomacyApp.Models;

namespace SessionDiplomacyApp.Game;

public enum GameOverReason
{
    None = 0,
    SessionFinished,
    Bankrupt,
    ReputationLost,
    Surrendered
}

public sealed class HireCandidate
{
    internal HireCandidate(ExcuseDiplomat diplomat, int cost)
    {
        Diplomat = diplomat;
        Cost = cost;
    }

    public ExcuseDiplomat Diplomat { get; }

    public int Cost { get; }

    public int DailySalary => GameSession.SalaryOf(Diplomat.Rank);
}

public sealed record ExcuseOffer(string Text, ExcuseType Type, int Credibility);

public class GameSession
{
    public const int SessionDays = 10;
    public const int ActionsPerDay = 3;
    public const int StartMoney = 400;
    public const int StartReputation = 50;
    public const int MaxReputation = 100;

    public const int ClientAdvance = 50;
    public const int FeePerSeverity = 40;
    public const int SelfCloseBonus = 20;
    public const int PatienceRecoveryPerDay = 20;

    public const int ReputationForWin = 3;
    public const int ReputationForLoss = 5;
    public const int ReputationForAbandon = 2;
    public const int ReputationForSelfClose = 2;
    public const int ReputationForSaved = 3;
    public const int ReputationForExpelled = 8;

    public const double SelfCloseChanceOpen = 0.15;
    public const double SelfCloseChanceExtended = 0.45;

    private const int QueueSizeMin = 1;
    private const int QueueSizeMax = 2;
    private const int MarketSize = 2;
    private const int OffersPerDiplomat = 3;

    private readonly Random _random;
    private readonly List<Student> _queue = new();
    private readonly List<HireCandidate> _market = new();
    private readonly List<string> _log = new();
    private readonly Dictionary<ExcuseDiplomat, List<ExcuseOffer>> _offers = new();
    private readonly Dictionary<Student, DebtStatusChangedHandler> _debtWatchers = new();
    private readonly HashSet<string> _usedStudentNames = new();
    private int _nextDiplomatId = 1;

    public GameSession(Random? random = null, DateTime? startDate = null)
    {
        _random = random ?? new Random();
        Today = (startDate ?? DateTime.Today).Date;
        Day = 1;
        Money = StartMoney;
        Reputation = StartReputation;

        Department = new CrisisDiplomacyDepartment("Департамент сесійної кризової дипломатії");
        DeanOffice = new DeanOffice("Факультет програмної інженерії та бізнесу", "Строгий Петро Іванович", StrictnessForDay(1));

        ExcuseDiplomat starter = new(_nextDiplomatId++, "Ірина", "Медова", DiplomatRank.Attache, 55);
        starter.InventExcuse("Довідка з поліклініки", ExcuseType.Illness, 70);
        starter.InventExcuse("Розклад змінили без попередження", ExcuseType.Bureaucracy, 55);
        Department.HireDiplomat(starter);

        DeanOffice.PatienceExhausted += OnPatienceExhausted;
        starter.Promoted += OnDiplomatPromoted;

        StartDay();
    }

    public event Action<string>? Notified;

    public CrisisDiplomacyDepartment Department { get; }

    public DeanOffice DeanOffice { get; }

    public DateTime Today { get; private set; }

    public int Day { get; private set; }

    public int ActionsLeft { get; private set; }

    public int Money { get; private set; }

    public int Reputation { get; private set; }

    public int StudentsSaved { get; private set; }

    public int StudentsExpelled { get; private set; }

    public int DebtsClosed { get; private set; }

    public int NegotiationsWon { get; private set; }

    public int NegotiationsLost { get; private set; }

    public bool IsOver => OverReason != GameOverReason.None;

    public GameOverReason OverReason { get; private set; }

    public IReadOnlyList<Student> Queue => _queue.AsReadOnly();

    public IReadOnlyList<HireCandidate> HireMarket => _market.AsReadOnly();

    public IReadOnlyList<string> DayLog => _log.AsReadOnly();

    public int DailySalaries => Department.Diplomats.Sum(d => SalaryOf(d.Rank));

    public int Score => Math.Max(0, Money) + Reputation * 10 + StudentsSaved * 100 + DebtsClosed * 20 - StudentsExpelled * 50;

    public static int SalaryOf(DiplomatRank rank) => rank switch
    {
        DiplomatRank.Intern => 15,
        DiplomatRank.Attache => 30,
        DiplomatRank.Envoy => 55,
        DiplomatRank.Ambassador => 90,
        _ => 0
    };

    public static int HireCostOf(DiplomatRank rank) => rank switch
    {
        DiplomatRank.Intern => 100,
        DiplomatRank.Attache => 250,
        DiplomatRank.Envoy => 500,
        DiplomatRank.Ambassador => 900,
        _ => 0
    };

    public static int StrictnessForDay(int day) => Math.Min(DeanOffice.MaxStrictness, 5 + (day - 1) / 3);


    public void AcceptClient(Student student)
    {
        EnsureActionAvailable();
        if (!_queue.Contains(student))
        {
            throw new ArgumentException("Цього студента немає в черзі.", nameof(student));
        }

        Department.AcceptClient(student);
        WatchClient(student);
        _queue.Remove(student);
        Money += ClientAdvance;
        ActionsLeft--;
    }

    public ExcuseDiplomat Hire(HireCandidate candidate)
    {
        EnsureActionAvailable();
        if (!_market.Contains(candidate))
        {
            throw new ArgumentException("Цього кандидата немає на ринку.", nameof(candidate));
        }

        if (Money < candidate.Cost)
        {
            throw new InvalidOperationException($"Не вистачає коштів: потрібно {candidate.Cost}, є {Money}.");
        }

        Department.HireDiplomat(candidate.Diplomat);
        candidate.Diplomat.Promoted += OnDiplomatPromoted;
        _market.Remove(candidate);
        Money -= candidate.Cost;
        ActionsLeft--;
        return candidate.Diplomat;
    }

    public IReadOnlyList<ExcuseOffer> GetExcuseOffers(ExcuseDiplomat diplomat)
    {
        EnsureOwnDiplomat(diplomat);

        if (!_offers.TryGetValue(diplomat, out List<ExcuseOffer>? offers))
        {
            offers = GameContent.Excuses
                .Where(e => !diplomat.Excuses.Any(x => string.Equals(x.Text, e.Text, StringComparison.CurrentCultureIgnoreCase)))
                .OrderBy(_ => _random.Next())
                .Take(OffersPerDiplomat)
                .Select(e => new ExcuseOffer(e.Text, e.Type,
                    Math.Min(Excuse.MaxCredibility, _random.Next(30, 71) + 5 * (int)diplomat.Rank)))
                .ToList();
            _offers[diplomat] = offers;
        }

        return offers.AsReadOnly();
    }

    public Excuse InventExcuse(ExcuseDiplomat diplomat, ExcuseOffer offer)
    {
        EnsureActionAvailable();
        if (!GetExcuseOffers(diplomat).Contains(offer))
        {
            throw new ArgumentException("Такого варіанта сьогодні немає.", nameof(offer));
        }

        Excuse excuse = diplomat.InventExcuse(offer.Text, offer.Type, offer.Credibility);
        _offers[diplomat].Remove(offer);
        ActionsLeft--;
        return excuse;
    }

    public Negotiation BeginNegotiation(ExcuseDiplomat diplomat, Student student, IEnumerable<AcademicDebt> debts)
    {
        EnsureActionAvailable();
        EnsureOwnDiplomat(diplomat);

        if (Department.Any(n => n.Diplomat == diplomat && n.Status == NegotiationStatus.InProgress))
        {
            throw new InvalidOperationException("Дипломат уже веде інші переговори.");
        }

        if (!DeanOffice.IsOpenForNegotiation)
        {
            throw new InvalidOperationException("Деканат сьогодні вичерпав терпіння. Спробуйте завтра — уночі воно частково відновиться.");
        }

        if (!diplomat.Excuses.Any(e => !e.IsWornOut))
        {
            throw new InvalidOperationException("У дипломата немає придатних відмазок — спершу вигадайте нову.");
        }

        Negotiation negotiation = Department.OpenNegotiation(diplomat.Id, DeanOffice, student, debts);
        try
        {
            negotiation.Start();
        }
        catch
        {
            negotiation.Cancel();
            throw;
        }

        negotiation.Finished += OnNegotiationFinished;
        ActionsLeft--;
        return negotiation;
    }

    public bool PlayRound(Negotiation negotiation, Excuse excuse)
    {
        EnsureNotOver();
        return negotiation.PresentExcuse(excuse);
    }

    public void Abandon(Negotiation negotiation)
    {
        negotiation.Cancel();
        ChangeReputation(-ReputationForAbandon);
    }

    public void Promote(ExcuseDiplomat diplomat)
    {
        EnsureNotOver();
        EnsureOwnDiplomat(diplomat);
        diplomat.Promote();
    }

    public void Surrender()
    {
        if (!IsOver)
        {
            OverReason = GameOverReason.Surrendered;
        }
    }


    public void EndDay()
    {
        EnsureNotOver();
        _log.Clear();

        foreach (Negotiation negotiation in Department.Where(n => n.IsActive).ToList())
        {
            Abandon(negotiation);
            Notify($"Переговори #{negotiation.Id} не завершено до кінця дня — скасовано (−{ReputationForAbandon} репутації).");
        }

        foreach (Student client in Department.Clients.ToList())
        {
            foreach (AcademicDebt debt in client.GetOpenDebts())
            {
                double chance = debt.Status == DebtStatus.Extended ? SelfCloseChanceExtended : SelfCloseChanceOpen;
                if (_random.NextDouble() < chance)
                {
                    int score = _random.Next(AcademicDebt.PassingScore, AcademicDebt.MaxScore + 1);
                    client.CloseDebt(debt.Subject, score);
                }
            }
        }

        Today = Today.AddDays(1);

        foreach (Student client in Department.Clients.ToList())
        {
            if (client.GetOpenDebts().Any(d => d.IsOverdue(Today)))
            {
                Department.ReleaseClient(client);
                UnwatchClient(client);
                DeanOffice.UnregisterStudent(client);
                StudentsExpelled++;
                ChangeReputation(-ReputationForExpelled);
                Notify($"{client.GetFullName()} ВІДРАХОВАНО: дедлайн минув (−{ReputationForExpelled} репутації).");
            }
            else if (client.OpenDebtsCount == 0)
            {
                Department.ReleaseClient(client);
                UnwatchClient(client);
                StudentsSaved++;
                ChangeReputation(ReputationForSaved);
                Notify($"{client.GetFullName()} закрив(ла) сесію і дякує департаменту (+{ReputationForSaved} репутації).");
            }
        }

        int salaries = DailySalaries;
        Money -= salaries;
        Notify($"Зарплати дипломатам: −{salaries} грн.");

        DeanOffice.RecoverPatience(PatienceRecoveryPerDay);

        if (Money < 0)
        {
            OverReason = GameOverReason.Bankrupt;
        }
        else if (Reputation <= 0)
        {
            OverReason = GameOverReason.ReputationLost;
        }
        else if (Day >= SessionDays)
        {
            OverReason = GameOverReason.SessionFinished;
        }

        if (IsOver)
        {
            return;
        }

        Day++;
        int strictness = StrictnessForDay(Day);
        if (strictness != DeanOffice.Strictness)
        {
            DeanOffice.Strictness = strictness;
            Notify($"Сесія в розпалі: суворість деканату зросла до {strictness}.");
        }

        StartDay();
    }


    private void StartDay()
    {
        ActionsLeft = ActionsPerDay;
        _offers.Clear();

        foreach (Student leftover in _queue)
        {
            DeanOffice.UnregisterStudent(leftover);
        }

        _queue.Clear();
        int arrivals = _random.Next(QueueSizeMin, QueueSizeMax + 1);
        for (int i = 0; i < arrivals; i++)
        {
            _queue.Add(GenerateStudent());
        }

        _market.Clear();
        for (int i = 0; i < MarketSize; i++)
        {
            _market.Add(GenerateCandidate());
        }
    }

    private Student GenerateStudent()
    {
        string firstName;
        string lastName;
        int attempts = 0;
        do
        {
            firstName = Pick(GameContent.FirstNames);
            lastName = Pick(GameContent.LastNames);
        }
        while (!_usedStudentNames.Add($"{lastName} {firstName}") && ++attempts < 50);

        string group = $"{_random.Next(1, 7)}{_random.Next(1, 4)}{_random.Next(1, 10)}п";
        Student student = new(firstName, lastName, group, _random.Next(1, 5), _random.Next(10, 61));

        int debts = _random.Next(1, 4);
        foreach (string subject in GameContent.Subjects.OrderBy(_ => _random.Next()).Take(debts))
        {
            DebtType type = (DebtType)_random.Next(1, 5);
            student.AddDebt(subject, type, Today.AddDays(_random.Next(1, 5)));
        }

        DeanOffice.RegisterStudent(student);
        return student;
    }

    private HireCandidate GenerateCandidate()
    {
        int roll = _random.Next(100);
        DiplomatRank rank = roll switch
        {
            < 50 => DiplomatRank.Intern,
            < 80 => DiplomatRank.Attache,
            < 95 => DiplomatRank.Envoy,
            _ => DiplomatRank.Ambassador
        };

        int charisma = _random.Next(30, 91);
        ExcuseDiplomat diplomat = new(_nextDiplomatId++, Pick(GameContent.FirstNames), Pick(GameContent.LastNames), rank, charisma);
        return new HireCandidate(diplomat, HireCostOf(rank) + charisma * 2);
    }

    private void OnNegotiationFinished(object? sender, EventArgs e)
    {
        if (sender is not Negotiation negotiation)
        {
            return;
        }

        negotiation.Finished -= OnNegotiationFinished;

        if (negotiation.Status == NegotiationStatus.Succeeded)
        {
            NegotiationsWon++;
            Money += FeePerSeverity * negotiation.GetTotalSeverity();
            ChangeReputation(ReputationForWin);
        }
        else if (negotiation.Status == NegotiationStatus.Failed)
        {
            NegotiationsLost++;
            ChangeReputation(-ReputationForLoss);
        }
    }

    private void OnPatienceExhausted(object? sender, EventArgs e) =>
        Notify("Деканат вичерпав терпіння і до завтра переговорів не веде.");

    private void OnDiplomatPromoted(object? sender, DiplomatPromotedEventArgs e)
    {
        if (sender is ExcuseDiplomat diplomat)
        {
            Notify($"{diplomat.GetFullName()} підвищено: {e.OldRank} → {e.NewRank}, зарплата тепер {SalaryOf(e.NewRank)} грн/день.");
        }
    }

    private void WatchClient(Student client)
    {
        DebtStatusChangedHandler handler = (debt, oldStatus, newStatus) => OnClientDebtStatusChanged(client, debt, newStatus);
        _debtWatchers[client] = handler;

        foreach (AcademicDebt debt in client.Debts)
        {
            debt.StatusChanged += handler;
        }
    }

    private void UnwatchClient(Student client)
    {
        if (!_debtWatchers.Remove(client, out DebtStatusChangedHandler? handler))
        {
            return;
        }

        foreach (AcademicDebt debt in client.Debts)
        {
            debt.StatusChanged -= handler;
        }
    }

    private void OnClientDebtStatusChanged(Student client, AcademicDebt debt, DebtStatus newStatus)
    {
        if (newStatus != DebtStatus.Closed)
        {
            return;
        }

        DebtsClosed++;
        Money += SelfCloseBonus;
        ChangeReputation(ReputationForSelfClose);
        Notify($"{client.GetFullName()} закрив(ла) «{debt.Subject}» з оцінкою {debt.Score} (+{SelfCloseBonus} грн).");
    }

    private void Notify(string message)
    {
        _log.Add(message);
        Notified?.Invoke(message);
    }

    public static int FeeFor(Negotiation negotiation) => FeePerSeverity * negotiation.GetTotalSeverity();

    private void ChangeReputation(int delta) =>
        Reputation = Math.Clamp(Reputation + delta, 0, MaxReputation);

    private T Pick<T>(IReadOnlyList<T> items) => items[_random.Next(items.Count)];

    private void EnsureNotOver()
    {
        if (IsOver)
        {
            throw new InvalidOperationException("Гру завершено.");
        }
    }

    private void EnsureActionAvailable()
    {
        EnsureNotOver();
        if (ActionsLeft <= 0)
        {
            throw new InvalidOperationException("Дії на сьогодні вичерпано — завершіть день.");
        }
    }

    private void EnsureOwnDiplomat(ExcuseDiplomat diplomat)
    {
        ArgumentNullException.ThrowIfNull(diplomat);
        if (!Department.Diplomats.Contains(diplomat))
        {
            throw new ArgumentException("Дипломат не працює в департаменті.", nameof(diplomat));
        }
    }
}
