using System.Globalization;
using SessionDiplomacyApp.Enums;
using SessionDiplomacyApp.Events;
using SessionDiplomacyApp.Interfaces;
using SessionDiplomacyApp.Models;
using static SessionDiplomacyApp.UI.ConsoleInput;

namespace SessionDiplomacyApp.UI;

public class DebugMode
{
    private readonly CrisisDiplomacyDepartment _department;
    private readonly List<DeanOffice> _deanOffices = new();
    private readonly List<Student> _students = new();
    private readonly List<string> _journal = new();
    private int _nextDiplomatId = 1;

    public DebugMode(CrisisDiplomacyDepartment department)
    {
        _department = department ?? throw new ArgumentNullException(nameof(department));
    }

    public void Run()
    {
        while (true)
        {
            PrintHeader("РЕЖИМ НАЛАГОДЖЕННЯ");
            Console.WriteLine("1. Огляд департаменту");
            Console.WriteLine("2. Дипломати по відмазках");
            Console.WriteLine("3. Студенти та «хвости»");
            Console.WriteLine("4. Деканати");
            Console.WriteLine("5. Переговори");
            Console.WriteLine("6. Статистика");
            Console.WriteLine("7. Демонстрація поліморфізму");
            Console.WriteLine("8. Завантажити демонстраційні дані");
            Console.WriteLine("9. Журнал подій");
            Console.WriteLine("0. Повернутися до вибору режиму");

            switch (ReadInt("Ваш вибір", 0, 9))
            {
                case 1: Safe(ShowOverview); break;
                case 2: DiplomatsMenu(); break;
                case 3: StudentsMenu(); break;
                case 4: DeanOfficesMenu(); break;
                case 5: NegotiationsMenu(); break;
                case 6: Safe(ShowStatistics); break;
                case 7: Safe(DemonstratePolymorphism); break;
                case 8: Safe(LoadDemoData); break;
                case 9: ShowJournal(); break;
                case 0: return;
            }
        }
    }


    private void ShowOverview()
    {
        PrintHeader("ОГЛЯД");
        Console.WriteLine(_department.PrintToDisplay());
        Console.WriteLine($"Студентів у базі: {_students.Count}, деканатів: {_deanOffices.Count}");

        int active = _department.Count(n => n.IsActive);
        Console.WriteLine($"Активних переговорів: {active}");
    }


    private void DiplomatsMenu()
    {
        while (true)
        {
            PrintHeader("ДИПЛОМАТИ");
            Console.WriteLine("1. Список дипломатів");
            Console.WriteLine("2. Найняти дипломата");
            Console.WriteLine("3. Звільнити дипломата");
            Console.WriteLine("4. Вигадати відмазку");
            Console.WriteLine("5. Арсенал відмазок дипломата");
            Console.WriteLine("6. Прибрати відмазку з арсеналу");
            Console.WriteLine("7. Підвищити дипломата в ранзі");
            Console.WriteLine("8. Пошук відмазок за умовою");
            Console.WriteLine("0. Назад");

            switch (ReadInt("Ваш вибір", 0, 8))
            {
                case 1: Safe(ListDiplomats); break;
                case 2: Safe(HireDiplomat); break;
                case 3: Safe(FireDiplomat); break;
                case 4: Safe(InventExcuse); break;
                case 5: Safe(ShowArsenal); break;
                case 6: Safe(RemoveExcuse); break;
                case 7: Safe(PromoteDiplomat); break;
                case 8: Safe(FindExcuses); break;
                case 0: return;
            }
        }
    }

    private void ListDiplomats()
    {
        PrintHeader("ДИПЛОМАТИ ДЕПАРТАМЕНТУ");
        if (_department.Diplomats.Count == 0)
        {
            PrintWarning("Дипломатів ще не найнято.");
            return;
        }

        foreach (ExcuseDiplomat diplomat in _department.Diplomats)
        {
            string promotion = diplomat.IsEligibleForPromotion ? " — можна підвищити!" : string.Empty;
            Console.WriteLine(diplomat.PrintToDisplay() + promotion);
        }
    }

    private void HireDiplomat()
    {
        PrintHeader("НАЙМ ДИПЛОМАТА");
        string firstName = ReadName("Ім'я: ");
        string lastName = ReadName("Прізвище: ");
        DiplomatRank rank = ReadEnum<DiplomatRank>("Ранг:");
        int charisma = ReadInt("Харизма", Person.MinCharisma, Person.MaxCharisma);

        ExcuseDiplomat diplomat = new(_nextDiplomatId, firstName, lastName, rank, charisma);
        _department.HireDiplomat(diplomat);
        Watch(diplomat);
        _nextDiplomatId++;
        PrintSuccess($"Найнято: {diplomat.PrintToDisplay()}");
    }

