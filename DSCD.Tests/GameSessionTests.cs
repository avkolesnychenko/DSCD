using SessionDiplomacyApp.Enums;
using SessionDiplomacyApp.Game;
using SessionDiplomacyApp.Models;

namespace SessionDiplomacyApp.Tests;

/// <summary>Правила ігрового режиму. Генератор випадкових чисел із фіксованим зерном робить тести відтворюваними.</summary>
[TestClass]
public class GameSessionTests
{
    private static readonly DateTime Start = new(2027, 1, 10);

    private GameSession _game = null!;

    /// <summary>Студенти ніколи не закривають «хвости» самі.</summary>
    private sealed class NoLuckRandom : Random
    {
        public NoLuckRandom(int seed) : base(seed) { }

        public override double NextDouble() => 0.99;
    }

    /// <summary>Студенти завжди закривають «хвости» самі.</summary>
    private sealed class LuckyRandom : Random
    {
        public LuckyRandom(int seed) : base(seed) { }

        public override double NextDouble() => 0.0;
    }

    [TestInitialize]
    public void Setup()
    {
        _game = new GameSession(new NoLuckRandom(42), Start);
    }

    private Student AcceptFirstClient()
    {
        Student student = _game.Queue[0];
        _game.AcceptClient(student);
        return student;
    }

    private ExcuseDiplomat Starter => _game.Department.Diplomats[0];

    // ---------- Старт ----------

    [TestMethod]
    public void NewGame_HasStartingState()
    {
        // Assert
        Assert.AreEqual(1, _game.Day);
        Assert.AreEqual(Start, _game.Today);
        Assert.AreEqual(GameSession.StartMoney, _game.Money);
        Assert.AreEqual(GameSession.StartReputation, _game.Reputation);
        Assert.AreEqual(GameSession.ActionsPerDay, _game.ActionsLeft);
        Assert.AreEqual(1, _game.Department.Diplomats.Count);
        Assert.AreEqual(DiplomatRank.Attache, Starter.Rank);
        Assert.AreEqual(2, Starter.Excuses.Count);
        Assert.IsTrue(_game.Queue.Count is >= 1 and <= 2);
        Assert.AreEqual(2, _game.HireMarket.Count);
        Assert.AreEqual(5, _game.DeanOffice.Strictness);
        Assert.IsFalse(_game.IsOver);
    }

    [TestMethod]
    public void NewGame_QueueStudentsHaveDebtsAndAreRegistered()
    {
        // Assert
        foreach (Student student in _game.Queue)
        {
            Assert.IsTrue(student.OpenDebtsCount is >= 1 and <= 3);
            Assert.IsTrue(_game.DeanOffice.IsRegistered(student));
            Assert.IsTrue(student.Debts.All(d => d.Deadline > Start && d.Deadline <= Start.AddDays(4)));
        }
    }

    [TestMethod]
    [DataRow(1, 5)]
    [DataRow(3, 5)]
    [DataRow(4, 6)]
    [DataRow(7, 7)]
    [DataRow(10, 8)]
    public void StrictnessForDay_GrowsEveryThreeDays(int day, int expected)
    {
        // Act & Assert
        Assert.AreEqual(expected, GameSession.StrictnessForDay(day));
    }

    // ---------- Дії ----------

    [TestMethod]
    public void AcceptClient_FromQueue_PaysAdvanceAndUsesAction()
    {
        // Act
        Student student = AcceptFirstClient();

        // Assert
        Assert.AreEqual(GameSession.StartMoney + GameSession.ClientAdvance, _game.Money);
        Assert.AreEqual(GameSession.ActionsPerDay - 1, _game.ActionsLeft);
        Assert.AreSame(student, _game.Department.Clients[0]);
        Assert.IsFalse(_game.Queue.Contains(student));
    }

