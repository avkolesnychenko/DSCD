using SessionDiplomacyApp.Enums;
using SessionDiplomacyApp.Events;
using SessionDiplomacyApp.Game;
using SessionDiplomacyApp.Models;

namespace SessionDiplomacyApp.Tests;

[TestClass]
public class EventTests
{
    private ExcuseDiplomat _ambassador = null!;
    private DeanOffice _deanOffice = null!;
    private Student _student = null!;
    private AcademicDebt _debt = null!;

    private sealed class NoLuckRandom : Random
    {
        public NoLuckRandom(int seed) : base(seed) { }

        public override double NextDouble() => 0.99;
    }

    private sealed class LuckyRandom : Random
    {
        public LuckyRandom(int seed) : base(seed) { }

        public override double NextDouble() => 0.0;
    }

    [TestInitialize]
    public void Setup()
    {
        _ambassador = TestData.Ambassador();
        _deanOffice = TestData.DeanOffice();
        _student = TestData.Student();
        _deanOffice.RegisterStudent(_student);
        _debt = _student.AddDebt("ООП", DebtType.Lab, TestData.Deadline);
    }

    [TestMethod]
    public void StatusChanged_MarkUnderNegotiation_RaisedWithOldAndNewStatus()
    {
        List<(AcademicDebt Debt, DebtStatus Old, DebtStatus New)> calls = new();
        _debt.StatusChanged += (d, o, n) => calls.Add((d, o, n));

        _debt.MarkUnderNegotiation();

        Assert.AreEqual(1, calls.Count);
        Assert.AreSame(_debt, calls[0].Debt);
        Assert.AreEqual(DebtStatus.Open, calls[0].Old);
        Assert.AreEqual(DebtStatus.UnderNegotiation, calls[0].New);
    }

    [TestMethod]
    public void StatusChanged_ExtendThenClose_RaisedForEachChange()
    {
        List<DebtStatus> statuses = new();
        _debt.StatusChanged += (d, o, n) => statuses.Add(n);

        _debt.Extend(7);
        _debt.Close(80);

        CollectionAssert.AreEqual(new[] { DebtStatus.Extended, DebtStatus.Closed }, statuses);
    }

    [TestMethod]
    public void StatusChanged_ExtendExtendedDebt_NotRaisedWhenStatusSame()
    {
        _debt.Extend(7);
        int calls = 0;
        _debt.StatusChanged += (d, o, n) => calls++;

        _debt.Extend(7);

        Assert.AreEqual(0, calls);
        Assert.AreEqual(2, _debt.ExtensionsCount);
    }

    [TestMethod]
    public void StatusChanged_HandlerSeesNewStatusAndScore()
    {
        DebtStatus seenStatus = DebtStatus.Open;
        int? seenScore = null;
        _debt.StatusChanged += (d, o, n) => { seenStatus = d.Status; seenScore = d.Score; };

        _student.CloseDebt("ООП", 95);

        Assert.AreEqual(DebtStatus.Closed, seenStatus);
        Assert.AreEqual(95, seenScore);
    }

    [TestMethod]
    public void StatusChanged_Unsubscribed_NotRaised()
    {
        int calls = 0;
        void Handler(AcademicDebt d, DebtStatus o, DebtStatus n) => calls++;
        _debt.StatusChanged += Handler;
        _debt.StatusChanged -= Handler;

        _debt.Extend(7);

        Assert.AreEqual(0, calls);
    }

    [TestMethod]
    public void StatusChanged_NoSubscribers_DoesNotThrow()
    {
        _debt.Extend(7);

        Assert.AreEqual(DebtStatus.Extended, _debt.Status);
    }

    [TestMethod]
    public void RoundCompleted_SuccessfulRound_ArgsDescribeRound()
    {
        Excuse excuse = _ambassador.InventExcuse("Ноутбук згорів", ExcuseType.TechnicalFailure, 70);
        Negotiation negotiation = new(1, _ambassador, _deanOffice, _student, new[] { _debt });
        NegotiationRoundEventArgs? args = null;
        object? source = null;
        negotiation.RoundCompleted += (s, e) => { source = s; args = e; };
        negotiation.Start();

        negotiation.PresentExcuse(excuse);

        Assert.IsNotNull(args);
        Assert.AreSame(negotiation, source);
        Assert.AreEqual(1, args.RoundNumber);
        Assert.AreSame(excuse, args.Excuse);
        Assert.AreEqual(125, args.Power);
        Assert.AreEqual(80, args.Resistance);
        Assert.IsTrue(args.Convinced);
    }