    private void FireDiplomat()
    {
        ExcuseDiplomat? diplomat = ChooseDiplomat();
        if (diplomat is null)
        {
            return;
        }

        _department.FireDiplomat(diplomat.Id);
        PrintSuccess($"Дипломата {diplomat.GetFullName()} звільнено.");
    }

    private void InventExcuse()
    {
        ExcuseDiplomat? diplomat = ChooseDiplomat();
        if (diplomat is null)
        {
            return;
        }

        string text = ReadText("Текст відмазки: ");
        ExcuseType type = ReadEnum<ExcuseType>("Тип відмазки:");
        int credibility = ReadInt("Правдоподібність, %", Excuse.MinCredibility, Excuse.MaxCredibility);

        Excuse excuse = diplomat.InventExcuse(text, type, credibility);
        PrintSuccess($"До арсеналу додано: {excuse.PrintToDisplay()}");
    }

    private void ShowArsenal()
    {
        ExcuseDiplomat? diplomat = ChooseDiplomat();
        if (diplomat is null)
        {
            return;
        }

        PrintHeader($"АРСЕНАЛ: {diplomat.GetFullName()} ({diplomat.Excuses.Count}/{diplomat.ExcuseLimit?.ToString() ?? "∞"})");
        if (diplomat.Excuses.Count == 0)
        {
            PrintWarning("Арсенал порожній.");
            return;
        }

        foreach (Excuse excuse in diplomat.Excuses.OrderDescending())
        {
            Console.WriteLine($"  {excuse.PrintToDisplay()}, використано {excuse.TimesUsed} раз(и)");
        }

        Excuse? best = diplomat.GetBestExcuse();
        Console.WriteLine(best is null ? "Незаїжджених відмазок немає." : $"Найкраща: {best.Text}");
    }

    private void RemoveExcuse()
    {
        ExcuseDiplomat? diplomat = ChooseDiplomat();
        Excuse? excuse = diplomat is null ? null : Choose("Відмазки:", diplomat.Excuses, e => e.PrintToDisplay());
        if (diplomat is null || excuse is null)
        {
            return;
        }

        diplomat.RemoveExcuse(excuse.Text);
        PrintSuccess($"Відмазку «{excuse.Text}» прибрано.");
    }

    private void PromoteDiplomat()
    {
        ExcuseDiplomat? diplomat = ChooseDiplomat();
        if (diplomat is null)
        {
            return;
        }

        diplomat.Promote();
    }

    private void FindExcuses()
    {
        PrintHeader("ПОШУК ВІДМАЗОК");
        Console.WriteLine("1. Правдоподібність не менша за значення");
        Console.WriteLine("2. Певного типу");
        Console.WriteLine("3. Лише незаїжджені");

        Predicate<Excuse> match;
        string description;
        switch (ReadInt("Умова", 1, 3))
        {
            case 1:
                int minCredibility = ReadInt("Мінімальна правдоподібність, %", Excuse.MinCredibility, Excuse.MaxCredibility);
                match = e => e.Credibility >= minCredibility;
                description = $"віра ≥ {minCredibility} %";
                break;
            case 2:
                ExcuseType type = ReadEnum<ExcuseType>("Тип відмазки:");
                match = e => e.Type == type;
                description = $"тип {type}";
                break;
            default:
                match = e => !e.IsWornOut;
                description = "незаїжджені";
                break;
        }

        PrintHeader($"ВІДМАЗКИ: {description}");
        int total = 0;
        foreach (ExcuseDiplomat diplomat in _department.Diplomats)
        {
            foreach (Excuse excuse in diplomat.FindExcuses(match).OrderDescending())
            {
                Console.WriteLine($"{diplomat.GetFullName()}: {excuse.PrintToDisplay()}");
                total++;
            }
        }

        Console.WriteLine($"Знайдено: {total}");
    }


