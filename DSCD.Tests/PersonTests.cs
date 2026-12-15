using SessionDiplomacyApp.Enums;
using SessionDiplomacyApp.Interfaces;
using SessionDiplomacyApp.Models;

namespace SessionDiplomacyApp.Tests;

/// <summary>Абстрактний клас Person, успадкування та поліморфізм.</summary>
[TestClass]
public class PersonTests
{
    private ExcuseDiplomat _ambassador = null!;
    private Student _student = null!;
    private DeanOffice _lenientOffice = null!;

    [TestInitialize]
    public void Setup()
    {
        _ambassador = TestData.Ambassador();
        _student = TestData.Student();
        _lenientOffice = TestData.DeanOffice(1);   // опір 10
    }

    // ---------- Абстрактний клас і ієрархія ----------

    [TestMethod]
    public void Person_IsAbstract_AndBaseOfDiplomatAndStudent()
    {
        // Assert
        Assert.IsTrue(typeof(Person).IsAbstract);
        Assert.IsTrue(typeof(Person).IsAssignableFrom(typeof(ExcuseDiplomat)));
        Assert.IsTrue(typeof(Person).IsAssignableFrom(typeof(Student)));
    }

    [TestMethod]
    public void Person_ImplementsSeveralInterfaces()
    {
        // Arrange
        Person person = _student;

        // Assert – множинна реалізація інтерфейсів
        Assert.IsInstanceOfType(person, typeof(IPerson));
        Assert.IsInstanceOfType(person, typeof(IConvincing));
        Assert.IsInstanceOfType(person, typeof(IPrintable));
        Assert.IsInstanceOfType(person, typeof(IComparable<Person>));
    }

    [TestMethod]
    public void Role_AbstractProperty_DependsOnRuntimeType()
    {
        // Arrange
        Person diplomat = _ambassador;
        Person student = _student;

        // Act & Assert
        Assert.AreEqual("Дипломат", diplomat.Role);
        Assert.AreEqual("Студент", student.Role);
    }

    [TestMethod]
    [DataRow(DiplomatRank.Intern, 0.25)]
    [DataRow(DiplomatRank.Attache, 0.5)]
    [DataRow(DiplomatRank.Envoy, 0.75)]
    [DataRow(DiplomatRank.Ambassador, 1.0)]
    public void CharismaFactor_Diplomat_IsRankMultiplierHalf(DiplomatRank rank, double expected)
    {
        // Arrange
        Person person = new ExcuseDiplomat(7, "Тест", "Тестенко", rank, 50);

        // Act & Assert
        Assert.AreEqual(expected, person.CharismaFactor, 1e-9);
    }

    [TestMethod]
    public void CharismaFactor_Student_IsQuarter()
    {
        // Arrange
        Person person = _student;

        // Act & Assert
        Assert.AreEqual(0.25, person.CharismaFactor, 1e-9);
    }

    [TestMethod]
    public void GetStatus_AbstractMethod_DependsOnRuntimeType()
    {
        // Arrange
        _student.AddDebt("ООП", DebtType.Lab, TestData.Deadline);
        List<Person> people = new() { _ambassador, _student };

        // Act
        string diplomatStatus = people[0].GetStatus();
        string studentStatus = people[1].GetStatus();

        // Assert
        StringAssert.Contains(diplomatStatus, "ранг Ambassador");
        StringAssert.Contains(studentStatus, "відкритих «хвостів»: 1");
    }

    // ---------- Перевизначення віртуальних методів ----------

    [TestMethod]
    public void PrintToDisplay_ThroughBaseVariable_CallsOverride()
    {
        // Arrange
        _student.AddDebt("ООП", DebtType.Lab, TestData.Deadline);
        Person diplomat = _ambassador;
        Person student = _student;

        // Act
        string diplomatText = diplomat.PrintToDisplay();
        string studentText = student.PrintToDisplay();

        // Assert – дипломат додає «#Id», студент — перелік «хвостів»
        Assert.IsTrue(diplomatText.StartsWith("#1 Дипломат"));
        StringAssert.Contains(studentText, "• ООП [Lab]");
    }

    [TestMethod]
    public void CalculatePersuasionPower_ForeignExcuse_DiplomatOverrideRejectsStudentAccepts()
    {
        // Arrange
        Excuse foreign = TestData.Intern().InventExcuse("Чужа відмазка", ExcuseType.Illness, 80);
        Person diplomat = _ambassador;
        Person student = _student;

        // Act & Assert – та сама віртуальна функція, різна поведінка
        Assert.ThrowsExactly<ArgumentException>(() => diplomat.CalculatePersuasionPower(foreign));
        Assert.AreEqual(45, student.CalculatePersuasionPower(foreign));   // 20 / 4 + 80 / 2
    }