    [TestMethod]
    public void RoundCompleted_FailedRounds_ResistanceGrowsEachRound()
    {
        ExcuseDiplomat intern = TestData.Intern();
        Negotiation negotiation = new(1, intern, _deanOffice, _student, new[] { _debt });
        List<NegotiationRoundEventArgs> rounds = new();
        negotiation.RoundCompleted += (s, e) => rounds.Add(e);
        negotiation.Start();

        negotiation.PresentExcuse(intern.InventExcuse("Застряг у ліфті", ExcuseType.ForceMajeure, 70));
        negotiation.PresentExcuse(intern.InventExcuse("Захворів кіт", ExcuseType.Illness, 50));

        Assert.AreEqual(2, rounds.Count);
        Assert.AreEqual(80, rounds[0].Resistance);
        Assert.AreEqual(85, rounds[1].Resistance);
        Assert.AreEqual(45, rounds[0].Power);
        Assert.IsFalse(rounds[1].Convinced);
        Assert.AreEqual(2, rounds[1].RoundNumber);
    }

    [TestMethod]
    public void Finished_Success_RaisedOnceWithFinalStatus()
    {
        Negotiation negotiation = new(1, _ambassador, _deanOffice, _student, new[] { _debt });
        List<NegotiationStatus> statuses = new();
        negotiation.Finished += (s, e) => statuses.Add(((Negotiation)s!).Status);
        negotiation.Start();

        negotiation.PresentExcuse(_ambassador.InventExcuse("Ноутбук згорів", ExcuseType.TechnicalFailure, 70));

        CollectionAssert.AreEqual(new[] { NegotiationStatus.Succeeded }, statuses);
    }

