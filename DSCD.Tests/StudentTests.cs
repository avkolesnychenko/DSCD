using SessionDiplomacyApp.Enums;
using SessionDiplomacyApp.Interfaces;
using SessionDiplomacyApp.Models;

namespace SessionDiplomacyApp.Tests;

[TestClass]
public class StudentTests
{
    private Student _student = null!;

    [TestInitialize]
    public void Setup()
    {
        _student = TestData.Student();
    }

    [TestMethod]
    public void Constructor_ValidData_SetsPropertiesAndDefaultCharisma()
    {
        // Assert
        Assert.AreEqual("Андрій", _student.FirstName);
        Assert.AreEqual("Колесниченко", _student.LastName);
        Assert.AreEqual("621п", _student.Group);
        Assert.AreEqual(2, _student.Course);
        Assert.AreEqual(20, _student.Charisma);
        Assert.AreEqual(0, _student.Debts.Count);
    }

    [TestMethod]
    [DataRow("  Анна  ", "Анна")]
    [DataRow("Анна-Марія", "Анна-Марія")]
    [DataRow("Мар'яна", "Мар'яна")]
    public void SetFirstName_Valid_IsTrimmedAndSaved(string value, string expected)
    {
        // Act
        _student.FirstName = value;

        // Assert
        Assert.AreEqual(expected, _student.FirstName);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("Андрій2")]
    [DataRow("@@@")]
    public void SetLastName_Invalid_ThrowsArgumentException(string value)
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentException>(() => _student.LastName = value);
    }

    [TestMethod]
    [DataRow("621П", "621п")]
    [DataRow("621", "621")]
    public void SetGroup_Valid_NormalizedToLower(string value, string expected)
    {
        // Act
        _student.Group = value;

        // Assert
        Assert.AreEqual(expected, _student.Group);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("62п")]
    [DataRow("6211")]
    [DataRow("621пп")]
    [DataRow("621-п")]
    public void SetGroup_Invalid_ThrowsArgumentException(string value)
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentException>(() => _student.Group = value);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(7)]
    public void SetCourse_OutOfRange_ThrowsArgumentOutOfRangeException(int course)
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => _student.Course = course);
    }

    [TestMethod]
    [DataRow(-1)]
    [DataRow(101)]
    public void SetCharisma_OutOfRange_ThrowsArgumentOutOfRangeException(int charisma)
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => _student.Charisma = charisma);
    }

    [TestMethod]
    public void AddDebt_Valid_CreatesDebtOwnedByStudent()
    {
        // Act
        AcademicDebt debt = _student.AddDebt("ООП", DebtType.Lab, TestData.Deadline);

        // Assert – композиція: «хвіст» створено всередині студента
        Assert.AreEqual(1, _student.Debts.Count);
        Assert.AreSame(debt, _student.Debts[0]);
        Assert.AreEqual(DebtStatus.Open, debt.Status);
    }

    [TestMethod]
    public void AddDebt_SameSubjectAndTypeOpen_ThrowsInvalidOperationException()
    {
        // Arrange
        _student.AddDebt("ООП", DebtType.Lab, TestData.Deadline);

        // Act & Assert
        Assert.ThrowsExactly<InvalidOperationException>(() => _student.AddDebt("ооп", DebtType.Lab, TestData.Deadline));
    }

    [TestMethod]
    public void AddDebt_SameSubjectOtherType_IsAllowed()
    {
        // Arrange
        _student.AddDebt("ООП", DebtType.Lab, TestData.Deadline);

        // Act
        _student.AddDebt("ООП", DebtType.Exam, TestData.Deadline);

        // Assert
        Assert.AreEqual(2, _student.Debts.Count);
    }

    [TestMethod]
    public void AddDebt_SameSubjectAfterClosing_IsAllowed()
    {
        // Arrange
        _student.AddDebt("ООП", DebtType.Lab, TestData.Deadline);
        _student.CloseDebt("ООП", 75);

        // Act
        _student.AddDebt("ООП", DebtType.Lab, TestData.Deadline.AddMonths(6));

        // Assert
        Assert.AreEqual(2, _student.Debts.Count);
        Assert.AreEqual(1, _student.OpenDebtsCount);
    }

    [TestMethod]
    public void AddDebt_TwoStudents_HaveDifferentDebtObjects()
    {
        // Arrange
        Student other = TestData.Student("Петренко");

        // Act
        AcademicDebt mine = _student.AddDebt("ООП", DebtType.Lab, TestData.Deadline);
        AcademicDebt theirs = other.AddDebt("ООП", DebtType.Lab, TestData.Deadline);

        // Assert
        Assert.AreNotSame(mine, theirs);
    }

    [TestMethod]
    public void Debts_ReadOnly_CannotBeCastToList()
    {
        // Assert
        Assert.IsNotInstanceOfType(_student.Debts, typeof(List<AcademicDebt>));
    }

    [TestMethod]
    public void CloseDebt_Existing_ReturnsTrueAndCloses()
    {
        // Arrange
        AcademicDebt debt = _student.AddDebt("ООП", DebtType.Lab, TestData.Deadline);

        // Act
        bool result = _student.CloseDebt("ООП", 82);

        // Assert
        Assert.IsTrue(result);
        Assert.AreEqual(DebtStatus.Closed, debt.Status);
    }

    [TestMethod]
    public void CloseDebt_Unknown_ReturnsFalse()
    {
        // Act & Assert
        Assert.IsFalse(_student.CloseDebt("Фізкультура", 90));
    }

    [TestMethod]
    [DataRow(2, false)]
    [DataRow(3, true)]
    public void IsAtRiskOfExpulsion_ByOpenDebts_ReturnsExpected(int debts, bool expected)
    {
        // Arrange
        for (int i = 0; i < debts; i++)
        {
            _student.AddDebt($"Дисципліна {i + 1}", DebtType.Exam, TestData.Deadline);
        }

        // Act & Assert
        Assert.AreEqual(expected, _student.IsAtRiskOfExpulsion);
    }

    [TestMethod]
    public void GetOpenDebts_SkipsClosed()
    {
        // Arrange
        _student.AddDebt("ООП", DebtType.Lab, TestData.Deadline);
        _student.AddDebt("Фізика", DebtType.Exam, TestData.Deadline);
        _student.CloseDebt("ООП", 70);

        // Act
        List<AcademicDebt> open = _student.GetOpenDebts();

        // Assert
        Assert.AreEqual(1, open.Count);
        Assert.AreEqual("Фізика", open[0].Subject);
    }

    [TestMethod]
    public void GetFullName_ThroughIPerson_ReturnsLastNameThenFirstName()
    {
        // Arrange
        IPerson person = _student;

        // Act & Assert
        Assert.AreEqual("Колесниченко Андрій", person.GetFullName());
    }

    [TestMethod]
    [DataRow(20, 70, 40)]
    [DataRow(0, 1, 0)]
    [DataRow(100, 100, 75)]
    public void CalculatePersuasionPower_Formula_ReturnsExpected(int charisma, int credibility, int expected)
    {
        // Arrange
        _student.Charisma = charisma;
        Excuse excuse = new("Сам все вивчив, але забув", ExcuseType.Illness, credibility);

        // Act & Assert
        Assert.AreEqual(expected, _student.CalculatePersuasionPower(excuse));
    }

    [TestMethod]
    public void TryConvince_ThroughIConvincing_WeakStudentFails()
    {
        // Arrange – сила 20/4 + 70/2 = 40 < опір 80
        IConvincing convincing = _student;
        Excuse excuse = new("Сам все вивчив, але забув", ExcuseType.Illness, 70);

        // Act
        bool result = convincing.TryConvince(TestData.DeanOffice(), excuse);

        // Assert
        Assert.IsFalse(result);
        Assert.AreEqual(1, excuse.TimesUsed);
    }

    [TestMethod]
    public void TryConvince_LenientDeanOffice_Succeeds()
    {
        // Arrange – суворість 1: опір 10; сила 40
        Excuse excuse = new("Сам все вивчив, але забув", ExcuseType.Illness, 70);

        // Act & Assert
        Assert.IsTrue(_student.TryConvince(TestData.DeanOffice(1), excuse));
    }

    [TestMethod]
    public void TryConvince_NullDeanOffice_ThrowsArgumentNullException()
    {
        // Arrange
        Excuse excuse = new("Сам все вивчив, але забув", ExcuseType.Illness, 70);

        // Act & Assert
        Assert.ThrowsExactly<ArgumentNullException>(() => _student.TryConvince(null!, excuse));
    }

    [TestMethod]
    public void PrintToDisplay_ContainsNameGroupAndDebts()
    {
        // Arrange
        _student.AddDebt("ООП", DebtType.Lab, TestData.Deadline);

        // Act
        string text = _student.PrintToDisplay();

        // Assert
        StringAssert.Contains(text, "Студент Колесниченко Андрій");
        StringAssert.Contains(text, "група 621п");
        StringAssert.Contains(text, "відкритих «хвостів»: 1");
        StringAssert.Contains(text, "ООП [Lab]");
    }

    [TestMethod]
    public void Constructor_WithCharisma_SetsCharisma()
    {
        // Act
        Student student = new("Ігор", "Балакучий", "621п", 2, 55);

        // Assert
        Assert.AreEqual(55, student.Charisma);
    }

    [TestMethod]
    public void GetOpenDebts_SortedByNearestDeadline()
    {
        // Arrange
        _student.AddDebt("Фізика", DebtType.Exam, TestData.Deadline.AddDays(5));
        _student.AddDebt("ООП", DebtType.Lab, TestData.Deadline);

        // Act
        List<AcademicDebt> open = _student.GetOpenDebts();

        // Assert
        Assert.AreEqual("ООП", open[0].Subject);
        Assert.AreEqual("Фізика", open[1].Subject);
    }

    [TestMethod]
    public void CloseDebt_UnderNegotiation_ThrowsInvalidOperationException()
    {
        // Arrange
        AcademicDebt debt = _student.AddDebt("ООП", DebtType.Lab, TestData.Deadline);
        debt.MarkUnderNegotiation();

        // Act & Assert
        Assert.ThrowsExactly<InvalidOperationException>(() => _student.CloseDebt("ООП", 75));
    }

    [TestMethod]
    public void OwnsDebt_OwnAndForeign_ReturnsExpected()
    {
        // Arrange
        AcademicDebt mine = _student.AddDebt("ООП", DebtType.Lab, TestData.Deadline);
        AcademicDebt theirs = TestData.Student("Петренко").AddDebt("ООП", DebtType.Lab, TestData.Deadline);

        // Act & Assert
        Assert.IsTrue(_student.OwnsDebt(mine));
        Assert.IsFalse(_student.OwnsDebt(theirs));
    }

    [TestMethod]
    public void PrintToDisplay_AtRisk_ContainsWarning()
    {
        // Arrange
        for (int i = 0; i < Student.ExpulsionRiskDebts; i++)
        {
            _student.AddDebt($"Дисципліна {i + 1}", DebtType.Exam, TestData.Deadline);
        }

        // Act & Assert
        StringAssert.Contains(_student.PrintToDisplay(), "ПІД ЗАГРОЗОЮ ВІДРАХУВАННЯ");
    }
}