    private void StudentsMenu()
    {
        while (true)
        {
            PrintHeader("СТУДЕНТИ ТА «ХВОСТИ»");
            Console.WriteLine("1. Список студентів (за алфавітом)");
            Console.WriteLine("2. Додати студента");
            Console.WriteLine("3. Прийняти студента клієнтом департаменту");
            Console.WriteLine("4. Додати «хвіст» студенту");
            Console.WriteLine("5. Закрити «хвіст»");
            Console.WriteLine("6. Змінити харизму студента");
            Console.WriteLine("7. Прострочені «хвости» на дату");
            Console.WriteLine("8. Пошук «хвостів» за умовою");
            Console.WriteLine("0. Назад");

            switch (ReadInt("Ваш вибір", 0, 8))
            {
                case 1: Safe(ListStudents); break;
                case 2: Safe(AddStudent); break;
                case 3: Safe(AcceptClient); break;
                case 4: Safe(AddDebt); break;
                case 5: Safe(CloseDebt); break;
                case 6: Safe(ChangeStudentCharisma); break;
                case 7: Safe(ShowOverdueDebts); break;
                case 8: Safe(FindDebts); break;
                case 0: return;
            }
        }
    }

    private void ListStudents()
    {
        PrintHeader("СТУДЕНТИ");
        if (_students.Count == 0)
        {
            PrintWarning("Студентів ще немає.");
            return;
        }

        foreach (Student student in _students.Order())
        {
            string client = _department.Clients.Contains(student) ? "[клієнт] " : string.Empty;
            Console.WriteLine(client + student.PrintToDisplay());
        }
    }

    private void AddStudent()
    {
        PrintHeader("НОВИЙ СТУДЕНТ");
        string firstName = ReadName("Ім'я: ");
        string lastName = ReadName("Прізвище: ");
        string group = ReadValid("Група (наприклад, 621п): ", Student.IsValidGroup,
            "група має формат «три цифри + необов'язкова літера», наприклад 621п.");
        int course = ReadInt("Курс", Student.MinCourse, Student.MaxCourse);
        int charisma = ReadInt("Харизма", Person.MinCharisma, Person.MaxCharisma);

        Student student = new(firstName, lastName, group, course, charisma);
        _students.Add(student);
        PrintSuccess($"Додано: {student.GetFullName()}, група {student.Group}");
    }

    private void AcceptClient()
    {
        Student? student = ChooseStudent(_students);
        if (student is null)
        {
            return;
        }

        if (_department.AcceptClient(student))
        {
            PrintSuccess($"{student.GetFullName()} тепер клієнт департаменту.");
        }
        else
        {
            PrintWarning("Студент уже є клієнтом.");
        }
    }

    private void AddDebt()
    {
        Student? student = ChooseStudent(_students);
        if (student is null)
        {
            return;
        }

        string subject = ReadText("Дисципліна: ");
        DebtType type = ReadEnum<DebtType>("Тип «хвоста»:");
        DateTime deadline = ReadDate("Дедлайн", DateTime.Today.AddDays(14));

        AcademicDebt debt = student.AddDebt(subject, type, deadline);
        Watch(debt);
        PrintSuccess($"Додано: {debt.PrintToDisplay()}");
        if (student.IsAtRiskOfExpulsion)
        {
            PrintWarning($"{student.GetFullName()} під загрозою відрахування!");
        }
    }

    private void CloseDebt()
    {
        Student? student = ChooseStudent(_students);
        AcademicDebt? debt = student is null ? null : Choose("Незакриті «хвости»:", student.GetOpenDebts(), d => d.PrintToDisplay());
        if (student is null || debt is null)
        {
            return;
        }

        int score = ReadInt("Бал", AcademicDebt.PassingScore, AcademicDebt.MaxScore);
        student.CloseDebt(debt.Subject, score);
        PrintSuccess($"Закрито: {debt.PrintToDisplay()}");
    }

    private void ChangeStudentCharisma()
    {
        Student? student = ChooseStudent(_students);
        if (student is null)
        {
            return;
        }

        student.Charisma = ReadInt("Нова харизма", Person.MinCharisma, Person.MaxCharisma);
        PrintSuccess(student.PrintToDisplay());
    }

    private void ShowOverdueDebts()
    {
        DateTime onDate = ReadDate("На дату", DateTime.Today);
        PrintHeader($"ПРОСТРОЧЕНІ «ХВОСТИ» НА {onDate.ToString(DateFormat, CultureInfo.InvariantCulture)}");

        bool any = false;
        foreach (Student student in _students.Order())
        {
            foreach (AcademicDebt debt in student.FindDebts(d => d.IsOverdue(onDate)))
            {
                Console.WriteLine($"{student.GetFullName()}: {debt.PrintToDisplay()}");
                any = true;
            }
        }

        if (!any)
        {
            PrintSuccess("Прострочених «хвостів» немає.");
        }
    }

