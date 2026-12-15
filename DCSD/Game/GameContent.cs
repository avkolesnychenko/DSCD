using SessionDiplomacyApp.Enums;

namespace SessionDiplomacyApp.Game;

public static class GameContent
{
    public static readonly string[] FirstNames =
    {
        "Андрій", "Богдан", "Віктор", "Дмитро", "Євген", "Максим", "Назар", "Олег", "Роман", "Тарас",
        "Анна", "Вікторія", "Дарина", "Катерина", "Мар'яна", "Олена", "Софія", "Христина", "Юлія", "Ярослава"
    };

    public static readonly string[] LastNames =
    {
        "Забувко", "Прогульченко", "Сонько", "Запізнюк", "Лінивець", "Відкладайло", "Безконспектний",
        "Халявко", "Шпаргалюк", "Пересдаченко", "Мрійник", "Кавоман", "Недоспаненко", "Дедлайненко"
    };

    public static readonly string[] Subjects =
    {
        "Об'єктно-орієнтоване програмування", "Вища математика", "Дискретна математика", "Фізика",
        "Бази даних", "Алгоритми і структури даних", "Англійська мова", "Філософія",
        "Комп'ютерні мережі", "Теорія ймовірностей", "Операційні системи", "Економіка"
    };

    public static readonly (string Text, ExcuseType Type)[] Excuses =
    {
        ("Ноутбук згорів разом з лабораторною", ExcuseType.TechnicalFailure),
        ("Інтернет зник на всьому районі", ExcuseType.TechnicalFailure),
        ("GitHub ліг саме перед дедлайном", ExcuseType.TechnicalFailure),
        ("Флешка з курсовою потрапила в пральну машину", ExcuseType.TechnicalFailure),
        ("Довідка з поліклініки", ExcuseType.Illness),
        ("Температура 38 і повна втрата голосу", ExcuseType.Illness),
        ("Алергія на матаналіз (підтверджена лікарем)", ExcuseType.Illness),
        ("Похорон двоюрідної бабусі", ExcuseType.FamilyCircumstances),
        ("Весілля старшого брата в іншому місті", ExcuseType.FamilyCircumstances),
        ("Терміново доглядав молодшу сестру", ExcuseType.FamilyCircumstances),
        ("Заяву загубили в деканаті", ExcuseType.Bureaucracy),
        ("Не було в списку на перездачу", ExcuseType.Bureaucracy),
        ("Розклад змінили без попередження", ExcuseType.Bureaucracy),
        ("Застряг у ліфті на дві години", ExcuseType.ForceMajeure),
        ("Тролейбус зламався посеред мосту", ExcuseType.ForceMajeure),
        ("Відключення світла на весь день", ExcuseType.ForceMajeure),
        ("Затопили сусіди зверху", ExcuseType.ForceMajeure),
        ("Захворів кіт, а більше нікому було везти до ветеринара", ExcuseType.Illness)
    };
}
