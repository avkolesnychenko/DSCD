using SessionDiplomacyApp.Delegates;
using SessionDiplomacyApp.Enums;
using SessionDiplomacyApp.Models;

namespace SessionDiplomacyApp.Tests;

[TestClass]
public class DelegateTests
{
    private ExcuseDiplomat _ambassador = null!;
    private Student _student = null!;
    private DeanOffice _deanOffice = null!;

    [TestInitialize]
    public void Setup()
    {
        _ambassador = TestData.Ambassador();
        _student = TestData.Student();
        _deanOffice = TestData.DeanOffice();
    }

    [TestMethod]
    public void FindExcuses_PredicateByCredibility_ReturnsMatching()
    {
        Excuse strong = _ambassador.InventExcuse("Ноутбук згорів", ExcuseType.TechnicalFailure, 80);
        _ambassador.InventExcuse("Проспав", ExcuseType.ForceMajeure, 30);
        Predicate<Excuse> credible = e => e.Credibility >= 50;

        List<Excuse> found = _ambassador.FindExcuses(credible);

        Assert.AreEqual(1, found.Count);
        Assert.AreSame(strong, found[0]);
    }

    [TestMethod]
    public void FindExcuses_PredicateByType_ReturnsMatching()
    {
        _ambassador.InventExcuse("Ноутбук згорів", ExcuseType.TechnicalFailure, 80);
        _ambassador.InventExcuse("Сайт не відкривався", ExcuseType.TechnicalFailure, 60);
        _ambassador.InventExcuse("Довідка", ExcuseType.Illness, 70);

        List<Excuse> found = _ambassador.FindExcuses(e => e.Type == ExcuseType.TechnicalFailure);

        Assert.AreEqual(2, found.Count);
        Assert.IsTrue(found.All(e => e.Type == ExcuseType.TechnicalFailure));
    }

    [TestMethod]
    public void FindExcuses_NoMatches_ReturnsEmptyList()
    {
        _ambassador.InventExcuse("Ноутбук згорів", ExcuseType.TechnicalFailure, 80);

        List<Excuse> found = _ambassador.FindExcuses(e => e.IsWornOut);

        Assert.AreEqual(0, found.Count);
    }