    [TestMethod]
    public void AcceptClient_NotFromQueue_ThrowsArgumentException()
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentException>(() => _game.AcceptClient(TestData.Student()));
    }

    [TestMethod]
    public void Action_WhenNoActionsLeft_ThrowsInvalidOperationException()
    {
        // Arrange – три дії на вигадування відмазок
        for (int i = 0; i < GameSession.ActionsPerDay; i++)
        {
            _game.InventExcuse(Starter, _game.GetExcuseOffers(Starter)[0]);
        }

        // Act & Assert
        Assert.AreEqual(0, _game.ActionsLeft);
        Assert.ThrowsExactly<InvalidOperationException>(() => _game.AcceptClient(_game.Queue[0]));
    }

    [TestMethod]
    public void GetExcuseOffers_SameDuringDay_AndNotInArsenal()
    {
        // Act
        IReadOnlyList<ExcuseOffer> first = _game.GetExcuseOffers(Starter);
        IReadOnlyList<ExcuseOffer> second = _game.GetExcuseOffers(Starter);

        // Assert
        Assert.AreEqual(3, first.Count);
        Assert.IsTrue(first.SequenceEqual(second));
        Assert.IsFalse(first.Any(o => Starter.Excuses.Any(e => e.Text == o.Text)));
        Assert.IsTrue(first.All(o => o.Credibility is >= 1 and <= 100));
    }

    [TestMethod]
    public void InventExcuse_AddsToArsenalAndRemovesOffer()
    {
        // Arrange
        ExcuseOffer offer = _game.GetExcuseOffers(Starter)[0];

        // Act
        Excuse excuse = _game.InventExcuse(Starter, offer);

        // Assert
        Assert.AreEqual(3, Starter.Excuses.Count);
        Assert.AreEqual(offer.Text, excuse.Text);
        Assert.IsFalse(_game.GetExcuseOffers(Starter).Contains(offer));
        Assert.AreEqual(GameSession.ActionsPerDay - 1, _game.ActionsLeft);
    }

    [TestMethod]
    public void Hire_Affordable_DeductsCostAndAddsDiplomat()
    {
        // Arrange
        HireCandidate candidate = _game.HireMarket.OrderBy(c => c.Cost).First();
        Assert.IsTrue(candidate.Cost <= _game.Money, "Для цього зерна має бути доступний кандидат.");
        int moneyBefore = _game.Money;

        // Act
        ExcuseDiplomat hired = _game.Hire(candidate);

        // Assert
        Assert.AreEqual(moneyBefore - candidate.Cost, _game.Money);
        Assert.AreEqual(2, _game.Department.Diplomats.Count);
        Assert.AreSame(hired, _game.Department.Diplomats[1]);
        Assert.IsFalse(_game.HireMarket.Contains(candidate));
    }

    // ---------- Переговори ----------

    [TestMethod]
    public void Negotiation_Won_PaysFeeAndRaisesReputation()
    {
        // Arrange – аташе, харизма 55: 27 + 70 / 2 = 62 > опір 50
        Student client = AcceptFirstClient();
        Excuse best = Starter.GetBestExcuse()!;
        int moneyBefore = _game.Money;

        // Act
        Negotiation negotiation = _game.BeginNegotiation(Starter, client, client.GetOpenDebts());
        bool result = _game.PlayRound(negotiation, best);

        // Assert
        Assert.IsTrue(result);
        Assert.AreEqual(moneyBefore + GameSession.FeeFor(negotiation), _game.Money);
        Assert.AreEqual(GameSession.StartReputation + GameSession.ReputationForWin, _game.Reputation);
        Assert.AreEqual(1, _game.NegotiationsWon);
        Assert.IsTrue(client.GetOpenDebts().All(d => d.Status == DebtStatus.Extended));
        Assert.AreEqual(GameSession.ActionsPerDay - 2, _game.ActionsLeft);
    }

    [TestMethod]
    public void Negotiation_Lost_LowersReputationOnce()
    {
        // Arrange – суворий деканат: аташе не переконає
        _game.DeanOffice.Strictness = 10;
        Student client = AcceptFirstClient();
        Negotiation negotiation = _game.BeginNegotiation(Starter, client, client.GetOpenDebts());
        _game.InventExcuse(Starter, _game.GetExcuseOffers(Starter)[0]);

        // Act – три невдалі раунди
        foreach (Excuse excuse in Starter.Excuses.ToList())
        {
            _game.PlayRound(negotiation, excuse);
        }

        // Assert
        Assert.AreEqual(NegotiationStatus.Failed, negotiation.Status);
        Assert.AreEqual(GameSession.StartReputation - GameSession.ReputationForLoss, _game.Reputation);
        Assert.AreEqual(1, _game.NegotiationsLost);
    }

    [TestMethod]
    public void Abandon_CancelsAndLowersReputation()
    {
        // Arrange
        Student client = AcceptFirstClient();
        Negotiation negotiation = _game.BeginNegotiation(Starter, client, client.GetOpenDebts());

        // Act
        _game.Abandon(negotiation);

        // Assert
        Assert.AreEqual(NegotiationStatus.Cancelled, negotiation.Status);
        Assert.AreEqual(GameSession.StartReputation - GameSession.ReputationForAbandon, _game.Reputation);
        Assert.IsTrue(client.GetOpenDebts().All(d => d.Status == DebtStatus.Open));
    }

    [TestMethod]
    public void BeginNegotiation_DeanOutOfPatience_ThrowsAndKeepsAction()
    {
        // Arrange
        Student client = AcceptFirstClient();
        _game.DeanOffice.LosePatience(100);

        // Act & Assert
        Assert.ThrowsExactly<InvalidOperationException>(
            () => _game.BeginNegotiation(Starter, client, client.GetOpenDebts()));
        Assert.AreEqual(GameSession.ActionsPerDay - 1, _game.ActionsLeft);
        Assert.AreEqual(0, _game.Department.Negotiations.Count);
    }

    [TestMethod]
    public void BeginNegotiation_DiplomatAlreadyNegotiating_ThrowsInvalidOperationException()
    {
        // Arrange
        Student client = AcceptFirstClient();
        _game.BeginNegotiation(Starter, client, client.GetOpenDebts().Take(1));

        // Act & Assert
        Assert.ThrowsExactly<InvalidOperationException>(
            () => _game.BeginNegotiation(Starter, client, client.GetOpenDebts().Take(1)));
    }

    // ---------- Кінець дня ----------

    [TestMethod]
    public void EndDay_AdvancesDayPaysSalariesAndRefreshes()
    {
        // Arrange
        Student leftover = _game.Queue[0];
        _game.DeanOffice.LosePatience(50);

        // Act
        _game.EndDay();

        // Assert
        Assert.AreEqual(2, _game.Day);
        Assert.AreEqual(Start.AddDays(1), _game.Today);
        Assert.AreEqual(GameSession.StartMoney - GameSession.SalaryOf(DiplomatRank.Attache), _game.Money);
        Assert.AreEqual(GameSession.ActionsPerDay, _game.ActionsLeft);
        Assert.AreEqual(50 + GameSession.PatienceRecoveryPerDay, _game.DeanOffice.Patience);
        Assert.IsFalse(_game.Queue.Contains(leftover));
        Assert.IsFalse(_game.DeanOffice.IsRegistered(leftover));
    }

    [TestMethod]
    public void EndDay_UnfinishedNegotiation_IsCancelledWithPenalty()
    {
        // Arrange
        Student client = AcceptFirstClient();
        Negotiation negotiation = _game.BeginNegotiation(Starter, client, client.GetOpenDebts());

        // Act
        _game.EndDay();

        // Assert
        Assert.AreEqual(NegotiationStatus.Cancelled, negotiation.Status);
        Assert.AreEqual(GameSession.StartReputation - GameSession.ReputationForAbandon, _game.Reputation);
    }

    [TestMethod]
    public void EndDay_DeadlinePassed_StudentExpelled()
    {
        // Arrange – студенти самі нічого не закривають, переговорів немає
        Student client = AcceptFirstClient();
        DateTime lastDeadline = client.Debts.Max(d => d.Deadline);

        // Act
        while (_game.Today <= lastDeadline && _game.StudentsExpelled == 0)
        {
            _game.EndDay();
        }

        // Assert
        Assert.AreEqual(1, _game.StudentsExpelled);
        Assert.IsFalse(_game.Department.Clients.Contains(client));
        Assert.IsFalse(_game.DeanOffice.IsRegistered(client));
        Assert.IsTrue(_game.Reputation < GameSession.StartReputation);
        Assert.IsTrue(_game.DayLog.Any(l => l.Contains("ВІДРАХОВАНО")));
    }

    [TestMethod]
    public void EndDay_StudentClosesAllDebts_IsSavedAndLeaves()
    {
        // Arrange – студенти завжди закривають «хвости»
        GameSession lucky = new(new LuckyRandom(7), Start);
        Student client = lucky.Queue[0];
        lucky.AcceptClient(client);
        int debts = client.OpenDebtsCount;

        // Act
        lucky.EndDay();

        // Assert
        Assert.AreEqual(0, client.OpenDebtsCount);
        Assert.AreEqual(debts, lucky.DebtsClosed);
        Assert.AreEqual(1, lucky.StudentsSaved);
        Assert.AreEqual(0, lucky.Department.Clients.Count);
        Assert.IsTrue(lucky.Reputation > GameSession.StartReputation);
    }

    [TestMethod]
    public void EndDay_AfterLastDay_SessionFinishedAndActionsBlocked()
    {
        // Act
        for (int i = 0; i < GameSession.SessionDays; i++)
        {
            _game.EndDay();
        }

        // Assert
        Assert.IsTrue(_game.IsOver);
        Assert.AreEqual(GameOverReason.SessionFinished, _game.OverReason);
        Assert.AreEqual(GameSession.SessionDays, _game.Day);
        Assert.ThrowsExactly<InvalidOperationException>(() => _game.EndDay());
    }

    [TestMethod]
    public void EndDay_StrictnessRisesOnDayFour()
    {
        // Act
        for (int i = 0; i < 3; i++)
        {
            _game.EndDay();
        }

        // Assert
        Assert.AreEqual(4, _game.Day);
        Assert.AreEqual(6, _game.DeanOffice.Strictness);
    }

    // ---------- Підсумок ----------

    [TestMethod]
    public void Surrender_EndsGame()
    {
        // Act
        _game.Surrender();

        // Assert
        Assert.AreEqual(GameOverReason.Surrendered, _game.OverReason);
        Assert.ThrowsExactly<InvalidOperationException>(() => _game.AcceptClient(_game.Queue[0]));
    }

    [TestMethod]
    public void Score_StartingValue_IsMoneyPlusReputation()
    {
        // Act & Assert – 400 + 50 × 10
        Assert.AreEqual(GameSession.StartMoney + GameSession.StartReputation * 10, _game.Score);
    }
}
