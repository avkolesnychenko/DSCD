using System.Collections;
using SessionDiplomacyApp.Enums;
using SessionDiplomacyApp.Interfaces;

namespace SessionDiplomacyApp.Models;

public class CrisisDiplomacyDepartment : IPrintable, IEnumerable<Negotiation>
{
    private readonly List<ExcuseDiplomat> _diplomats = new();

    private readonly List<Student> _clients = new();

    private readonly List<Negotiation> _negotiations = new();

    private string _name = string.Empty;
    private int _nextNegotiationId = 1;

    public CrisisDiplomacyDepartment(string name)
    {
        Name = name;
    }

    public string Name
    {
        get => _name;
        set
        {
            string trimmed = value?.Trim() ?? string.Empty;
            _name = trimmed.Length == 0
                ? throw new ArgumentException("Назва департаменту не може бути порожньою.", nameof(Name))
                : trimmed;
        }
    }

    public IReadOnlyList<ExcuseDiplomat> Diplomats => _diplomats.AsReadOnly();

    public IReadOnlyList<Student> Clients => _clients.AsReadOnly();

    public IReadOnlyList<Negotiation> Negotiations => _negotiations.AsReadOnly();

    public bool HireDiplomat(ExcuseDiplomat diplomat)
    {
        ArgumentNullException.ThrowIfNull(diplomat);

        if (FindDiplomat(diplomat.Id) is not null)
        {
            return false;
        }

        _diplomats.Add(diplomat);
        return true;
    }

    public bool FireDiplomat(int diplomatId)
    {
        ExcuseDiplomat? diplomat = FindDiplomat(diplomatId);
        if (diplomat is null)
        {
            return false;
        }

        if (_negotiations.Any(n => n.Diplomat == diplomat && n.IsActive))
        {
            throw new InvalidOperationException("Дипломат має незавершені переговори.");
        }

        return _diplomats.Remove(diplomat);
    }

    public ExcuseDiplomat? FindDiplomat(int diplomatId) => _diplomats.FirstOrDefault(d => d.Id == diplomatId);

    public bool AcceptClient(Student student)
    {
        ArgumentNullException.ThrowIfNull(student);

        if (_clients.Contains(student))
        {
            return false;
        }

        _clients.Add(student);
        return true;
    }

    public bool ReleaseClient(Student student)
    {
        ArgumentNullException.ThrowIfNull(student);

        if (_negotiations.Any(n => n.Student == student && n.IsActive))
        {
            throw new InvalidOperationException("Щодо студента тривають переговори.");
        }

        return _clients.Remove(student);
    }

    public Negotiation OpenNegotiation(int diplomatId, DeanOffice deanOffice,
                                       Student student, IEnumerable<AcademicDebt> debts)
    {
        ArgumentNullException.ThrowIfNull(deanOffice);
        ArgumentNullException.ThrowIfNull(student);
        ArgumentNullException.ThrowIfNull(debts);

        ExcuseDiplomat diplomat = FindDiplomat(diplomatId)
            ?? throw new ArgumentException($"Дипломата #{diplomatId} не найнято в департаменті.", nameof(diplomatId));

        if (!_clients.Contains(student))
        {
            throw new ArgumentException("Студент не є клієнтом департаменту.", nameof(student));
        }

        Negotiation negotiation = new(_nextNegotiationId, diplomat, deanOffice, student, debts);
        _nextNegotiationId++;
        _negotiations.Add(negotiation);
        return negotiation;
    }

    public Negotiation? FindNegotiation(int id) => _negotiations.FirstOrDefault(n => n.Id == id);

    public List<Negotiation> GetNegotiationsByStatus(NegotiationStatus status) =>
        FindNegotiations(n => n.Status == status);

    public List<Negotiation> FindNegotiations(Predicate<Negotiation> match)
    {
        ArgumentNullException.ThrowIfNull(match);
        return _negotiations.FindAll(match);
    }

    public double GetSuccessRate()
    {
        int finished = _negotiations.Count(n => n.IsFinished);
        if (finished == 0)
        {
            return 0.0;
        }

        int succeeded = _negotiations.Count(n => n.Status == NegotiationStatus.Succeeded);
        return succeeded * 100.0 / finished;
    }

    public ExcuseDiplomat? FindBestDiplomat() => _diplomats.Max(ExcuseDiplomat.EffectivenessComparer);

    public List<ExcuseDiplomat> GetDiplomatRanking() =>
        GetDiplomatRanking((x, y) => ExcuseDiplomat.EffectivenessComparer.Compare(y, x));

    public List<ExcuseDiplomat> GetDiplomatRanking(Comparison<ExcuseDiplomat> comparison)
    {
        ArgumentNullException.ThrowIfNull(comparison);
        List<ExcuseDiplomat> ranking = new(_diplomats);
        ranking.Sort(comparison);
        return ranking;
    }

    public IEnumerator<Negotiation> GetEnumerator() => _negotiations.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public string PrintToDisplay() =>
        $"{Name} | дипломатів: {_diplomats.Count}, клієнтів: {_clients.Count}, переговорів: {_negotiations.Count}" +
        $", успішність: {GetSuccessRate():0.#} %";

    public override string ToString() => PrintToDisplay();
}