    [TestMethod]
    public void FindExcuses_Null_ThrowsArgumentNullException()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => _ambassador.FindExcuses(null!));
    }

    [TestMethod]
    public void FindExcuses_ResultIsCopy_DoesNotChangeArsenal()
    {
        _ambassador.InventExcuse("Ноутбук згорів", ExcuseType.TechnicalFailure, 80);

        List<Excuse> found = _ambassador.FindExcuses(e => true);
        found.Clear();

        Assert.AreEqual(1, _ambassador.Excuses.Count);
    }

    [TestMethod]
    public void GetBestExcuse_UsesPredicate_SkipsWornOut()
    {
        Excuse worn = _ambassador.InventExcuse("Ноутбук згорів", ExcuseType.TechnicalFailure, 100);
        Excuse fresh = _ambassador.InventExcuse("Довідка", ExcuseType.Illness, 30);
        for (int i = 0; i < Excuse.WornOutUses; i++)
        {
            worn.Use();
        }

        Assert.AreSame(fresh, _ambassador.GetBestExcuse());
    }

    [TestMethod]
    [DataRow(DebtType.Exam, 1)]
    [DataRow(DebtType.Lab, 2)]
    [DataRow(DebtType.Credit, 0)]
    public void FindDebts_FuncByType_ReturnsMatching(DebtType type, int expected)
    {
        _student.AddDebt("ООП", DebtType.Lab, TestData.Deadline);
        _student.AddDebt("Фізика", DebtType.Lab, TestData.Deadline.AddDays(1));
        _student.AddDebt("Матаналіз", DebtType.Exam, TestData.Deadline);
        Func<AcademicDebt, bool> byType = d => d.Type == type;

        List<AcademicDebt> found = _student.FindDebts(byType);

        Assert.AreEqual(expected, found.Count);
    }

    [TestMethod]
    public void FindDebts_ResultSortedByDeadline()
    {
        _student.AddDebt("Фізика", DebtType.Lab, TestData.Deadline.AddDays(5));
        _student.AddDebt("ООП", DebtType.Lab, TestData.Deadline);

        List<AcademicDebt> found = _student.FindDebts(d => d.Type == DebtType.Lab);

        Assert.AreEqual("ООП", found[0].Subject);
        Assert.AreEqual("Фізика", found[1].Subject);
    }

    [TestMethod]
    public void FindDebts_ByStatus_FindsClosed()
    {
        _student.AddDebt("ООП", DebtType.Lab, TestData.Deadline);
        _student.AddDebt("Фізика", DebtType.Lab, TestData.Deadline);
        _student.CloseDebt("ООП", 90);

        List<AcademicDebt> closed = _student.FindDebts(d => d.Status == DebtStatus.Closed);

        Assert.AreEqual(1, closed.Count);
        Assert.AreEqual("ООП", closed[0].Subject);
    }

    [TestMethod]
    public void FindDebts_Null_ThrowsArgumentNullException()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => _student.FindDebts(null!));
    }

    [TestMethod]
    public void FindStudents_Func_ReturnsMatchingRegistered()
    {
        Student debtor = TestData.Student("Петренко");
        debtor.AddDebt("ООП", DebtType.Lab, TestData.Deadline);
        _deanOffice.RegisterStudent(_student);
        _deanOffice.RegisterStudent(debtor);

        List<Student> found = _deanOffice.FindStudents(s => s.LastName.StartsWith("Пет"));

        Assert.AreEqual(1, found.Count);
        Assert.AreSame(debtor, found[0]);
    }

    [TestMethod]
    public void FindStudents_Null_ThrowsArgumentNullException()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => _deanOffice.FindStudents(null!));
    }

    [TestMethod]
    public void FindNegotiations_Predicate_ReturnsMatching()
    {
        CrisisDiplomacyDepartment department = new("Департамент");
        AcademicDebt debt = _student.AddDebt("ООП", DebtType.Lab, TestData.Deadline);
        _deanOffice.RegisterStudent(_student);
        department.HireDiplomat(_ambassador);
        department.AcceptClient(_student);
        Negotiation started = department.OpenNegotiation(_ambassador.Id, _deanOffice, _student, new[] { debt });
        department.OpenNegotiation(_ambassador.Id, _deanOffice, _student, new[] { debt });
        started.Start();

        List<Negotiation> found = department.FindNegotiations(n => n.Status == NegotiationStatus.InProgress);

        Assert.AreEqual(1, found.Count);
        Assert.AreSame(started, found[0]);
    }

    [TestMethod]
    public void FindNegotiations_Null_ThrowsArgumentNullException()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new CrisisDiplomacyDepartment("Департамент").FindNegotiations(null!));
    }

    [TestMethod]
    public void GetDiplomatRanking_Comparison_SortsByGivenRule()
    {
        CrisisDiplomacyDepartment department = new("Департамент");
        ExcuseDiplomat intern = TestData.Intern();
        ExcuseDiplomat envoy = TestData.Envoy();
        department.HireDiplomat(_ambassador);
        department.HireDiplomat(intern);
        department.HireDiplomat(envoy);
        Comparison<ExcuseDiplomat> byCharismaAscending = (x, y) => x.Charisma.CompareTo(y.Charisma);

        List<ExcuseDiplomat> ranking = department.GetDiplomatRanking(byCharismaAscending);

        Assert.AreSame(intern, ranking[0]);
        Assert.AreSame(envoy, ranking[1]);
        Assert.AreSame(_ambassador, ranking[2]);
    }

    [TestMethod]
    public void GetDiplomatRanking_Comparison_DoesNotChangeDepartmentOrder()
    {
        CrisisDiplomacyDepartment department = new("Департамент");
        ExcuseDiplomat intern = TestData.Intern();
        department.HireDiplomat(_ambassador);
        department.HireDiplomat(intern);

        department.GetDiplomatRanking((x, y) => x.Charisma.CompareTo(y.Charisma));

        Assert.AreSame(_ambassador, department.Diplomats[0]);
    }

    [TestMethod]
    public void GetDiplomatRanking_Null_ThrowsArgumentNullException()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new CrisisDiplomacyDepartment("Департамент").GetDiplomatRanking(null!));
    }

    [TestMethod]
    public void DebtStatusChangedHandler_CustomDelegate_CanBeInvokedDirectly()
    {
        AcademicDebt debt = _student.AddDebt("ООП", DebtType.Lab, TestData.Deadline);
        List<string> calls = new();
        DebtStatusChangedHandler handler = (d, oldStatus, newStatus) => calls.Add($"{d.Subject}:{oldStatus}->{newStatus}");

        handler(debt, DebtStatus.Open, DebtStatus.Extended);

        Assert.AreEqual(1, calls.Count);
        Assert.AreEqual("ООП:Open->Extended", calls[0]);
    }

    [TestMethod]
    public void DebtStatusChangedHandler_Multicast_CallsAllInOrder()
    {
        AcademicDebt debt = _student.AddDebt("ООП", DebtType.Lab, TestData.Deadline);
        List<int> calls = new();
        DebtStatusChangedHandler handler = (d, o, n) => calls.Add(1);
        handler += (d, o, n) => calls.Add(2);

        handler(debt, DebtStatus.Open, DebtStatus.Closed);

        CollectionAssert.AreEqual(new[] { 1, 2 }, calls);
    }
}
