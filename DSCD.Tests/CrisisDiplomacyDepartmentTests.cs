using SessionDiplomacyApp.Enums;
using SessionDiplomacyApp.Models;

namespace SessionDiplomacyApp.Tests;

[TestClass]
public class CrisisDiplomacyDepartmentTests
{
    private CrisisDiplomacyDepartment _department = null!;
    private DeanOffice _deanOffice = null!;
    private Student _student = null!;
    private AcademicDebt _debt = null!;

    [TestInitialize]
    public void Setup()
    {
        _department = new CrisisDiplomacyDepartment("Департамент сесійної кризової дипломатії");
        _deanOffice = TestData.DeanOffice();
        _student = TestData.Student();
        _deanOffice.RegisterStudent(_student);
        _debt = _student.AddDebt("ООП", DebtType.Lab, TestData.Deadline);
    }

    private Negotiation OpenWith(ExcuseDiplomat diplomat)
    {
        _department.HireDiplomat(diplomat);
        _department.AcceptClient(_student);
        return _department.OpenNegotiation(diplomat.Id, _deanOffice, _student, new[] { _debt });
    }

    // ---------- Конструктор ----------

    [TestMethod]
    public void Constructor_ValidName_SetsNameAndEmptyCollections()
    {
        // Assert
        Assert.AreEqual("Департамент сесійної кризової дипломатії", _department.Name);
        Assert.AreEqual(0, _department.Diplomats.Count);
        Assert.AreEqual(0, _department.Clients.Count);
        Assert.AreEqual(0, _department.Negotiations.Count);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void SetName_Empty_ThrowsArgumentException(string name)
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentException>(() => _department.Name = name);
    }

    // ---------- Дипломати (агрегація) ----------

    [TestMethod]
    public void HireDiplomat_New_AddsSameObject()
    {
        // Arrange
        ExcuseDiplomat diplomat = TestData.Ambassador();

        // Act
        bool result = _department.HireDiplomat(diplomat);

        // Assert
        Assert.IsTrue(result);
        Assert.AreSame(diplomat, _department.Diplomats[0]);
    }

    [TestMethod]
    public void HireDiplomat_DuplicateId_ReturnsFalse()
    {
        // Arrange
        _department.HireDiplomat(TestData.Ambassador(5));

        // Act & Assert
        Assert.IsFalse(_department.HireDiplomat(TestData.Intern(5)));
        Assert.AreEqual(1, _department.Diplomats.Count);
    }

