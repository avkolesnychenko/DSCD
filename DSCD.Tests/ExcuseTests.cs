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
    public void SetText_EmptyOrWhitespace_ThrowsArgumentException(string text)
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentException>(() => _excuse.Text = text);
    }

    [TestMethod]
    public void SetText_Over200Chars_ThrowsArgumentException()
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentException>(() => _excuse.Text = new string('а', 201));
    }

    [TestMethod]
    public void SetText_Exactly200Chars_IsAccepted()
    {
        // Arrange
        string text = new('а', 200);

        // Act
        _excuse.Text = text;

        // Assert
        Assert.AreEqual(text, _excuse.Text);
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
}
