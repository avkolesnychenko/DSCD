using SessionDiplomacyApp.Enums;
using SessionDiplomacyApp.Models;

namespace SessionDiplomacyApp.Tests;

[TestClass]
public class DeanOfficeTests
{
    private DeanOffice _deanOffice = null!;

    [TestInitialize]
    public void Setup()
    {
        _deanOffice = TestData.DeanOffice();
    }

    [TestMethod]
    public void Constructor_ValidData_SetsPropertiesAndFullPatience()
    {
        // Assert
        Assert.AreEqual("Факультет програмної інженерії", _deanOffice.Faculty);
        Assert.AreEqual("Строгий Петро", _deanOffice.DeanName);
        Assert.AreEqual(8, _deanOffice.Strictness);
        Assert.AreEqual(100, _deanOffice.Patience);
        Assert.IsTrue(_deanOffice.IsOpenForNegotiation);
        Assert.AreEqual(0, _deanOffice.RegisteredStudents.Count);
    }

    [TestMethod]
    public void SetFaculty_Empty_ThrowsArgumentException()
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentException>(() => _deanOffice.Faculty = " ");
    }

    [TestMethod]
    public void SetDeanName_Empty_ThrowsArgumentException()
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentException>(() => _deanOffice.DeanName = "");
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(11)]
    public void SetStrictness_OutOfRange_ThrowsArgumentOutOfRangeException(int strictness)
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => _deanOffice.Strictness = strictness);
    }

    [TestMethod]
    [DataRow(1, 0, 10)]
    [DataRow(8, 0, 80)]
    [DataRow(8, 30, 95)]
    [DataRow(10, 100, 150)]
    public void ResistanceLevel_DependsOnStrictnessAndPatience(int strictness, int patienceLost, int expected)
    {
        // Arrange
        DeanOffice office = TestData.DeanOffice(strictness);
        if (patienceLost > 0)
        {
            office.LosePatience(patienceLost);
        }

        // Act & Assert
        Assert.AreEqual(expected, office.ResistanceLevel);
    }

    [TestMethod]
    public void LosePatience_MoreThanLeft_StopsAtZeroAndCloses()
    {
        // Act
        _deanOffice.LosePatience(150);

        // Assert
        Assert.AreEqual(0, _deanOffice.Patience);
        Assert.IsFalse(_deanOffice.IsOpenForNegotiation);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-10)]
    public void LosePatience_NotPositive_ThrowsArgumentOutOfRangeException(int amount)
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => _deanOffice.LosePatience(amount));
    }

    [TestMethod]
    public void RestorePatience_AfterLoss_ResetsTo100()
    {
        // Arrange
        _deanOffice.LosePatience(60);

        // Act
        _deanOffice.RestorePatience();

        // Assert
        Assert.AreEqual(100, _deanOffice.Patience);
    }

    [TestMethod]
    public void RegisterStudent_New_AddsSameObject()
    {
        // Arrange
        Student student = TestData.Student();

        // Act
        bool result = _deanOffice.RegisterStudent(student);

        // Assert – агрегація: зберігається посилання на наявний об'єкт
        Assert.IsTrue(result);
        Assert.AreSame(student, _deanOffice.RegisteredStudents[0]);
    }

    [TestMethod]
    public void RegisterStudent_Twice_ReturnsFalse()
    {
        // Arrange
        Student student = TestData.Student();
        _deanOffice.RegisterStudent(student);

        // Act & Assert
        Assert.IsFalse(_deanOffice.RegisterStudent(student));
        Assert.AreEqual(1, _deanOffice.RegisteredStudents.Count);
    }

    [TestMethod]
    public void RegisterStudent_Null_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentNullException>(() => _deanOffice.RegisterStudent(null!));
    }

    [TestMethod]
    public void GetDebtors_ReturnsOnlyStudentsWithOpenDebts()
    {
        // Arrange
        Student debtor = TestData.Student("Боржник");
        Student excellent = TestData.Student("Відмінник");
        Student fixedOne = TestData.Student("Виправлений");
        debtor.AddDebt("ООП", DebtType.Lab, TestData.Deadline);
        fixedOne.AddDebt("Фізика", DebtType.Exam, TestData.Deadline);
        fixedOne.CloseDebt("Фізика", 64);
        _deanOffice.RegisterStudent(debtor);
        _deanOffice.RegisterStudent(excellent);
        _deanOffice.RegisterStudent(fixedOne);

        // Act
        List<Student> debtors = _deanOffice.GetDebtors();

        // Assert
        Assert.AreEqual(1, debtors.Count);
        Assert.AreSame(debtor, debtors[0]);
    }

    [TestMethod]
    public void PrintToDisplay_ContainsFacultyDeanAndStrictness()
    {
        // Act
        string text = _deanOffice.PrintToDisplay();

        // Assert
        StringAssert.Contains(text, "Факультет програмної інженерії");
        StringAssert.Contains(text, "Строгий Петро");
        StringAssert.Contains(text, "суворість 8");
        StringAssert.Contains(text, "опір 80");
    }

    [TestMethod]
    public void PrintToDisplay_OutOfPatience_ContainsWarning()
    {
        // Arrange
        _deanOffice.LosePatience(100);

        // Act & Assert
        StringAssert.Contains(_deanOffice.PrintToDisplay(), "ПЕРЕГОВОРІВ НЕ ВЕДЕ");
    }

    [TestMethod]
    public void IsRegistered_RegisteredAndOther_ReturnsExpected()
    {
        // Arrange
        Student registered = TestData.Student();
        Student other = TestData.Student("Петренко");
        _deanOffice.RegisterStudent(registered);

        // Act & Assert
        Assert.IsTrue(_deanOffice.IsRegistered(registered));
        Assert.IsFalse(_deanOffice.IsRegistered(other));
    }

    [TestMethod]
    public void RecoverPatience_AddsButNotAbove100()
    {
        // Arrange
        _deanOffice.LosePatience(30);

        // Act
        _deanOffice.RecoverPatience(20);
        int afterFirst = _deanOffice.Patience;
        _deanOffice.RecoverPatience(50);

        // Assert
        Assert.AreEqual(90, afterFirst);
        Assert.AreEqual(100, _deanOffice.Patience);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-5)]
    public void RecoverPatience_NotPositive_ThrowsArgumentOutOfRangeException(int amount)
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => _deanOffice.RecoverPatience(amount));
    }

    [TestMethod]
    public void UnregisterStudent_RegisteredAndUnknown_ReturnsExpected()
    {
        // Arrange
        Student student = TestData.Student();
        _deanOffice.RegisterStudent(student);

        // Act
        bool first = _deanOffice.UnregisterStudent(student);
        bool second = _deanOffice.UnregisterStudent(student);

        // Assert – агрегація: студент як об'єкт існує й далі
        Assert.IsTrue(first);
        Assert.IsFalse(second);
        Assert.AreEqual(0, _deanOffice.RegisteredStudents.Count);
        Assert.AreEqual("Колесниченко Андрій", student.GetFullName());
    }
}