    private void FindDebts()
    {
        PrintHeader("ПОШУК «ХВОСТІВ»");
        Console.WriteLine("1. Певного типу");
        Console.WriteLine("2. У певному стані");
        Console.WriteLine("3. Незакриті з дедлайном до дати включно");

        Func<AcademicDebt, bool> filter;
        string description;
        switch (ReadInt("Умова", 1, 3))
        {
            case 1:
                DebtType type = ReadEnum<DebtType>("Тип «хвоста»:");
                filter = d => d.Type == type;
                description = $"тип {type}";
                break;
            case 2:
                DebtStatus status = ReadEnum<DebtStatus>("Стан «хвоста»:");
                filter = d => d.Status == status;
                description = $"стан {status}";
                break;
            default:
                DateTime until = ReadDate("Дедлайн до", DateTime.Today.AddDays(7));
                filter = d => d.Status != DebtStatus.Closed && d.Deadline <= until.Date;
                description = $"дедлайн до {until.ToString(DateFormat, CultureInfo.InvariantCulture)}";
                break;
        }

        PrintHeader($"«ХВОСТИ»: {description}");
        int total = 0;
        foreach (Student student in _students.Order())
        {
            foreach (AcademicDebt debt in student.FindDebts(filter))
            {
                Console.WriteLine($"{student.GetFullName()}: {debt.PrintToDisplay()}");
                total++;
            }
        }

        Console.WriteLine($"Знайдено: {total}");
    }


    private void DeanOfficesMenu()
    {
        while (true)
        {
            PrintHeader("ДЕКАНАТИ");
            Console.WriteLine("1. Список деканатів");
            Console.WriteLine("2. Додати деканат");
            Console.WriteLine("3. Зареєструвати студента в деканаті");
            Console.WriteLine("4. Боржники деканату");
            Console.WriteLine("5. Відновити терпіння деканату (новий семестр)");
            Console.WriteLine("0. Назад");

            switch (ReadInt("Ваш вибір", 0, 5))
            {
                case 1: Safe(ListDeanOffices); break;
                case 2: Safe(AddDeanOffice); break;
                case 3: Safe(RegisterStudent); break;
                case 4: Safe(ShowDebtors); break;
                case 5: Safe(RestorePatience); break;
                case 0: return;
            }
        }
    }

    private void ListDeanOffices()
    {
        PrintHeader("ДЕКАНАТИ");
        if (_deanOffices.Count == 0)
        {
            PrintWarning("Деканатів ще немає.");
            return;
        }

        foreach (DeanOffice office in _deanOffices)
        {
            Console.WriteLine(office.PrintToDisplay());
        }
    }

    private void AddDeanOffice()
    {
        PrintHeader("НОВИЙ ДЕКАНАТ");
        string faculty = ReadText("Факультет: ");
        string dean = ReadText("Декан (ПІБ): ");
        int strictness = ReadInt("Суворість", DeanOffice.MinStrictness, DeanOffice.MaxStrictness);

        DeanOffice office = new(faculty, dean, strictness);
        _deanOffices.Add(office);
        Watch(office);
        PrintSuccess($"Додано: {office.PrintToDisplay()}");
    }

    private void RegisterStudent()
    {
        DeanOffice? office = ChooseDeanOffice();
        Student? student = office is null ? null : ChooseStudent(_students);
        if (office is null || student is null)
        {
            return;
        }

        if (office.RegisterStudent(student))
        {
            PrintSuccess($"{student.GetFullName()} зареєстровано в деканаті «{office.Faculty}».");
        }
        else
        {
            PrintWarning("Студента вже зареєстровано в цьому деканаті.");
        }
    }

    private void ShowDebtors()
    {
        DeanOffice? office = ChooseDeanOffice();
        if (office is null)
        {
            return;
        }

        List<Student> debtors = office.GetDebtors();
        PrintHeader($"БОРЖНИКИ «{office.Faculty}»: {debtors.Count}");
        foreach (Student student in debtors.Order())
        {
            Console.WriteLine(student.PrintToDisplay());
        }
    }

    private void RestorePatience()
    {
        DeanOffice? office = ChooseDeanOffice();
        if (office is null)
        {
            return;
        }

        office.RestorePatience();
        PrintSuccess($"Терпіння відновлено: {office.PrintToDisplay()}");
    }


