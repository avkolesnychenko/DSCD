using SessionDiplomacyApp.Enums;
using SessionDiplomacyApp.Interfaces;
using SessionDiplomacyApp.Models;

namespace SessionDiplomacyApp.Tests;

[TestClass]
public class ExcuseDiplomatTests
{
    private ExcuseDiplomat _ambassador = null!;
    private DeanOffice _deanOffice = null!;

    [TestInitialize]
    public void Setup()
    {
        _ambassador = TestData.Ambassador();
        _deanOffice = TestData.DeanOffice();   // опір 80
    }

    [TestCleanup]
    public void Cleanup()
    {
        _ambassador = null!;
        _deanOffice = null!;
    }

    [TestMethod]
    public void Constructor_ValidData_SetsProperties()
    {
        // Assert
        Assert.AreEqual(1, _ambassador.Id);
        Assert.AreEqual("Остап", _ambassador.FirstName);
        Assert.AreEqual("Бендеренко", _ambassador.LastName);
        Assert.AreEqual(DiplomatRank.Ambassador, _ambassador.Rank);
        Assert.AreEqual(90, _ambassador.Charisma);
        Assert.AreEqual(0, _ambassador.SuccessfulNegotiations);
        Assert.AreEqual(0, _ambassador.Excuses.Count);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-3)]
    public void Constructor_IdNotPositive_ThrowsArgumentOutOfRangeException(int id)
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => new ExcuseDiplomat(id, "Остап", "Бендеренко", DiplomatRank.Intern, 50));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("Остап1")]
    public void SetFirstName_Invalid_ThrowsArgumentException(string value)
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentException>(() => _ambassador.FirstName = value);
    }

    [TestMethod]
    [DataRow(-1)]
    [DataRow(101)]
    public void SetCharisma_OutOfRange_ThrowsArgumentOutOfRangeException(int charisma)
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => _ambassador.Charisma = charisma);
    }

    [TestMethod]
    [DataRow(DiplomatRank.Intern, 0.5)]
    [DataRow(DiplomatRank.Attache, 1.0)]
    [DataRow(DiplomatRank.Envoy, 1.5)]
    [DataRow(DiplomatRank.Ambassador, 2.0)]
    public void GetRankMultiplier_ByRank_ReturnsExpected(DiplomatRank rank, double expected)
    {
        // Arrange
        ExcuseDiplomat diplomat = new(7, "Тест", "Тестенко", rank, 50);

        // Act & Assert
        Assert.AreEqual(expected, diplomat.GetRankMultiplier(), 1e-9);
    }

    [TestMethod]
    public void InventExcuse_Valid_AddsExcuseToArsenal()
    {
        // Act
        Excuse excuse = _ambassador.InventExcuse("Ноутбук згорів", ExcuseType.TechnicalFailure, 70);

        // Assert – композиція: відмазку створено всередині дипломата
        Assert.AreEqual(1, _ambassador.Excuses.Count);
        Assert.AreSame(excuse, _ambassador.Excuses[0]);
        Assert.AreEqual(70, excuse.Credibility);
    }

    [TestMethod]
    public void InventExcuse_DuplicateTextIgnoringCase_ThrowsInvalidOperationException()
    {
        // Arrange
        _ambassador.InventExcuse("Ноутбук згорів", ExcuseType.TechnicalFailure, 70);

        // Act & Assert
        Assert.ThrowsExactly<InvalidOperationException>(
            () => _ambassador.InventExcuse("НОУТБУК ЗГОРІВ", ExcuseType.Illness, 50));
    }

    [TestMethod]
    [DataRow(DiplomatRank.Intern, 3)]
    [DataRow(DiplomatRank.Attache, 5)]
    [DataRow(DiplomatRank.Envoy, 10)]
    public void InventExcuse_OverRankLimit_ThrowsInvalidOperationException(DiplomatRank rank, int limit)
    {
        // Arrange
        ExcuseDiplomat diplomat = new(7, "Тест", "Тестенко", rank, 50);
        for (int i = 0; i < limit; i++)
        {
            diplomat.InventExcuse($"Відмазка {i}", ExcuseType.Bureaucracy, 50);
        }

        // Act & Assert
        Assert.ThrowsExactly<InvalidOperationException>(
            () => diplomat.InventExcuse("Ще одна", ExcuseType.Bureaucracy, 50));
    }

    [TestMethod]
    public void InventExcuse_AmbassadorManyExcuses_NoLimit()
    {
        // Act
        for (int i = 0; i < 25; i++)
        {
            _ambassador.InventExcuse($"Відмазка {i}", ExcuseType.Bureaucracy, 50);
        }

        // Assert
        Assert.AreEqual(25, _ambassador.Excuses.Count);
    }

    [TestMethod]
    public void RemoveExcuse_ExistingAndUnknown_ReturnsExpected()
    {
        // Arrange
        _ambassador.InventExcuse("Ноутбук згорів", ExcuseType.TechnicalFailure, 70);

        // Act
        bool first = _ambassador.RemoveExcuse("ноутбук згорів");
        bool second = _ambassador.RemoveExcuse("ноутбук згорів");

        // Assert
        Assert.IsTrue(first);
        Assert.IsFalse(second);
        Assert.AreEqual(0, _ambassador.Excuses.Count);
    }

    [TestMethod]
    public void GetBestExcuse_SkipsWornOut_ReturnsMostCredible()
    {
        // Arrange
        Excuse best = _ambassador.InventExcuse("Похорон бабусі", ExcuseType.FamilyCircumstances, 95);
        _ambassador.InventExcuse("Застряг у ліфті", ExcuseType.ForceMajeure, 60);
        best.Use(); best.Use(); best.Use();   // заїжджена

        // Act
        Excuse? result = _ambassador.GetBestExcuse();

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual("Застряг у ліфті", result.Text);
    }

    [TestMethod]
    public void GetBestExcuse_EmptyArsenal_ReturnsNull()
    {
        // Act & Assert
        Assert.IsNull(_ambassador.GetBestExcuse());
    }

    [TestMethod]
    [DataRow(DiplomatRank.Ambassador, 90, 70, 125)]
    [DataRow(DiplomatRank.Intern, 40, 70, 45)]
    [DataRow(DiplomatRank.Envoy, 60, 70, 80)]
    [DataRow(DiplomatRank.Attache, 0, 100, 50)]
    public void CalculatePersuasionPower_Formula_ReturnsExpected(DiplomatRank rank, int charisma, int credibility, int expected)
    {
        // Arrange
        ExcuseDiplomat diplomat = new(7, "Тест", "Тестенко", rank, charisma);
        Excuse excuse = diplomat.InventExcuse("Ноутбук згорів", ExcuseType.TechnicalFailure, credibility);

        // Act & Assert
        Assert.AreEqual(expected, diplomat.CalculatePersuasionPower(excuse));
    }

    [TestMethod]
    public void CalculatePersuasionPower_ForeignExcuse_ThrowsArgumentException()
    {
        // Arrange
        Excuse foreign = TestData.Intern().InventExcuse("Чужа відмазка", ExcuseType.Illness, 90);

        // Act & Assert
        Assert.ThrowsExactly<ArgumentException>(() => _ambassador.CalculatePersuasionPower(foreign));
    }

    [TestMethod]
    public void CalculatePersuasionPower_Null_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentNullException>(() => _ambassador.CalculatePersuasionPower(null!));
    }

    [TestMethod]
    public void TryConvince_ThroughIConvincing_StrongDiplomatSucceedsAndUsesExcuse()
    {
        // Arrange – сила 125 > опір 80
        IConvincing convincing = _ambassador;
        Excuse excuse = _ambassador.InventExcuse("Ноутбук згорів", ExcuseType.TechnicalFailure, 70);

        // Act
        bool result = convincing.TryConvince(_deanOffice, excuse);

        // Assert
        Assert.IsTrue(result);
        Assert.AreEqual(1, excuse.TimesUsed);
        Assert.AreEqual(55, excuse.Credibility);
    }

    [TestMethod]
    [DataRow(70, false)]
    [DataRow(72, true)]
    public void TryConvince_PowerAroundResistance_SucceedsOnlyWhenGreater(int credibility, bool expected)
    {
        // Arrange – Envoy: 45 + 70/2 = 80 (= опір, не більше) та 45 + 72/2 = 81
        ExcuseDiplomat envoy = TestData.Envoy();
        Excuse excuse = envoy.InventExcuse("Довідка з поліклініки", ExcuseType.Illness, credibility);

        // Act & Assert
        Assert.AreEqual(expected, envoy.TryConvince(_deanOffice, excuse));
    }

    [TestMethod]
    public void TryConvince_DeanOfficeOutOfPatience_ThrowsInvalidOperationException()
    {
        // Arrange
        Excuse excuse = _ambassador.InventExcuse("Ноутбук згорів", ExcuseType.TechnicalFailure, 70);
        _deanOffice.LosePatience(100);

        // Act & Assert
        Assert.ThrowsExactly<InvalidOperationException>(() => _ambassador.TryConvince(_deanOffice, excuse));
    }

    [TestMethod]
    public void TryConvince_NullDeanOffice_ThrowsArgumentNullException()
    {
        // Arrange
        Excuse excuse = _ambassador.InventExcuse("Ноутбук згорів", ExcuseType.TechnicalFailure, 70);

        // Act & Assert
        Assert.ThrowsExactly<ArgumentNullException>(() => _ambassador.TryConvince(null!, excuse));
    }

    [TestMethod]
    public void RegisterSuccess_IncreasesCounter()
    {
        // Act
        _ambassador.RegisterSuccess();
        _ambassador.RegisterSuccess();

        // Assert
        Assert.AreEqual(2, _ambassador.SuccessfulNegotiations);
    }

    [TestMethod]
    [DataRow(4, false)]
    [DataRow(5, true)]
    public void IsEligibleForPromotion_Intern_DependsOnSuccesses(int successes, bool expected)
    {
        // Arrange
        ExcuseDiplomat intern = TestData.Intern();
        for (int i = 0; i < successes; i++)
        {
            intern.RegisterSuccess();
        }

        // Act & Assert
        Assert.AreEqual(expected, intern.IsEligibleForPromotion);
    }

    [TestMethod]
    public void Promote_EligibleIntern_BecomesAttache()
    {
        // Arrange
        ExcuseDiplomat intern = TestData.Intern();
        for (int i = 0; i < 5; i++)
        {
            intern.RegisterSuccess();
        }

        // Act
        intern.Promote();

        // Assert
        Assert.AreEqual(DiplomatRank.Attache, intern.Rank);
    }

    [TestMethod]
    public void Promote_NotEligible_ThrowsInvalidOperationException()
    {
        // Act & Assert
        Assert.ThrowsExactly<InvalidOperationException>(() => TestData.Intern().Promote());
    }

    [TestMethod]
    public void Promote_Ambassador_ThrowsInvalidOperationException()
    {
        // Arrange
        for (int i = 0; i < 50; i++)
        {
            _ambassador.RegisterSuccess();
        }

        // Act & Assert – вище посла лише зірки
        Assert.IsFalse(_ambassador.IsEligibleForPromotion);
        Assert.ThrowsExactly<InvalidOperationException>(() => _ambassador.Promote());
    }

    [TestMethod]
    public void GetFullName_ReturnsLastNameThenFirstName()
    {
        // Act & Assert
        Assert.AreEqual("Бендеренко Остап", _ambassador.GetFullName());
    }

    [TestMethod]
    public void PrintToDisplay_ContainsNameRankAndCharisma()
    {
        // Act
        string text = _ambassador.PrintToDisplay();

        // Assert
        StringAssert.Contains(text, "#1 Дипломат Бендеренко Остап");
        StringAssert.Contains(text, "ранг Ambassador");
        StringAssert.Contains(text, "харизма 90");
    }

    [TestMethod]
    [DataRow(71, 45)]
    [DataRow(1, 10)]
    public void CalculatePersuasionPower_FractionalResult_RoundsDown(int credibility, int expected)
    {
        // Arrange – стажер: 40 × 0.5 × 0.5 = 10; 71 × 0.5 = 35.5 → ⌊45.5⌋ = 45
        ExcuseDiplomat intern = TestData.Intern();
        Excuse excuse = intern.InventExcuse("Застряг у ліфті", ExcuseType.ForceMajeure, credibility);

        // Act & Assert
        Assert.AreEqual(expected, intern.CalculatePersuasionPower(excuse));
    }

    [TestMethod]
    [DataRow(DiplomatRank.Intern, 3)]
    [DataRow(DiplomatRank.Attache, 5)]
    [DataRow(DiplomatRank.Envoy, 10)]
    public void ExcuseLimit_ByRank_ReturnsExpected(DiplomatRank rank, int expected)
    {
        // Arrange
        ExcuseDiplomat diplomat = new(7, "Тест", "Тестенко", rank, 50);

        // Act & Assert
        Assert.AreEqual(expected, diplomat.ExcuseLimit);
    }

    [TestMethod]
    public void ExcuseLimit_Ambassador_IsNull()
    {
        // Act & Assert
        Assert.IsNull(_ambassador.ExcuseLimit);
    }

    [TestMethod]
    public void Promote_Attache_NeedsTenSuccessesSinceLastPromotion()
    {
        // Arrange – стажер: 5 успіхів → аташе; лічильник з моменту підвищення обнуляється
        ExcuseDiplomat diplomat = TestData.Intern();
        for (int i = 0; i < 5; i++)
        {
            diplomat.RegisterSuccess();
        }

        diplomat.Promote();

        for (int i = 0; i < 9; i++)
        {
            diplomat.RegisterSuccess();
        }

        // Act & Assert – 9 з 10 ще замало
        Assert.AreEqual(10, diplomat.SuccessesRequiredForPromotion);
        Assert.IsFalse(diplomat.IsEligibleForPromotion);

        diplomat.RegisterSuccess();
        Assert.IsTrue(diplomat.IsEligibleForPromotion);

        diplomat.Promote();
        Assert.AreEqual(DiplomatRank.Envoy, diplomat.Rank);
        Assert.AreEqual(15, diplomat.SuccessfulNegotiations);
        Assert.AreEqual(0, diplomat.SuccessesSinceLastPromotion);
    }

    [TestMethod]
    public void InventExcuse_AfterPromotion_LimitGrows()
    {
        // Arrange – стажер із повним арсеналом (3) після підвищення до аташе може мати 5
        ExcuseDiplomat diplomat = TestData.Intern();
        for (int i = 0; i < 3; i++)
        {
            diplomat.InventExcuse($"Відмазка {i}", ExcuseType.Bureaucracy, 50);
        }

        for (int i = 0; i < 5; i++)
        {
            diplomat.RegisterSuccess();
        }

        // Act
        diplomat.Promote();
        diplomat.InventExcuse("Четверта", ExcuseType.Illness, 50);

        // Assert
        Assert.AreEqual(4, diplomat.Excuses.Count);
    }

    [TestMethod]
    public void EffectivenessComparer_MoreSuccessesWinsOverCharisma()
    {
        // Arrange
        ExcuseDiplomat intern = TestData.Intern();   // харизма 40
        intern.RegisterSuccess();

        // Act & Assert
        Assert.IsTrue(ExcuseDiplomat.EffectivenessComparer.Compare(intern, _ambassador) > 0);
    }

    [TestMethod]
    public void EffectivenessComparer_SortsDiplomats()
    {
        // Arrange
        ExcuseDiplomat intern = TestData.Intern();
        ExcuseDiplomat envoy = TestData.Envoy();
        List<ExcuseDiplomat> diplomats = new() { _ambassador, intern, envoy };

        // Act – за рівних успіхів вирішує харизма: 40 < 60 < 90
        diplomats.Sort(ExcuseDiplomat.EffectivenessComparer);

        // Assert
        Assert.AreSame(intern, diplomats[0]);
        Assert.AreSame(envoy, diplomats[1]);
        Assert.AreSame(_ambassador, diplomats[2]);
    }

    [TestMethod]
    public void OwnsExcuse_OwnAndForeign_ReturnsExpected()
    {
        // Arrange
        Excuse mine = _ambassador.InventExcuse("Ноутбук згорів", ExcuseType.TechnicalFailure, 70);
        Excuse foreign = TestData.Intern().InventExcuse("Чужа", ExcuseType.Illness, 70);

        // Act & Assert
        Assert.IsTrue(_ambassador.OwnsExcuse(mine));
        Assert.IsFalse(_ambassador.OwnsExcuse(foreign));
    }
}