    [TestMethod]
    public void HireDiplomat_Null_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentNullException>(() => _department.HireDiplomat(null!));
    }

    [TestMethod]
    public void HireDiplomat_SameDiplomatInTwoDepartments_IsAllowed()
    {
        // Arrange
        ExcuseDiplomat diplomat = TestData.Ambassador();
        CrisisDiplomacyDepartment branch = new("Філія на заочному");

        // Act – агрегація: частина може належати кільком «цілим» (сумісництво)
        _department.HireDiplomat(diplomat);
        branch.HireDiplomat(diplomat);

        // Assert
        Assert.AreSame(_department.Diplomats[0], branch.Diplomats[0]);
    }

    [TestMethod]
    public void FireDiplomat_Existing_RemovesAndObjectStillUsable()
    {
        // Arrange
        ExcuseDiplomat diplomat = TestData.Ambassador();
        _department.HireDiplomat(diplomat);

        // Act
        bool result = _department.FireDiplomat(diplomat.Id);

        // Assert
        Assert.IsTrue(result);
        Assert.AreEqual(0, _department.Diplomats.Count);
        Assert.AreEqual("Бендеренко Остап", diplomat.GetFullName());
    }

    [TestMethod]
    public void FireDiplomat_Unknown_ReturnsFalse()
    {
        // Act & Assert
        Assert.IsFalse(_department.FireDiplomat(404));
    }

    [TestMethod]
    public void FireDiplomat_WithUnfinishedNegotiation_ThrowsInvalidOperationException()
    {
        // Arrange
        ExcuseDiplomat diplomat = TestData.Ambassador();
        OpenWith(diplomat).Start();

        // Act & Assert
        Assert.ThrowsExactly<InvalidOperationException>(() => _department.FireDiplomat(diplomat.Id));
    }

    // ---------- Клієнти (агрегація) ----------

    [TestMethod]
    public void AcceptClient_NewAndDuplicate_ReturnsExpected()
    {
        // Act
        bool first = _department.AcceptClient(_student);
        bool second = _department.AcceptClient(_student);

        // Assert
        Assert.IsTrue(first);
        Assert.IsFalse(second);
        Assert.AreSame(_student, _department.Clients[0]);
    }

    [TestMethod]
    public void AcceptClient_Null_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentNullException>(() => _department.AcceptClient(null!));
    }

    // ---------- Переговори (композиція) ----------

    [TestMethod]
    public void OpenNegotiation_Valid_CreatesPlannedNegotiationWithSequentialId()
    {
        // Arrange
        ExcuseDiplomat diplomat = TestData.Ambassador();

        // Act
        Negotiation first = OpenWith(diplomat);
        Negotiation second = _department.OpenNegotiation(diplomat.Id, _deanOffice, _student, new[] { _debt });

        // Assert
        Assert.AreEqual(1, first.Id);
        Assert.AreEqual(2, second.Id);
        Assert.AreEqual(NegotiationStatus.Planned, first.Status);
        Assert.AreSame(diplomat, first.Diplomat);
        Assert.AreEqual(2, _department.Negotiations.Count);
        Assert.AreSame(first, _department.Negotiations[0]);
    }

    [TestMethod]
    public void OpenNegotiation_DiplomatNotHired_ThrowsArgumentException()
    {
        // Arrange
        _department.AcceptClient(_student);

        // Act & Assert
        Assert.ThrowsExactly<ArgumentException>(
            () => _department.OpenNegotiation(99, _deanOffice, _student, new[] { _debt }));
    }

    [TestMethod]
    public void OpenNegotiation_StudentNotClient_ThrowsArgumentException()
    {
        // Arrange
        _department.HireDiplomat(TestData.Ambassador());

        // Act & Assert
        Assert.ThrowsExactly<ArgumentException>(
            () => _department.OpenNegotiation(1, _deanOffice, _student, new[] { _debt }));
    }

    [TestMethod]
    public void OpenNegotiation_NullDeanOffice_ThrowsArgumentNullException()
    {
        // Arrange
        _department.HireDiplomat(TestData.Ambassador());
        _department.AcceptClient(_student);

        // Act & Assert
        Assert.ThrowsExactly<ArgumentNullException>(
            () => _department.OpenNegotiation(1, null!, _student, new[] { _debt }));
    }

    [TestMethod]
    [DataRow(1, true)]
    [DataRow(2, false)]
    public void FindNegotiation_ById_ReturnsExpected(int id, bool found)
    {
        // Arrange
        Negotiation negotiation = OpenWith(TestData.Ambassador());

        // Act
        Negotiation? result = _department.FindNegotiation(id);

        // Assert
        if (found)
        {
            Assert.AreSame(negotiation, result);
        }
        else
        {
            Assert.IsNull(result);
        }
    }

    [TestMethod]
    public void GetNegotiationsByStatus_FiltersByStatus()
    {
        // Arrange
        ExcuseDiplomat diplomat = TestData.Ambassador();
        Negotiation started = OpenWith(diplomat);
        _department.OpenNegotiation(diplomat.Id, _deanOffice, _student, new[] { _debt });
        started.Start();

        // Act
        List<Negotiation> inProgress = _department.GetNegotiationsByStatus(NegotiationStatus.InProgress);
        List<Negotiation> planned = _department.GetNegotiationsByStatus(NegotiationStatus.Planned);

        // Assert
        Assert.AreEqual(1, inProgress.Count);
        Assert.AreSame(started, inProgress[0]);
        Assert.AreEqual(1, planned.Count);
    }

    [TestMethod]
    public void GetSuccessRate_NoFinished_ReturnsZero()
    {
        // Arrange
        OpenWith(TestData.Ambassador());

        // Act & Assert
        Assert.AreEqual(0.0, _department.GetSuccessRate(), 1e-9);
    }

    [TestMethod]
    public void GetSuccessRate_OneSucceededOneFailed_Returns50()
    {
        // Arrange – успіх посла
        ExcuseDiplomat ambassador = TestData.Ambassador();
        Negotiation ok = OpenWith(ambassador);
        ok.Start();
        ok.PresentExcuse(ambassador.InventExcuse("Ноутбук згорів", ExcuseType.TechnicalFailure, 70));

        // Arrange – провал стажера (3 невдалі раунди) на новому «хвості»
        ExcuseDiplomat intern = TestData.Intern();
        _department.HireDiplomat(intern);
        AcademicDebt exam = _student.AddDebt("Фізика", DebtType.Exam, TestData.Deadline);
        Negotiation bad = _department.OpenNegotiation(intern.Id, _deanOffice, _student, new[] { exam });
        bad.Start();
        bad.PresentExcuse(intern.InventExcuse("Застряг у ліфті", ExcuseType.ForceMajeure, 70));
        bad.PresentExcuse(intern.InventExcuse("Захворів кіт", ExcuseType.Illness, 50));
        bad.PresentExcuse(intern.InventExcuse("Сайт не відкривався", ExcuseType.TechnicalFailure, 60));

        // Arrange – незавершені переговори не враховуються
        _department.OpenNegotiation(ambassador.Id, _deanOffice, _student, new[] { exam });

        // Act & Assert
        Assert.AreEqual(50.0, _department.GetSuccessRate(), 1e-9);
    }

    [TestMethod]
    public void FindBestDiplomat_Empty_ReturnsNull()
    {
        // Act & Assert
        Assert.IsNull(_department.FindBestDiplomat());
    }

    [TestMethod]
    public void FindBestDiplomat_MostSuccesses_IsReturned()
    {
        // Arrange
        ExcuseDiplomat ambassador = TestData.Ambassador();
        ExcuseDiplomat intern = TestData.Intern();
        intern.RegisterSuccess();
        _department.HireDiplomat(ambassador);
        _department.HireDiplomat(intern);

        // Act & Assert – успіхи важливіші за харизму
        Assert.AreSame(intern, _department.FindBestDiplomat());
    }

    [TestMethod]
    public void FindBestDiplomat_EqualSuccesses_HigherCharismaWins()
    {
        // Arrange
        ExcuseDiplomat ambassador = TestData.Ambassador();   // харизма 90
        ExcuseDiplomat envoy = TestData.Envoy();             // харизма 60
        _department.HireDiplomat(envoy);
        _department.HireDiplomat(ambassador);

        // Act & Assert
        Assert.AreSame(ambassador, _department.FindBestDiplomat());
    }

    [TestMethod]
    public void PrintToDisplay_ContainsNameAndCounts()
    {
        // Arrange
        OpenWith(TestData.Ambassador());

        // Act
        string text = _department.PrintToDisplay();

        // Assert
        StringAssert.Contains(text, "Департамент сесійної кризової дипломатії");
        StringAssert.Contains(text, "дипломатів: 1");
        StringAssert.Contains(text, "клієнтів: 1");
        StringAssert.Contains(text, "переговорів: 1");
    }

    // ---------- IEnumerable<Negotiation> ----------

    [TestMethod]
    public void Foreach_OverDepartment_EnumeratesNegotiationsInOrder()
    {
        // Arrange
        ExcuseDiplomat diplomat = TestData.Ambassador();
        Negotiation first = OpenWith(diplomat);
        Negotiation second = _department.OpenNegotiation(diplomat.Id, _deanOffice, _student, new[] { _debt });
        List<Negotiation> visited = new();

        // Act
        foreach (Negotiation negotiation in _department)
        {
            visited.Add(negotiation);
        }

        // Assert
        Assert.AreEqual(2, visited.Count);
        Assert.AreSame(first, visited[0]);
        Assert.AreSame(second, visited[1]);
    }

    [TestMethod]
    public void Linq_OverDepartment_WorksAsCollection()
    {
        // Arrange
        OpenWith(TestData.Ambassador()).Start();

        // Act – LINQ доступний, бо департамент реалізує IEnumerable<Negotiation>
        int inProgress = _department.Count(n => n.Status == NegotiationStatus.InProgress);

        // Assert
        Assert.AreEqual(1, inProgress);
    }

    [TestMethod]
    public void OpenNegotiation_InvalidDebts_DoesNotConsumeId()
    {
        // Arrange
        ExcuseDiplomat diplomat = TestData.Ambassador();
        _department.HireDiplomat(diplomat);
        _department.AcceptClient(_student);

        // Act
        Assert.ThrowsExactly<ArgumentException>(
            () => _department.OpenNegotiation(diplomat.Id, _deanOffice, _student, Array.Empty<AcademicDebt>()));
        Negotiation negotiation = _department.OpenNegotiation(diplomat.Id, _deanOffice, _student, new[] { _debt });

        // Assert
        Assert.AreEqual(1, negotiation.Id);
        Assert.AreEqual(1, _department.Negotiations.Count);
    }

    [TestMethod]
    public void FireDiplomat_AfterFinishedNegotiation_IsAllowed()
    {
        // Arrange
        ExcuseDiplomat diplomat = TestData.Ambassador();
        Negotiation negotiation = OpenWith(diplomat);
        negotiation.Start();
        negotiation.PresentExcuse(diplomat.InventExcuse("Ноутбук згорів", ExcuseType.TechnicalFailure, 70));

        // Act & Assert
        Assert.IsTrue(_department.FireDiplomat(diplomat.Id));
    }

    [TestMethod]
    public void GetDiplomatRanking_OrdersFromBest()
    {
        // Arrange
        ExcuseDiplomat ambassador = TestData.Ambassador();
        ExcuseDiplomat intern = TestData.Intern();
        ExcuseDiplomat envoy = TestData.Envoy();
        intern.RegisterSuccess();
        _department.HireDiplomat(ambassador);
        _department.HireDiplomat(intern);
        _department.HireDiplomat(envoy);

        // Act
        List<ExcuseDiplomat> ranking = _department.GetDiplomatRanking();

        // Assert
        Assert.AreSame(intern, ranking[0]);
        Assert.AreSame(ambassador, ranking[1]);
        Assert.AreSame(envoy, ranking[2]);
    }

    [TestMethod]
    public void ReleaseClient_Existing_RemovesClient()
    {
        // Arrange
        _department.AcceptClient(_student);

        // Act
        bool result = _department.ReleaseClient(_student);

        // Assert
        Assert.IsTrue(result);
        Assert.AreEqual(0, _department.Clients.Count);
        Assert.IsFalse(_department.ReleaseClient(_student));
    }

    [TestMethod]
    public void ReleaseClient_WithActiveNegotiation_ThrowsInvalidOperationException()
    {
        // Arrange
        OpenWith(TestData.Ambassador()).Start();

        // Act & Assert
        Assert.ThrowsExactly<InvalidOperationException>(() => _department.ReleaseClient(_student));
    }
}
