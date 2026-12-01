using SessionDiplomacyApp.Enums;
using SessionDiplomacyApp.Models;

namespace SessionDiplomacyApp.Tests;

/// <summary>Фабрика коректних тестових об'єктів.</summary>
internal static class TestData
{
    public static readonly DateTime Deadline = new(2026, 12, 20);

    /// <summary>Деканат із суворістю 8: опір = 8 × 10 + (100 − 100) / 2 = 80.</summary>
    public static DeanOffice DeanOffice(int strictness = 8) =>
        new("Факультет програмної інженерії", "Строгий Петро", strictness);

    public static Student Student(string lastName = "Колесниченко") =>
        new("Андрій", lastName, "621п", 2);

    /// <summary>Посол, харизма 90: сила = 90 × 2.0 × 0.5 + Credibility × 0.5.</summary>
    public static ExcuseDiplomat Ambassador(int id = 1) =>
        new(id, "Остап", "Бендеренко", DiplomatRank.Ambassador, 90);

    /// <summary>Стажер, харизма 40: сила = 40 × 0.5 × 0.5 + Credibility × 0.5.</summary>
    public static ExcuseDiplomat Intern(int id = 2) =>
        new(id, "Марко", "Новачук", DiplomatRank.Intern, 40);

    /// <summary>Посланець, харизма 60: сила = 60 × 1.5 × 0.5 + Credibility × 0.5 = 45 + Credibility / 2.</summary>
    public static ExcuseDiplomat Envoy(int id = 3) =>
        new(id, "Ірина", "Медова", DiplomatRank.Envoy, 60);
}