    [TestMethod]
    public void Finished_FailedRound_NotRaisedUntilLastRound()
    {
        ExcuseDiplomat intern = TestData.Intern();
        Negotiation negotiation = new(1, intern, _deanOffice, _student, new[] { _debt });
        int finished = 0;
        negotiation.Finished += (s, e) => finished++;
        negotiation.Start();

        negotiation.PresentExcuse(intern.InventExcuse("Застряг у ліфті", ExcuseType.ForceMajeure, 70));
        negotiation.PresentExcuse(intern.InventExcuse("Захворів кіт", ExcuseType.Illness, 50));
        int afterTwoRounds = finished;
        negotiation.PresentExcuse(intern.InventExcuse("Сайт не відкривався", ExcuseType.TechnicalFailure, 60));

        Assert.AreEqual(0, afterTwoRounds);
        Assert.AreEqual(1, finished);
        Assert.AreEqual(NegotiationStatus.Failed, negotiation.Status);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Finished_Cancel_RaisedWithCancelledStatus(bool started)
    {
        Negotiation negotiation = new(1, _ambassador, _deanOffice, _student, new[] { _debt });
        NegotiationStatus? status = null;
        negotiation.Finished += (s, e) => status = ((Negotiation)s!).Status;
        if (started)
        {
            negotiation.Start();
        }

        negotiation.Cancel();

        Assert.AreEqual(NegotiationStatus.Cancelled, status);
    }

    [TestMethod]
    public void PatienceExhausted_ReachesZero_RaisedOnce()
    {
        int calls = 0;
        object? source = null;
        _deanOffice.PatienceExhausted += (s, e) => { calls++; source = s; };

        _deanOffice.LosePatience(60);
        _deanOffice.LosePatience(60);
        _deanOffice.LosePatience(10);

        Assert.AreEqual(1, calls);
        Assert.AreSame(_deanOffice, source);
    }

    [TestMethod]
    public void PatienceExhausted_PatienceLeft_NotRaised()
    {
        int calls = 0;
        _deanOffice.PatienceExhausted += (s, e) => calls++;

        _deanOffice.LosePatience(99);

        Assert.AreEqual(0, calls);
        Assert.AreEqual(1, _deanOffice.Patience);
    }

    [TestMethod]
    public void PatienceExhausted_AfterRecovery_RaisedAgain()
    {
        int calls = 0;
        _deanOffice.PatienceExhausted += (s, e) => calls++;

        _deanOffice.LosePatience(100);
        _deanOffice.RecoverPatience(20);
        _deanOffice.LosePatience(20);

        Assert.AreEqual(2, calls);
    }

    [TestMethod]
    public void PatienceExhausted_ByNegotiation_RaisedAndNegotiationFails()
    {
        _deanOffice.LosePatience(90);
        int calls = 0;
        _deanOffice.PatienceExhausted += (s, e) => calls++;
        ExcuseDiplomat intern = TestData.Intern();
        Negotiation negotiation = new(1, intern, _deanOffice, _student, new[] { _debt });
        negotiation.Start();

        negotiation.PresentExcuse(intern.InventExcuse("Застряг у ліфті", ExcuseType.ForceMajeure, 70));

        Assert.AreEqual(1, calls);
        Assert.AreEqual(NegotiationStatus.Failed, negotiation.Status);
    }

    [TestMethod]
    public void Promoted_Intern_RaisedWithOldAndNewRank()
    {
        ExcuseDiplomat intern = TestData.Intern();
        DiplomatPromotedEventArgs? args = null;
        intern.Promoted += (s, e) => args = e;
        for (int i = 0; i < 5; i++)
        {
            intern.RegisterSuccess();
        }

        intern.Promote();

        Assert.IsNotNull(args);
        Assert.AreEqual(DiplomatRank.Intern, args.OldRank);
        Assert.AreEqual(DiplomatRank.Attache, args.NewRank);
    }

    [TestMethod]
    public void Promoted_NotEligible_NotRaised()
    {
        ExcuseDiplomat intern = TestData.Intern();
        int calls = 0;
        intern.Promoted += (s, e) => calls++;

        Assert.ThrowsExactly<InvalidOperationException>(() => intern.Promote());
        Assert.AreEqual(0, calls);
    }

    [TestMethod]
    public void Notified_GameNight_StudentClosesDebt_MessageRaised()
    {
        GameSession game = new(new LuckyRandom(7), new DateTime(2027, 1, 10));
        List<string> messages = new();
        game.Notified += messages.Add;
        game.AcceptClient(game.Queue[0]);

        game.EndDay();

        Assert.IsTrue(messages.Any(m => m.Contains("з оцінкою")));
        Assert.IsTrue(messages.Any(m => m.Contains("закрив(ла) сесію")));
        CollectionAssert.AreEqual(game.DayLog.ToList(), messages);
    }

    [TestMethod]
    public void Notified_GameNight_Expelled_MessageRaised()
    {
        GameSession game = new(new NoLuckRandom(42), new DateTime(2027, 1, 10));
        List<string> messages = new();
        game.Notified += messages.Add;
        Student client = game.Queue[0];
        game.AcceptClient(client);
        DateTime lastDeadline = client.Debts.Max(d => d.Deadline);

        while (game.Today <= lastDeadline && game.StudentsExpelled == 0)
        {
            game.EndDay();
        }

        Assert.IsTrue(messages.Any(m => m.Contains("ВІДРАХОВАНО")));
    }

    [TestMethod]
    public void Notified_GameDeanOutOfPatience_MessageRaised()
    {
        GameSession game = new(new NoLuckRandom(42), new DateTime(2027, 1, 10));
        List<string> messages = new();
        game.Notified += messages.Add;

        game.DeanOffice.LosePatience(100);

        Assert.AreEqual(1, messages.Count);
        StringAssert.Contains(messages[0], "вичерпав терпіння");
    }

    [TestMethod]
    public void Notified_GamePromotion_MessageRaised()
    {
        GameSession game = new(new NoLuckRandom(42), new DateTime(2027, 1, 10));
        List<string> messages = new();
        game.Notified += messages.Add;
        ExcuseDiplomat starter = game.Department.Diplomats[0];
        for (int i = 0; i < 10; i++)
        {
            starter.RegisterSuccess();
        }

        game.Promote(starter);

        Assert.AreEqual(1, messages.Count);
        StringAssert.Contains(messages[0], "Attache → Envoy");
    }

    [TestMethod]
    public void Notified_Unsubscribed_NoMessages()
    {
        GameSession game = new(new LuckyRandom(7), new DateTime(2027, 1, 10));
        List<string> messages = new();
        game.Notified += messages.Add;
        game.Notified -= messages.Add;
        game.AcceptClient(game.Queue[0]);

        game.EndDay();

        Assert.AreEqual(0, messages.Count);
        Assert.IsTrue(game.DayLog.Count > 0);
    }

    [TestMethod]
    public void GameSession_NegotiationFinishedEvent_SettlesOnlyOnce()
    {
        GameSession game = new(new NoLuckRandom(42), new DateTime(2027, 1, 10));
        Student client = game.Queue[0];
        game.AcceptClient(client);
        ExcuseDiplomat starter = game.Department.Diplomats[0];
        Negotiation negotiation = game.BeginNegotiation(starter, client, client.GetOpenDebts());
        game.PlayRound(negotiation, starter.GetBestExcuse()!);
        int moneyAfterWin = game.Money;

        Assert.AreEqual(NegotiationStatus.Succeeded, negotiation.Status);
        Assert.ThrowsExactly<InvalidOperationException>(() => negotiation.Cancel());
        Assert.AreEqual(moneyAfterWin, game.Money);
        Assert.AreEqual(1, game.NegotiationsWon);
    }

    [TestMethod]
    public void GameSession_ReleasedClient_DebtChangesNoLongerCounted()
    {
        GameSession game = new(new LuckyRandom(7), new DateTime(2027, 1, 10));
        Student client = game.Queue[0];
        game.AcceptClient(client);
        game.EndDay();
        int closedBefore = game.DebtsClosed;
        AcademicDebt extra = client.AddDebt("Додаткова дисципліна", DebtType.Lab, game.Today.AddDays(3));

        client.CloseDebt(extra.Subject, 90);

        Assert.AreEqual(closedBefore, game.DebtsClosed);
        Assert.IsFalse(game.Department.Clients.Contains(client));
    }
}