    private void NegotiationsMenu()
    {
        while (true)
        {
            PrintHeader("ПЕРЕГОВОРИ");
            Console.WriteLine("1. Усі переговори");
            Console.WriteLine("2. Переговори за статусом");
            Console.WriteLine("3. Відкрити переговори");
            Console.WriteLine("4. Почати переговори");
            Console.WriteLine("5. Подати відмазку (раунд переговорів)");
            Console.WriteLine("6. Скасувати переговори");
            Console.WriteLine("7. Деталі переговорів");
            Console.WriteLine("0. Назад");

            switch (ReadInt("Ваш вибір", 0, 7))
            {
                case 1: Safe(ListNegotiations); break;
                case 2: Safe(ListNegotiationsByStatus); break;
                case 3: Safe(OpenNegotiation); break;
                case 4: Safe(StartNegotiation); break;
                case 5: Safe(PresentExcuse); break;
                case 6: Safe(CancelNegotiation); break;
                case 7: Safe(ShowNegotiationDetails); break;
                case 0: return;
            }
        }
    }

    private void ListNegotiations()
    {
        PrintHeader("УСІ ПЕРЕГОВОРИ");
        bool any = false;

        foreach (Negotiation negotiation in _department)
        {
            Console.WriteLine(negotiation.PrintToDisplay());
            any = true;
        }

        if (!any)
        {
            PrintWarning("Переговорів ще не було.");
        }
    }

    private void ListNegotiationsByStatus()
    {
        NegotiationStatus status = ReadEnum<NegotiationStatus>("Статус:");
        List<Negotiation> found = _department.GetNegotiationsByStatus(status);
        PrintHeader($"ПЕРЕГОВОРИ [{status}]: {found.Count}");
        foreach (Negotiation negotiation in found)
        {
            Console.WriteLine(negotiation.PrintToDisplay());
        }
    }

    private void OpenNegotiation()
    {
        PrintHeader("ВІДКРИТТЯ ПЕРЕГОВОРІВ");
        ExcuseDiplomat? diplomat = ChooseDiplomat();
        if (diplomat is null)
        {
            return;
        }

        Student? student = ChooseStudent(_department.Clients, "Клієнти департаменту:");
        if (student is null)
        {
            return;
        }

        List<DeanOffice> offices = _deanOffices.Where(o => o.IsRegistered(student)).ToList();
        DeanOffice? office = Choose("Деканати, де зареєстровано студента:", offices, o => o.PrintToDisplay());
        if (office is null)
        {
            return;
        }

        List<AcademicDebt> available = student.GetOpenDebts().Where(d => d.CanBeExtended).ToList();
        if (available.Count == 0)
        {
            PrintWarning("У студента немає «хвостів», які можна продовжити.");
            return;
        }

        Console.WriteLine("«Хвости», які можна винести на переговори:");
        for (int i = 0; i < available.Count; i++)
        {
            Console.WriteLine($"  {i + 1}. {available[i].PrintToDisplay()}");
        }

        List<AcademicDebt> selected = new();
        bool all = ReadYesNo("Винести всі «хвости»?");
        if (all)
        {
            selected.AddRange(available);
        }
        else
        {
            string line = ReadText("Номери через кому (наприклад, 1,3): ");
            foreach (string part in line.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (int.TryParse(part, out int number) && number >= 1 && number <= available.Count)
                {
                    AcademicDebt debt = available[number - 1];
                    if (!selected.Contains(debt))
                    {
                        selected.Add(debt);
                    }
                }
                else
                {
                    PrintWarning($"Номер «{part}» пропущено.");
                }
            }
        }

        Negotiation negotiation = _department.OpenNegotiation(diplomat.Id, office, student, selected);
        Watch(negotiation);
        PrintSuccess($"Відкрито: {negotiation.PrintToDisplay()}");
    }

    private void StartNegotiation()
    {
        Negotiation? negotiation = ChooseNegotiation(NegotiationStatus.Planned);
        if (negotiation is null)
        {
            return;
        }

        negotiation.Start();
        PrintSuccess($"Переговори #{negotiation.Id} розпочато. Опір деканату: {negotiation.DeanOffice.ResistanceLevel}.");
    }

