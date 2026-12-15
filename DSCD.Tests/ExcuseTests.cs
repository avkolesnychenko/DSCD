using SessionDiplomacyApp.Enums;
using SessionDiplomacyApp.Models;

namespace SessionDiplomacyApp.Tests;

[TestClass]
public class ExcuseTests
{
    private Excuse _excuse = null!;

    [TestInitialize]
    public void Setup()
    {
        _excuse = new Excuse("Ноутбук згорів", ExcuseType.TechnicalFailure, 70);
    }

    [TestMethod]
    public void Constructor_ValidData_SetsPropertiesAndNotUsed()
    {
        // Assert
        Assert.AreEqual("Ноутбук згорів", _excuse.Text);
        Assert.AreEqual(ExcuseType.TechnicalFailure, _excuse.Type);
        Assert.AreEqual(70, _excuse.Credibility);
        Assert.AreEqual(0, _excuse.TimesUsed);
        Assert.IsFalse(_excuse.IsWornOut);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void Constructor_EmptyOrWhitespaceText_ThrowsArgumentException(string text)
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentException>(() => new Excuse(text, ExcuseType.Illness, 50));
    }

    [TestMethod]
    public void Constructor_TextOver200Chars_ThrowsArgumentException()
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentException>(() => new Excuse(new string('а', 201), ExcuseType.Illness, 50));
    }

    [TestMethod]
    public void Constructor_TextExactly200Chars_IsAccepted()
    {
        // Arrange
        string text = new('а', 200);

        // Act
        Excuse excuse = new(text, ExcuseType.Illness, 50);

        // Assert
        Assert.AreEqual(text, excuse.Text);
    }

    [TestMethod]
    public void Constructor_TextWithSpaces_IsTrimmed()
    {
        // Act
        Excuse excuse = new("  Ноутбук згорів  ", ExcuseType.TechnicalFailure, 70);

        // Assert
        Assert.AreEqual("Ноутбук згорів", excuse.Text);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-5)]
    [DataRow(101)]
    public void Constructor_CredibilityOutOfRange_ThrowsArgumentOutOfRangeException(int credibility)
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => new Excuse("Застряг у ліфті", ExcuseType.ForceMajeure, credibility));
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(100)]
    public void Constructor_CredibilityOnBoundary_IsAccepted(int credibility)
    {
        // Act
        Excuse excuse = new("Застряг у ліфті", ExcuseType.ForceMajeure, credibility);

        // Assert
        Assert.AreEqual(credibility, excuse.Credibility);
    }

    [TestMethod]
    public void Use_Once_IncreasesTimesUsedAndLowersCredibility()
    {
        // Act
        _excuse.Use();

        // Assert
        Assert.AreEqual(1, _excuse.TimesUsed);
        Assert.AreEqual(55, _excuse.Credibility);
    }

    [TestMethod]
    public void Use_LowCredibility_DoesNotGoBelowOne()
    {
        // Arrange
        Excuse weak = new("Собака з'їла конспект", ExcuseType.FamilyCircumstances, 10);

        // Act
        weak.Use();

        // Assert
        Assert.AreEqual(1, weak.Credibility);
    }

    [TestMethod]
    [DataRow(2, false)]
    [DataRow(3, true)]
    [DataRow(4, true)]
    public void IsWornOut_AfterUses_ReturnsExpected(int uses, bool expected)
    {
        // Act
        for (int i = 0; i < uses; i++)
        {
            _excuse.Use();
        }

        // Assert
        Assert.AreEqual(expected, _excuse.IsWornOut);
    }

    [TestMethod]
    public void PrintToDisplay_ReturnsFormattedString()
    {
        // Act & Assert
        Assert.AreEqual("[TechnicalFailure] Ноутбук згорів (віра 70 %)", _excuse.PrintToDisplay());
    }

    [TestMethod]
    public void PrintToDisplay_WornOut_ContainsMark()
    {
        // Arrange
        for (int i = 0; i < Excuse.WornOutUses; i++)
        {
            _excuse.Use();
        }

        // Act & Assert
        StringAssert.Contains(_excuse.PrintToDisplay(), "заїжджена");
    }

    // ---------- IComparable<Excuse> ----------

    [TestMethod]
    public void CompareTo_HigherCredibility_IsGreater()
    {
        // Arrange
        Excuse weak = new("Проспав", ExcuseType.ForceMajeure, 30);

        // Act & Assert
        Assert.IsTrue(_excuse.CompareTo(weak) > 0);
        Assert.IsTrue(weak.CompareTo(_excuse) < 0);
    }

    [TestMethod]
    public void CompareTo_EqualCredibility_LessUsedIsGreater()
    {
        // Arrange – 85 після одного використання стає 70, як і _excuse
        Excuse used = new("Проспав", ExcuseType.ForceMajeure, 85);
        used.Use();

        // Act & Assert
        Assert.AreEqual(70, used.Credibility);
        Assert.IsTrue(_excuse.CompareTo(used) > 0);
    }

    [TestMethod]
    public void CompareTo_Null_ReturnsPositive()
    {
        // Act & Assert
        Assert.IsTrue(_excuse.CompareTo(null) > 0);
    }

    [TestMethod]
    public void Sort_ListOfExcuses_OrdersByCredibility()
    {
        // Arrange
        Excuse low = new("Проспав", ExcuseType.ForceMajeure, 20);
        Excuse high = new("Похорон бабусі", ExcuseType.FamilyCircumstances, 95);
        List<Excuse> excuses = new() { high, _excuse, low };

        // Act – List.Sort використовує IComparable<Excuse>
        excuses.Sort();

        // Assert
        Assert.AreSame(low, excuses[0]);
        Assert.AreSame(_excuse, excuses[1]);
        Assert.AreSame(high, excuses[2]);
    }
}
