using SessionDiplomacyApp.Enums;
using SessionDiplomacyApp.Models;

namespace SessionDiplomacyApp.Tests;

[TestClass]
public class NegotiationTests
{
    private ExcuseDiplomat _ambassador = null!;
    private DeanOffice _deanOffice = null!;
    private Student _student = null!;
    private AcademicDebt _debt = null!;
    private Negotiation _negotiation = null!;

    [TestInitialize]
    public void Setup()
    {
        _ambassador = TestData.Ambassador();
        _deanOffice = TestData.DeanOffice();   // опір 80
        _student = TestData.Student();
        _deanOffice.RegisterStudent(_student);
        _debt = _student.AddDebt("ООП", DebtType.Lab, TestData.Deadline);
        _negotiation = new Negotiation(1, _ambassador, _deanOffice, _student, new[] { _debt });
    }

    [TestCleanup]
    public void Cleanup()
    {
        _negotiation = null!;
        _debt = null!;
    }

    private Negotiation CreateFor(ExcuseDiplomat diplomat) =>
        new(2, diplomat, _deanOffice, _student, new[] { _debt });

    // ---------- Конструктор ----------

    [TestMethod]
    public void Constructor_ValidData_SetsPlannedStatusAndReferences()
    {
        // Assert – агрегація: зберігаються посилання на передані об'єкти
        Assert.AreEqual(1, _negotiation.Id);
        Assert.AreEqual(NegotiationStatus.Planned, _negotiation.Status);
        Assert.AreSame(_ambassador, _negotiation.Diplomat);
        Assert.AreSame(_deanOffice, _negotiation.DeanOffice);
        Assert.AreSame(_student, _negotiation.Student);
        Assert.AreSame(_debt, _negotiation.Debts[0]);
        Assert.AreEqual(0, _negotiation.UsedExcuses.Count);
        Assert.AreEqual(0, _negotiation.RoundsCount);
    }