    private void PresentExcuse()
    {
        Negotiation? negotiation = ChooseNegotiation(NegotiationStatus.InProgress);
        if (negotiation is null)
        {
            return;
        }

        ExcuseDiplomat diplomat = negotiation.Diplomat;
        List<Excuse> candidates = diplomat.FindExcuses(e => !negotiation.UsedExcuses.Contains(e))
            .OrderDescending()
            .ToList();

        Excuse? excuse = Choose($"Відмазки дипломата {diplomat.GetFullName()} (ще не подані):", candidates,
            e => $"{e.PrintToDisplay()} → сила {diplomat.CalculatePersuasionPower(e)}");
        if (excuse is null)
        {
            return;
        }

        bool success = negotiation.PresentExcuse(excuse);
        if (success)
        {
            PrintSuccess($"Деканат переконано! «Хвости» продовжено на {Negotiation.ExtensionDays} днів.");
            foreach (AcademicDebt debt in negotiation.Debts)
            {
                Console.WriteLine($"    • {debt.PrintToDisplay()}");
            }

            if (diplomat.IsEligibleForPromotion)
            {
                PrintSuccess($"{diplomat.GetFullName()}: можна підвищити в ранзі!");
            }
        }
        else if (negotiation.Status == NegotiationStatus.Failed)
        {
            PrintFailure("Переговори провалено — «хвости» повернулися до попереднього стану.");
        }
        else
        {
            PrintWarning($"Деканат не повірив. Терпіння {negotiation.DeanOffice.Patience}, новий опір {negotiation.DeanOffice.ResistanceLevel}.");
        }
    }

    private void CancelNegotiation()
    {
        List<Negotiation> active = _department.Where(n => n.IsActive).ToList();
        Negotiation? negotiation = Choose("Незавершені переговори:", active, n => n.PrintToDisplay());
        if (negotiation is null)
        {
            return;
        }

        negotiation.Cancel();
        PrintSuccess($"Переговори #{negotiation.Id} скасовано.");
    }

    private void ShowNegotiationDetails()
    {
        Negotiation? negotiation = Choose("Переговори:", _department.Negotiations, n => n.PrintToDisplay());
        if (negotiation is null)
        {
            return;
        }

        PrintHeader($"ПЕРЕГОВОРИ #{negotiation.Id}");
        Console.WriteLine(negotiation.PrintToDisplay());
        Console.WriteLine(negotiation.DeanOffice.PrintToDisplay());
        Console.WriteLine("«Хвости»:");
        foreach (AcademicDebt debt in negotiation.Debts)
        {
            Console.WriteLine($"    • {debt.PrintToDisplay()}");
        }

        Console.WriteLine("Подані відмазки:");
        if (negotiation.UsedExcuses.Count == 0)
        {
            Console.WriteLine("    (ще жодної)");
        }

        foreach (Excuse excuse in negotiation.UsedExcuses)
        {
            Console.WriteLine($"    • {excuse.PrintToDisplay()}");
        }
    }


    private void ShowStatistics()
    {
        PrintHeader("СТАТИСТИКА");
        Console.WriteLine($"Переговорів усього: {_department.Negotiations.Count}");
        foreach (NegotiationStatus status in Enum.GetValues<NegotiationStatus>())
        {
            Console.WriteLine($"  {status}: {_department.GetNegotiationsByStatus(status).Count}");
        }

        Console.WriteLine($"Успішність завершених переговорів: {_department.GetSuccessRate():0.#} %");

        ExcuseDiplomat? best = _department.FindBestDiplomat();
        Console.WriteLine(best is null ? "Найкращий дипломат: —" : $"Найкращий дипломат: {best.PrintToDisplay()}");

        Console.WriteLine("Рейтинг дипломатів (IComparer<ExcuseDiplomat>):");
        int place = 1;
        foreach (ExcuseDiplomat diplomat in _department.GetDiplomatRanking())
        {
            Console.WriteLine($"  {place++}. {diplomat.GetFullName()} — успіхів {diplomat.SuccessfulNegotiations}, харизма {diplomat.Charisma}, {diplomat.Rank}");
        }

        Console.WriteLine("Дипломати за харизмою (Comparison<ExcuseDiplomat>):");
        place = 1;
        foreach (ExcuseDiplomat diplomat in _department.GetDiplomatRanking((x, y) => y.Charisma.CompareTo(x.Charisma)))
        {
            Console.WriteLine($"  {place++}. {diplomat.GetFullName()} — харизма {diplomat.Charisma}");
        }

        List<Student> atRisk = _students.Where(s => s.IsAtRiskOfExpulsion).Order().ToList();
        Console.WriteLine($"Під загрозою відрахування: {atRisk.Count}");
        foreach (Student student in atRisk)
        {
            Console.WriteLine($"  • {student.GetFullName()}, відкритих «хвостів»: {student.OpenDebtsCount}");
        }
    }


