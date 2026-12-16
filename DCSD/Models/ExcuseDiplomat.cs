using SessionDiplomacyApp.Enums;
using SessionDiplomacyApp.Events;
using SessionDiplomacyApp.Interfaces;

namespace SessionDiplomacyApp.Models;


public class ExcuseDiplomat : Person
{
    public const int SuccessesPerRank = 5;

    public static readonly IComparer<ExcuseDiplomat> EffectivenessComparer = new EffectivenessComparerImpl();

    private readonly List<Excuse> _excuses = new();

    private int _successesSinceLastPromotion;

    public ExcuseDiplomat(int id, string firstName, string lastName, DiplomatRank rank, int charisma)
        : base(firstName, lastName, charisma)
    {
        if (id <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(id), id, "Ідентифікатор має бути додатним.");
        }

        if (!Enum.IsDefined(rank))
        {
            throw new ArgumentOutOfRangeException(nameof(rank), rank, "Невідомий ранг.");
        }

        Id = id;
        Rank = rank;
    }

    public int Id { get; }

    public DiplomatRank Rank { get; private set; }

    public int SuccessfulNegotiations { get; private set; }

    public IReadOnlyList<Excuse> Excuses => _excuses.AsReadOnly();

    public int? ExcuseLimit => Rank switch
    {
        DiplomatRank.Intern => 3,
        DiplomatRank.Attache => 5,
        DiplomatRank.Envoy => 10,
        _ => null
    };

    public int SuccessesRequiredForPromotion => SuccessesPerRank * (int)Rank;

    public int SuccessesSinceLastPromotion => _successesSinceLastPromotion;

    public bool IsEligibleForPromotion =>
        Rank != DiplomatRank.Ambassador && _successesSinceLastPromotion >= SuccessesRequiredForPromotion;

    public override string Role => "Дипломат";

    public override double CharismaFactor => GetRankMultiplier() * 0.5;

    public double GetRankMultiplier() => Rank switch
    {
        DiplomatRank.Intern => 0.5,
        DiplomatRank.Attache => 1.0,
        DiplomatRank.Envoy => 1.5,
        DiplomatRank.Ambassador => 2.0,
        _ => throw new InvalidOperationException("Невідомий ранг.")
    };

    public Excuse InventExcuse(string text, ExcuseType type, int credibility)
    {
        string normalized = Excuse.ValidateText(text);

        if (_excuses.Any(e => string.Equals(e.Text, normalized, StringComparison.CurrentCultureIgnoreCase)))
        {
            throw new InvalidOperationException($"Відмазка «{normalized}» уже є в арсеналі.");
        }

        if (ExcuseLimit is int limit && _excuses.Count >= limit)
        {
            throw new InvalidOperationException($"Арсенал рангу {Rank} обмежено {limit} відмазками.");
        }

        Excuse excuse = new(normalized, type, credibility);
        _excuses.Add(excuse);
        return excuse;
    }

    public bool RemoveExcuse(string text)
    {
        Excuse? excuse = _excuses.FirstOrDefault(
            e => string.Equals(e.Text, text?.Trim(), StringComparison.CurrentCultureIgnoreCase));
        return excuse is not null && _excuses.Remove(excuse);
    }

    public Excuse? GetBestExcuse() => FindExcuses(e => !e.IsWornOut).Max();

    public List<Excuse> FindExcuses(Predicate<Excuse> match)
    {
        ArgumentNullException.ThrowIfNull(match);
        return _excuses.FindAll(match);
    }

    public bool OwnsExcuse(Excuse excuse) => _excuses.Contains(excuse);

    public override int CalculatePersuasionPower(Excuse excuse)
    {
        ArgumentNullException.ThrowIfNull(excuse);

        if (!OwnsExcuse(excuse))
        {
            throw new ArgumentException("Чужою відмазкою переконувати не можна.", nameof(excuse));
        }

        return base.CalculatePersuasionPower(excuse);
    }

    public event EventHandler<DiplomatPromotedEventArgs>? Promoted;

    public void RegisterSuccess()
    {
        SuccessfulNegotiations++;
        _successesSinceLastPromotion++;
    }

    public void Promote()
    {
        if (Rank == DiplomatRank.Ambassador)
        {
            throw new InvalidOperationException("Посол — найвищий ранг.");
        }

        if (!IsEligibleForPromotion)
        {
            throw new InvalidOperationException(
                $"Для підвищення потрібно {SuccessesRequiredForPromotion} успіхів, є {_successesSinceLastPromotion}.");
        }

        DiplomatRank oldRank = Rank;
        Rank++;
        _successesSinceLastPromotion = 0;
        Promoted?.Invoke(this, new DiplomatPromotedEventArgs(oldRank, Rank));
    }

    public override string GetStatus()
    {
        string limit = ExcuseLimit?.ToString() ?? "∞";
        return $"ранг {Rank}, успіхів {SuccessfulNegotiations}, відмазок {_excuses.Count}/{limit}";
    }

    public override string PrintToDisplay() => $"#{Id} {base.PrintToDisplay()}";

    private sealed class EffectivenessComparerImpl : IComparer<ExcuseDiplomat>
    {
        public int Compare(ExcuseDiplomat? x, ExcuseDiplomat? y)
        {
            if (ReferenceEquals(x, y)) return 0;
            if (x is null) return -1;
            if (y is null) return 1;

            int result = x.SuccessfulNegotiations.CompareTo(y.SuccessfulNegotiations);
            if (result == 0) result = x.Charisma.CompareTo(y.Charisma);
            if (result == 0) result = x.Rank.CompareTo(y.Rank);
            return result;
        }
    }
}