    [TestMethod]
    public void CalculatePersuasionPower_SameExcuseCredibility_DiplomatStrongerThanStudent()
    {
        // Arrange
        _student.Charisma = 90;
        Excuse own = _ambassador.InventExcuse("Ноутбук згорів", ExcuseType.TechnicalFailure, 70);
        IConvincing[] convincers = { _ambassador, _student };

        // Act
        int[] powers = convincers.Select(c => c.CalculatePersuasionPower(own)).ToArray();

        // Assert – 90 × 1.0 + 35 = 125; ⌊90 / 4 + 35⌋ = 57
        Assert.AreEqual(125, powers[0]);
        Assert.AreEqual(57, powers[1]);
    }

    // ---------- Змінні типу інтерфейсу ----------

    [TestMethod]
    public void TryConvince_ThroughIConvincingList_EachUsesOwnFormula()
    {
        // Arrange – суворий деканат (опір 80): посол переконує, студент — ні
        DeanOffice strict = TestData.DeanOffice();
        Excuse diplomatExcuse = _ambassador.InventExcuse("Ноутбук згорів", ExcuseType.TechnicalFailure, 70);
        Excuse studentExcuse = _ambassador.InventExcuse("Довідка", ExcuseType.Illness, 70);
        List<(IConvincing Who, Excuse With)> attempts = new()
        {
            (_ambassador, diplomatExcuse),
            (_student, studentExcuse)
        };

        // Act
        List<bool> results = attempts.Select(a => a.Who.TryConvince(strict, a.With)).ToList();

        // Assert
        Assert.IsTrue(results[0]);
        Assert.IsFalse(results[1]);
    }

    [TestMethod]
    public void PrintToDisplay_ThroughIPrintable_EveryModelPrintsItself()
    {
        // Arrange
        CrisisDiplomacyDepartment department = new("Департамент");
        Excuse excuse = _ambassador.InventExcuse("Ноутбук згорів", ExcuseType.TechnicalFailure, 70);
        AcademicDebt debt = _student.AddDebt("ООП", DebtType.Lab, TestData.Deadline);
        _lenientOffice.RegisterStudent(_student);
        department.HireDiplomat(_ambassador);
        department.AcceptClient(_student);
        Negotiation negotiation = department.OpenNegotiation(_ambassador.Id, _lenientOffice, _student, new[] { debt });
        IPrintable[] printables = { department, _ambassador, excuse, _lenientOffice, _student, debt, negotiation };

        // Act
        List<string> lines = printables.Select(p => p.PrintToDisplay()).ToList();

        // Assert
        Assert.AreEqual(7, lines.Count);
        Assert.IsTrue(lines.All(l => !string.IsNullOrWhiteSpace(l)));
        Assert.AreEqual(7, lines.Distinct().Count());
    }

    [TestMethod]
    public void GetFullName_ThroughIPerson_SameFormatForAll()
    {
        // Arrange
        IPerson[] people = { _ambassador, _student };

        // Act & Assert
        Assert.AreEqual("Бендеренко Остап", people[0].GetFullName());
        Assert.AreEqual("Колесниченко Андрій", people[1].GetFullName());
    }

    // ---------- IComparable<Person> ----------

    [TestMethod]
    public void Sort_MixedPeople_AlphabeticalByLastNameThenFirstName()
    {
        // Arrange
        Student anna = new("Анна", "Колесниченко", "621п", 2);
        List<Person> people = new() { _student, _ambassador, anna };

        // Act
        people.Sort();

        // Assert – Бендеренко, Колесниченко Андрій, Колесниченко Анна
        Assert.AreSame(_ambassador, people[0]);
        Assert.AreSame(_student, people[1]);
        Assert.AreSame(anna, people[2]);
    }

    [TestMethod]
    public void CompareTo_Null_ReturnsPositive()
    {
        // Act & Assert
        Assert.IsTrue(_student.CompareTo(null) > 0);
    }

    [TestMethod]
    public void ToString_EqualsPrintToDisplay()
    {
        // Act & Assert
        Assert.AreEqual(_ambassador.PrintToDisplay(), _ambassador.ToString());
    }
}