    private void DemonstratePolymorphism()
    {
        PrintHeader("ДЕМОНСТРАЦІЯ ПОЛІМОРФІЗМУ");

        List<Person> people = new();
        people.AddRange(_department.Diplomats);
        people.AddRange(_students);
        if (people.Count == 0)
        {
            PrintWarning("Немає ні дипломатів, ні студентів. Спершу завантажте демонстраційні дані (пункт 8).");
            return;
        }

        people.Sort();
        Console.WriteLine("1) List<Person>, відсортований за IComparable<Person>; для кожного — Role, CharismaFactor і перевизначений PrintToDisplay():");
        foreach (Person person in people)
        {
            Console.WriteLine($"   [{person.GetType().Name}] Role = {person.Role}, CharismaFactor = {person.CharismaFactor:0.##}");
            Console.WriteLine($"   {person.PrintToDisplay().Replace(Environment.NewLine, Environment.NewLine + "   ")}");
        }

        ExcuseDiplomat? owner = _department.Diplomats.FirstOrDefault(d => d.Excuses.Count > 0);
        Excuse? excuse = owner?.GetBestExcuse() ?? owner?.Excuses[0];
        if (owner is null || excuse is null)
        {
            PrintWarning("Для другої частини демонстрації потрібен дипломат з відмазкою.");
            return;
        }

        Console.WriteLine();
        Console.WriteLine($"2) IConvincing: сила переконання з відмазкою «{excuse.Text}» (віра {excuse.Credibility} %) дипломата {owner.GetFullName()}:");
        foreach (IConvincing convincing in people)
        {
            string name = ((IPerson)convincing).GetFullName();
            try
            {
                Console.WriteLine($"   {name,-25} → {convincing.CalculatePersuasionPower(excuse)}");
            }
            catch (ArgumentException ex)
            {
                Console.WriteLine($"   {name,-25} → відмова: {CleanMessage(ex)}");
            }
        }

        Console.WriteLine();
        Console.WriteLine("3) IPrintable: різні класи, один виклик PrintToDisplay():");
        List<IPrintable> printables = new() { _department, owner, excuse };
        printables.AddRange(_deanOffices.Take(1));
        printables.AddRange(_department.Negotiations.Take(1));
        foreach (IPrintable printable in printables)
        {
            Console.WriteLine($"   [{printable.GetType().Name}] {printable.PrintToDisplay()}");
        }
    }


    private void LoadDemoData()
    {
        if (_department.Diplomats.Count > 0 || _students.Count > 0 || _deanOffices.Count > 0)
        {
            if (!ReadYesNo("Дані вже є. Додати демонстраційні дані до наявних?"))
            {
                return;
            }
        }

        DeanOffice fpib = new("Факультет програмної інженерії та бізнесу", "Строгий Петро Іванович", 8);
        DeanOffice engines = new("Факультет авіаційних двигунів", "Лагідна Олена Миколаївна", 3);
        _deanOffices.Add(fpib);
        _deanOffices.Add(engines);
        Watch(fpib);
        Watch(engines);

        ExcuseDiplomat ostap = new(_nextDiplomatId++, "Остап", "Бендеренко", DiplomatRank.Ambassador, 90);
        ExcuseDiplomat iryna = new(_nextDiplomatId++, "Ірина", "Медова", DiplomatRank.Envoy, 60);
        ExcuseDiplomat marko = new(_nextDiplomatId++, "Марко", "Новачук", DiplomatRank.Intern, 40);
        foreach (ExcuseDiplomat diplomat in new[] { ostap, iryna, marko })
        {
            _department.HireDiplomat(diplomat);
            Watch(diplomat);
        }

        ostap.InventExcuse("Ноутбук згорів разом з лабораторною", ExcuseType.TechnicalFailure, 70);
        ostap.InventExcuse("Похорон двоюрідної бабусі", ExcuseType.FamilyCircumstances, 90);
        iryna.InventExcuse("Довідка з поліклініки", ExcuseType.Illness, 72);
        iryna.InventExcuse("Переплутав аудиторію", ExcuseType.Bureaucracy, 20);
        marko.InventExcuse("Застряг у ліфті", ExcuseType.ForceMajeure, 70);
        marko.InventExcuse("Захворів кіт", ExcuseType.Illness, 50);
        marko.InventExcuse("Сайт не відкривався", ExcuseType.TechnicalFailure, 60);

        Student mykola = new("Микола", "Забувко", "621п", 2);
        Student olha = new("Ольга", "Відмінниця", "622п", 2, 70);
        Student taras = new("Тарас", "Прогульченко", "521", 3, 35);
        _students.AddRange(new[] { mykola, olha, taras });

        DateTime baseDate = DateTime.Today;
        mykola.AddDebt("Об'єктно-орієнтоване програмування", DebtType.Lab, baseDate.AddDays(7));
        mykola.AddDebt("Вища математика", DebtType.Exam, baseDate.AddDays(3));
        taras.AddDebt("Фізика", DebtType.Credit, baseDate.AddDays(-2));
        taras.AddDebt("Бази даних", DebtType.CourseWork, baseDate.AddDays(10));
        taras.AddDebt("Англійська мова", DebtType.Credit, baseDate.AddDays(5));

        foreach (Student student in _students)
        {
            fpib.RegisterStudent(student);
            foreach (AcademicDebt debt in student.Debts)
            {
                Watch(debt);
            }
        }

        engines.RegisterStudent(taras);
        _department.AcceptClient(mykola);
        _department.AcceptClient(taras);

        PrintSuccess("Завантажено: 2 деканати, 3 дипломати, 7 відмазок, 3 студенти, 5 «хвостів».");
        Console.WriteLine(_department.PrintToDisplay());
    }