    [TestMethod]
    public void Constructor_NullDiplomat_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentNullException>(
            () => new Negotiation(1, null!, _deanOffice, _student, new[] { _debt }));
    }

    [TestMethod]
    public void Constructor_NullDeanOffice_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentNullException>(
            () => new Negotiation(1, _ambassador, null!, _student, new[] { _debt }));
    }

    [TestMethod]
    public void Constructor_NullDebts_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentNullException>(
            () => new Negotiation(1, _ambassador, _deanOffice, _student, null!));
    }

    [TestMethod]
    public void Constructor_EmptyDebts_ThrowsArgumentException()
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentException>(
            () => new Negotiation(1, _ambassador, _deanOffice, _student, Array.Empty<AcademicDebt>()));
    }

    [TestMethod]
    public void Constructor_DebtOfAnotherStudent_ThrowsArgumentException()
    {
        // Arrange
        Student other = TestData.Student("Петренко");
        AcademicDebt foreignDebt = other.AddDebt("ООП", DebtType.Lab, TestData.Deadline);

        // Act & Assert
        Assert.ThrowsExactly<ArgumentException>(
            () => new Negotiation(1, _ambassador, _deanOffice, _student, new[] { foreignDebt }));
    }

    [TestMethod]
    public void Constructor_ClosedDebt_ThrowsArgumentException()
    {
        // Arrange
        _debt.Close(70);

        // Act & Assert – про закритий «хвіст» домовлятися нема про що
        Assert.ThrowsExactly<ArgumentException>(
            () => new Negotiation(1, _ambassador, _deanOffice, _student, new[] { _debt }));
    }

    [TestMethod]
    public void Constructor_StudentNotRegisteredInDeanOffice_ThrowsArgumentException()
    {
        // Arrange
        DeanOffice otherOffice = new("Факультет авіадвигунів", "Сувора Олена", 9);

        // Act & Assert
        Assert.ThrowsExactly<ArgumentException>(
            () => new Negotiation(1, _ambassador, otherOffice, _student, new[] { _debt }));
    }

    // ---------- Start / Cancel ----------

    [TestMethod]
    public void Start_Planned_SetsInProgressAndDebtsUnderNegotiation()
    {
        // Act
        _negotiation.Start();

        // Assert
        Assert.AreEqual(NegotiationStatus.InProgress, _negotiation.Status);
        Assert.AreEqual(DebtStatus.UnderNegotiation, _debt.Status);
    }

    [TestMethod]
    public void Start_Twice_ThrowsInvalidOperationException()
    {
        // Arrange
        _negotiation.Start();

        // Act & Assert
        Assert.ThrowsExactly<InvalidOperationException>(() => _negotiation.Start());
    }

    [TestMethod]
    public void Start_DeanOfficeOutOfPatience_ThrowsInvalidOperationException()
    {
        // Arrange
        _deanOffice.LosePatience(100);

        // Act & Assert
        Assert.ThrowsExactly<InvalidOperationException>(() => _negotiation.Start());
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Cancel_PlannedOrInProgress_SetsCancelled(bool started)
    {
        // Arrange
        if (started)
        {
            _negotiation.Start();
        }

        // Act
        _negotiation.Cancel();

        // Assert
        Assert.AreEqual(NegotiationStatus.Cancelled, _negotiation.Status);
    }

    [TestMethod]
    public void Cancel_Succeeded_ThrowsInvalidOperationException()
    {
        // Arrange
        Excuse excuse = _ambassador.InventExcuse("Ноутбук згорів", ExcuseType.TechnicalFailure, 70);
        _negotiation.Start();
        _negotiation.PresentExcuse(excuse);

        // Act & Assert
        Assert.ThrowsExactly<InvalidOperationException>(() => _negotiation.Cancel());
    }

    // ---------- PresentExcuse ----------

    [TestMethod]
    public void PresentExcuse_NotStarted_ThrowsInvalidOperationException()
    {
        // Arrange
        Excuse excuse = _ambassador.InventExcuse("Ноутбук згорів", ExcuseType.TechnicalFailure, 70);

        // Act & Assert
        Assert.ThrowsExactly<InvalidOperationException>(() => _negotiation.PresentExcuse(excuse));
    }

    [TestMethod]
    public void PresentExcuse_StrongExcuse_SucceedsAndExtendsDebts()
    {
        // Arrange – сила 125 > опір 80
        Excuse excuse = _ambassador.InventExcuse("Ноутбук згорів", ExcuseType.TechnicalFailure, 70);
        _negotiation.Start();

        // Act
        bool result = _negotiation.PresentExcuse(excuse);

        // Assert
        Assert.IsTrue(result);
        Assert.AreEqual(NegotiationStatus.Succeeded, _negotiation.Status);
        Assert.AreEqual(TestData.Deadline.AddDays(Negotiation.ExtensionDays), _debt.Deadline);
        Assert.AreEqual(DebtStatus.Extended, _debt.Status);
        Assert.AreEqual(1, _ambassador.SuccessfulNegotiations);
        Assert.AreEqual(1, _negotiation.RoundsCount);
        Assert.AreSame(excuse, _negotiation.UsedExcuses[0]);
    }

    [TestMethod]
    public void PresentExcuse_WeakDiplomat_FailsAndDeanOfficeLosesPatience()
    {
        // Arrange – стажер: 10 + 35 = 45 < 80
        ExcuseDiplomat intern = TestData.Intern();
        Negotiation negotiation = CreateFor(intern);
        Excuse excuse = intern.InventExcuse("Застряг у ліфті", ExcuseType.ForceMajeure, 70);
        negotiation.Start();

        // Act
        bool result = negotiation.PresentExcuse(excuse);

        // Assert
        Assert.IsFalse(result);
        Assert.AreEqual(NegotiationStatus.InProgress, negotiation.Status);
        Assert.AreEqual(90, _deanOffice.Patience);
        Assert.AreEqual(DebtStatus.UnderNegotiation, _debt.Status);
    }

    [TestMethod]
    public void PresentExcuse_MaxRoundsFailed_SetsFailed()
    {
        // Arrange
        ExcuseDiplomat intern = TestData.Intern();
        Negotiation negotiation = CreateFor(intern);
        Excuse e1 = intern.InventExcuse("Застряг у ліфті", ExcuseType.ForceMajeure, 70);
        Excuse e2 = intern.InventExcuse("Захворів кіт", ExcuseType.Illness, 50);
        Excuse e3 = intern.InventExcuse("Сайт не відкривався", ExcuseType.TechnicalFailure, 60);
        negotiation.Start();

        // Act
        negotiation.PresentExcuse(e1);
        negotiation.PresentExcuse(e2);
        negotiation.PresentExcuse(e3);

        // Assert
        Assert.AreEqual(NegotiationStatus.Failed, negotiation.Status);
        Assert.AreEqual(3, negotiation.RoundsCount);
        Assert.AreEqual(70, _deanOffice.Patience);
        Assert.AreEqual(0, intern.SuccessfulNegotiations);
    }

    [TestMethod]
    public void PresentExcuse_AfterFailedRound_ResistanceGrows()
    {
        // Arrange – Envoy: 45 + 72/2 = 81 > 80, але після невдачі опір 80 + 10/2 = 85
        ExcuseDiplomat envoy = TestData.Envoy();
        Negotiation negotiation = CreateFor(envoy);
        Excuse weak = envoy.InventExcuse("Переплутав аудиторію", ExcuseType.Bureaucracy, 20);
        Excuse good = envoy.InventExcuse("Довідка з поліклініки", ExcuseType.Illness, 72);
        negotiation.Start();
        negotiation.PresentExcuse(weak);

        // Act
        bool result = negotiation.PresentExcuse(good);

        // Assert – друга невдача: терпіння 80, опір 80 + 20 / 2 = 90
        Assert.IsFalse(result);
        Assert.AreEqual(80, _deanOffice.Patience);
        Assert.AreEqual(90, _deanOffice.ResistanceLevel);
    }

    [TestMethod]
    public void PresentExcuse_SameExcuseTwice_ThrowsInvalidOperationException()
    {
        // Arrange
        ExcuseDiplomat intern = TestData.Intern();
        Negotiation negotiation = CreateFor(intern);
        Excuse excuse = intern.InventExcuse("Застряг у ліфті", ExcuseType.ForceMajeure, 70);
        negotiation.Start();
        negotiation.PresentExcuse(excuse);

        // Act & Assert
        Assert.ThrowsExactly<InvalidOperationException>(() => negotiation.PresentExcuse(excuse));
    }

    [TestMethod]
    public void PresentExcuse_ForeignExcuse_ThrowsArgumentException()
    {
        // Arrange
        Excuse foreign = TestData.Intern().InventExcuse("Чужа відмазка", ExcuseType.Illness, 90);
        _negotiation.Start();

        // Act & Assert
        Assert.ThrowsExactly<ArgumentException>(() => _negotiation.PresentExcuse(foreign));
    }

    [TestMethod]
    public void PresentExcuse_Null_ThrowsArgumentNullException()
    {
        // Arrange
        _negotiation.Start();

        // Act & Assert
        Assert.ThrowsExactly<ArgumentNullException>(() => _negotiation.PresentExcuse(null!));
    }

    [TestMethod]
    public void PresentExcuse_AfterSuccess_ThrowsInvalidOperationException()
    {
        // Arrange
        Excuse e1 = _ambassador.InventExcuse("Ноутбук згорів", ExcuseType.TechnicalFailure, 70);
        Excuse e2 = _ambassador.InventExcuse("Похорон бабусі", ExcuseType.FamilyCircumstances, 90);
        _negotiation.Start();
        _negotiation.PresentExcuse(e1);

        // Act & Assert
        Assert.ThrowsExactly<InvalidOperationException>(() => _negotiation.PresentExcuse(e2));
    }

    // ---------- Інше ----------

    [TestMethod]
    public void GetTotalSeverity_LabAndExam_ReturnsFive()
    {
        // Arrange
        AcademicDebt exam = _student.AddDebt("Вища математика", DebtType.Exam, TestData.Deadline);
        Negotiation negotiation = new(3, _ambassador, _deanOffice, _student, new[] { _debt, exam });

        // Act & Assert
        Assert.AreEqual(5, negotiation.GetTotalSeverity());
    }

    [TestMethod]
    public void PrintToDisplay_ContainsIdParticipantsAndStatus()
    {
        // Act
        string text = _negotiation.PrintToDisplay();

        // Assert
        StringAssert.Contains(text, "#1");
        StringAssert.Contains(text, "Бендеренко Остап");
        StringAssert.Contains(text, "Колесниченко Андрій");
        StringAssert.Contains(text, "Planned");
    }

    // ---------- Стан «хвостів» після завершення ----------

    [TestMethod]
    public void PresentExcuse_MaxRoundsFailed_DebtsReturnToOpen()
    {
        // Arrange
        ExcuseDiplomat intern = TestData.Intern();
        Negotiation negotiation = CreateFor(intern);
        negotiation.Start();

        // Act
        negotiation.PresentExcuse(intern.InventExcuse("Застряг у ліфті", ExcuseType.ForceMajeure, 70));
        negotiation.PresentExcuse(intern.InventExcuse("Захворів кіт", ExcuseType.Illness, 50));
        negotiation.PresentExcuse(intern.InventExcuse("Сайт не відкривався", ExcuseType.TechnicalFailure, 60));

        // Assert – після провалу «хвіст» знову відкритий, його можна закрити або вести нові переговори
        Assert.AreEqual(DebtStatus.Open, _debt.Status);
    }

    [TestMethod]
    public void Cancel_InProgress_DebtsReturnToOpen()
    {
        // Arrange
        _negotiation.Start();

        // Act
        _negotiation.Cancel();

        // Assert
        Assert.AreEqual(DebtStatus.Open, _debt.Status);
    }

    [TestMethod]
    public void Cancel_PlannedWhileOtherInProgress_DoesNotReleaseOtherNegotiationDebts()
    {
        // Arrange
        Negotiation other = CreateFor(TestData.Envoy());
        other.Start();

        // Act
        _negotiation.Cancel();

        // Assert
        Assert.AreEqual(DebtStatus.UnderNegotiation, _debt.Status);
    }

    [TestMethod]
    public void Start_DebtAlreadyInOtherNegotiation_ThrowsInvalidOperationException()
    {
        // Arrange
        Negotiation other = CreateFor(TestData.Envoy());
        other.Start();

        // Act & Assert
        Assert.ThrowsExactly<InvalidOperationException>(() => _negotiation.Start());
    }

    [TestMethod]
    public void Constructor_DebtWithExhaustedExtensions_ThrowsArgumentException()
    {
        // Arrange
        _debt.Extend(7);
        _debt.Extend(7);

        // Act & Assert
        Assert.ThrowsExactly<ArgumentException>(
            () => new Negotiation(5, _ambassador, _deanOffice, _student, new[] { _debt }));
    }

    [TestMethod]
    public void Constructor_DuplicateDebts_ThrowsArgumentException()
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentException>(
            () => new Negotiation(5, _ambassador, _deanOffice, _student, new[] { _debt, _debt }));
    }

    [TestMethod]
    public void PresentExcuse_DeanOfficeRunsOutOfPatience_FailsEarly()
    {
        // Arrange – терпіння 10: перша ж невдача його вичерпує
        _deanOffice.LosePatience(90);
        ExcuseDiplomat intern = TestData.Intern();
        Negotiation negotiation = CreateFor(intern);
        negotiation.Start();

        // Act
        bool result = negotiation.PresentExcuse(intern.InventExcuse("Застряг у ліфті", ExcuseType.ForceMajeure, 70));

        // Assert
        Assert.IsFalse(result);
        Assert.AreEqual(1, negotiation.RoundsCount);
        Assert.AreEqual(NegotiationStatus.Failed, negotiation.Status);
        Assert.IsFalse(_deanOffice.IsOpenForNegotiation);
    }

    [TestMethod]
    public void PresentExcuse_Success_ExcuseLosesCredibility()
    {
        // Arrange
        Excuse excuse = _ambassador.InventExcuse("Ноутбук згорів", ExcuseType.TechnicalFailure, 70);
        _negotiation.Start();

        // Act
        _negotiation.PresentExcuse(excuse);

        // Assert
        Assert.AreEqual(55, excuse.Credibility);
        Assert.AreEqual(1, excuse.TimesUsed);
    }

    [TestMethod]
    [DataRow(false, true)]
    [DataRow(true, false)]
    public void IsActive_PlannedAndCancelled_ReturnsExpected(bool cancel, bool expected)
    {
        // Arrange
        if (cancel)
        {
            _negotiation.Cancel();
        }

        // Act & Assert
        Assert.AreEqual(expected, _negotiation.IsActive);
    }
}
