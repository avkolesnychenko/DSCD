using SessionDiplomacyApp.Enums;
using SessionDiplomacyApp.Models;

namespace SessionDiplomacyApp.Tests;

[TestClass]
public class AcademicDebtTests
{
    private AcademicDebt _debt = null!;

    [TestInitialize]
    public void Setup()
    {
        _debt = new AcademicDebt("ООП", DebtType.Lab, TestData.Deadline);
    }

    [TestMethod]
    public void Constructor_ValidData_SetsOpenStatus()
    {
        // Assert
        Assert.AreEqual("ООП", _debt.Subject);
        Assert.AreEqual(DebtType.Lab, _debt.Type);
        Assert.AreEqual(TestData.Deadline, _debt.Deadline);
        Assert.AreEqual(DebtStatus.Open, _debt.Status);
        Assert.AreEqual(0, _debt.ExtensionsCount);
        Assert.IsNull(_debt.Score);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("  ")]
    public void Constructor_EmptySubject_ThrowsArgumentException(string subject)
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentException>(() => new AcademicDebt(subject, DebtType.Lab, TestData.Deadline));
    }

    [TestMethod]
    public void MarkUnderNegotiation_Open_ChangesStatus()
    {
        // Act
        _debt.MarkUnderNegotiation();

        // Assert
        Assert.AreEqual(DebtStatus.UnderNegotiation, _debt.Status);
    }

    [TestMethod]
    public void MarkUnderNegotiation_Closed_ThrowsInvalidOperationException()
    {
        // Arrange
        _debt.Close(75);

        // Act & Assert
        Assert.ThrowsExactly<InvalidOperationException>(() => _debt.MarkUnderNegotiation());
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(14)]
    [DataRow(30)]
    public void Extend_ValidDays_ShiftsDeadlineAndSetsExtended(int days)
    {
        // Act
        _debt.Extend(days);

        // Assert
        Assert.AreEqual(TestData.Deadline.AddDays(days), _debt.Deadline);
        Assert.AreEqual(DebtStatus.Extended, _debt.Status);
        Assert.AreEqual(1, _debt.ExtensionsCount);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    [DataRow(31)]
    public void Extend_DaysOutOfRange_ThrowsArgumentOutOfRangeException(int days)
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => _debt.Extend(days));
    }

    [TestMethod]
    public void Extend_ThirdTime_ThrowsInvalidOperationException()
    {
        // Arrange
        _debt.Extend(7);
        _debt.Extend(7);

        // Act & Assert – деканат не продовжує більше двох разів
        Assert.ThrowsExactly<InvalidOperationException>(() => _debt.Extend(7));
    }

    [TestMethod]
    public void Extend_ClosedDebt_ThrowsInvalidOperationException()
    {
        // Arrange
        _debt.Close(90);

        // Act & Assert
        Assert.ThrowsExactly<InvalidOperationException>(() => _debt.Extend(7));
    }

    [TestMethod]
    [DataRow(60)]
    [DataRow(100)]
    public void Close_PassingScore_SetsClosedAndScore(int score)
    {
        // Act
        _debt.Close(score);

        // Assert
        Assert.AreEqual(DebtStatus.Closed, _debt.Status);
        Assert.AreEqual(score, _debt.Score);
    }

    [TestMethod]
    [DataRow(59)]
    [DataRow(0)]
    [DataRow(101)]
    public void Close_ScoreOutOfRange_ThrowsArgumentOutOfRangeException(int score)
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => _debt.Close(score));
    }

    [TestMethod]
    public void Close_Twice_ThrowsInvalidOperationException()
    {
        // Arrange
        _debt.Close(60);

        // Act & Assert
        Assert.ThrowsExactly<InvalidOperationException>(() => _debt.Close(95));
    }

    [TestMethod]
    [DataRow(2026, 12, 20, false)]
    [DataRow(2026, 12, 21, true)]
    public void IsOverdue_AroundDeadline_ReturnsExpected(int year, int month, int day, bool expected)
    {
        // Act & Assert
        Assert.AreEqual(expected, _debt.IsOverdue(new DateTime(year, month, day)));
    }

    [TestMethod]
    public void IsOverdue_ClosedDebtAfterDeadline_ReturnsFalse()
    {
        // Arrange
        _debt.Close(80);

        // Act & Assert
        Assert.IsFalse(_debt.IsOverdue(new DateTime(2027, 1, 31)));
    }

    [TestMethod]
    [DataRow(DebtType.Lab, 1)]
    [DataRow(DebtType.Credit, 2)]
    [DataRow(DebtType.CourseWork, 3)]
    [DataRow(DebtType.Exam, 4)]
    public void GetSeverity_ByType_ReturnsWeight(DebtType type, int expected)
    {
        // Arrange
        AcademicDebt debt = new("ООП", type, TestData.Deadline);

        // Act & Assert
        Assert.AreEqual(expected, debt.GetSeverity());
    }

    [TestMethod]
    public void PrintToDisplay_ContainsSubjectTypeAndDeadline()
    {
        // Act
        string text = _debt.PrintToDisplay();

        // Assert
        StringAssert.Contains(text, "ООП");
        StringAssert.Contains(text, "Lab");
        StringAssert.Contains(text, "20.12.2026");
    }

    // ---------- Переговори: повторне позначення, повернення, закриття ----------

    [TestMethod]
    public void MarkUnderNegotiation_Twice_ThrowsInvalidOperationException()
    {
        // Arrange
        _debt.MarkUnderNegotiation();

        // Act & Assert – один «хвіст» не може бути одночасно у двох переговорах
        Assert.ThrowsExactly<InvalidOperationException>(() => _debt.MarkUnderNegotiation());
    }

    [TestMethod]
    [DataRow(false, DebtStatus.Open)]
    [DataRow(true, DebtStatus.Extended)]
    public void ReleaseFromNegotiation_ReturnsPreviousStatus(bool extendedBefore, DebtStatus expected)
    {
        // Arrange
        if (extendedBefore)
        {
            _debt.Extend(7);
        }

        _debt.MarkUnderNegotiation();

        // Act
        _debt.ReleaseFromNegotiation();

        // Assert
        Assert.AreEqual(expected, _debt.Status);
    }

    [TestMethod]
    public void Close_UnderNegotiation_ThrowsInvalidOperationException()
    {
        // Arrange
        _debt.MarkUnderNegotiation();

        // Act & Assert
        Assert.ThrowsExactly<InvalidOperationException>(() => _debt.Close(80));
    }

    [TestMethod]
    [DataRow(0, true)]
    [DataRow(1, true)]
    [DataRow(2, false)]
    public void CanBeExtended_DependsOnExtensionsCount(int extensions, bool expected)
    {
        // Arrange
        for (int i = 0; i < extensions; i++)
        {
            _debt.Extend(7);
        }

        // Act & Assert
        Assert.AreEqual(expected, _debt.CanBeExtended);
    }

    [TestMethod]
    public void CanBeExtended_Closed_ReturnsFalse()
    {
        // Arrange
        _debt.Close(90);

        // Act & Assert
        Assert.IsFalse(_debt.CanBeExtended);
    }

    [TestMethod]
    public void PrintToDisplay_ExtendedAndClosed_ContainsExtensionsAndScore()
    {
        // Arrange
        _debt.Extend(5);
        _debt.Close(88);

        // Act
        string text = _debt.PrintToDisplay();

        // Assert
        StringAssert.Contains(text, "продовжень 1/2");
        StringAssert.Contains(text, "бал 88");
        StringAssert.Contains(text, "Closed");
    }

    // ---------- IComparable<AcademicDebt> ----------

    [TestMethod]
    public void Sort_Debts_ByDeadlineThenHeavierFirst()
    {
        // Arrange
        AcademicDebt late = new("Фізика", DebtType.Lab, TestData.Deadline.AddDays(10));
        AcademicDebt sameDayExam = new("Матаналіз", DebtType.Exam, TestData.Deadline);
        List<AcademicDebt> debts = new() { late, _debt, sameDayExam };

        // Act
        debts.Sort();

        // Assert
        Assert.AreSame(sameDayExam, debts[0]);
        Assert.AreSame(_debt, debts[1]);
        Assert.AreSame(late, debts[2]);
    }

    [TestMethod]
    public void CompareTo_Null_ReturnsPositive()
    {
        // Act & Assert
        Assert.IsTrue(_debt.CompareTo(null) > 0);
    }
}