    private void ShowJournal()
    {
        PrintHeader($"ЖУРНАЛ ПОДІЙ: {_journal.Count}");
        if (_journal.Count == 0)
        {
            PrintWarning("Подій ще не було.");
            return;
        }

        foreach (string entry in _journal)
        {
            Console.WriteLine(entry);
        }
    }

    private void Watch(DeanOffice office) => office.PatienceExhausted += OnPatienceExhausted;

    private void Watch(ExcuseDiplomat diplomat) => diplomat.Promoted += OnDiplomatPromoted;

    private void Watch(AcademicDebt debt) => debt.StatusChanged += OnDebtStatusChanged;

    private void Watch(Negotiation negotiation)
    {
        negotiation.RoundCompleted += OnRoundCompleted;
        negotiation.Finished += OnNegotiationFinished;
    }

    private void OnDebtStatusChanged(AcademicDebt debt, DebtStatus oldStatus, DebtStatus newStatus) =>
        Record($"«{debt.Subject}»: {oldStatus} → {newStatus}");

    private void OnRoundCompleted(object? sender, NegotiationRoundEventArgs e)
    {
        if (sender is Negotiation negotiation)
        {
            string sign = e.Convinced ? ">" : "≤";
            Record($"Переговори #{negotiation.Id}, раунд {e.RoundNumber}/{Negotiation.MaxRounds}: «{e.Excuse.Text}», сила {e.Power} {sign} опір {e.Resistance}");
        }
    }

    private void OnNegotiationFinished(object? sender, EventArgs e)
    {
        if (sender is Negotiation negotiation)
        {
            negotiation.RoundCompleted -= OnRoundCompleted;
            negotiation.Finished -= OnNegotiationFinished;
            Record($"Переговори #{negotiation.Id} завершено: {negotiation.Status}");
        }
    }

    private void OnPatienceExhausted(object? sender, EventArgs e)
    {
        if (sender is DeanOffice office)
        {
            Record($"Деканат «{office.Faculty}» вичерпав терпіння і переговорів не веде");
        }
    }

    private void OnDiplomatPromoted(object? sender, DiplomatPromotedEventArgs e)
    {
        if (sender is ExcuseDiplomat diplomat)
        {
            Record($"{diplomat.GetFullName()} підвищено: {e.OldRank} → {e.NewRank}");
        }
    }

    private void Record(string message)
    {
        _journal.Add($"[{DateTime.Now:HH:mm:ss}] {message}");
        PrintEvent(message);
    }

    private static string ReadName(string prompt) =>
        ReadValid(prompt, Person.IsValidName, "лише літери, допускаються дефіс і апостроф.");

    private ExcuseDiplomat? ChooseDiplomat() =>
        Choose("Дипломати:", _department.Diplomats, d => d.PrintToDisplay());

    private static Student? ChooseStudent(IReadOnlyList<Student> students, string title = "Студенти:") =>
        Choose(title, students.Order().ToList(), s => $"{s.GetFullName()}, {s.GetStatus()}");

    private DeanOffice? ChooseDeanOffice() =>
        Choose("Деканати:", _deanOffices, o => o.PrintToDisplay());

    private Negotiation? ChooseNegotiation(NegotiationStatus status) =>
        Choose($"Переговори [{status}]:", _department.GetNegotiationsByStatus(status), n => n.PrintToDisplay());

    internal static void Safe(Action action)
    {
        try
        {
            action();
        }
        catch (ArgumentException ex)
        {
            PrintError(CleanMessage(ex));
        }
        catch (InvalidOperationException ex)
        {
            PrintError(CleanMessage(ex));
        }
    }
}
