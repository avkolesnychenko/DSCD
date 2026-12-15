using System.Globalization;
using SessionDiplomacyApp.Enums;
using SessionDiplomacyApp.Events;
using SessionDiplomacyApp.Game;
using SessionDiplomacyApp.Models;
using static SessionDiplomacyApp.UI.ConsoleInput;

namespace SessionDiplomacyApp.UI;

public class GameMode
{
    private readonly GameSession _game;

    public GameMode(GameSession game)
    {
        _game = game ?? throw new ArgumentNullException(nameof(game));
    }

    public void Run()
    {
        PrintHeader("ІГРОВИЙ РЕЖИМ");
        Console.WriteLine("Ви — начальник Департаменту сесійної кризової дипломатії.");
        Console.WriteLine($"Сесія триває {GameSession.SessionDays} днів. Рятуйте студентів від відрахування, не збанкрутуйте і бережіть репутацію.");
        Console.WriteLine("Пункт «Правила гри» в меню пояснює все детально.");

        _game.Notified += OnNotified;
        try
        {
            PlayDays();
        }
        finally
        {
            _game.Notified -= OnNotified;
        }

        ShowSummary();
    }

    private void PlayDays()
    {
        while (!_game.IsOver)
        {
            PrintStatus();
            Console.WriteLine("1. Черга студентів — прийняти клієнта       [1 дія]");
            Console.WriteLine("2. Ринок дипломатів — найняти               [1 дія]");
            Console.WriteLine("3. Вигадати відмазку                         [1 дія]");
            Console.WriteLine("4. Провести переговори з деканатом           [1 дія]");
            Console.WriteLine("5. Команда: дипломати, підвищення, арсенал");
            Console.WriteLine("6. Мої клієнти та їхні «хвости»");
            Console.WriteLine("7. Правила гри");
            Console.WriteLine("8. Завершити день");
            Console.WriteLine("0. Здатися і вийти");

            switch (ReadInt("Ваш вибір", 0, 8))
            {
                case 1: DebugMode.Safe(AcceptClient); break;
                case 2: DebugMode.Safe(HireDiplomat); break;
                case 3: DebugMode.Safe(InventExcuse); break;
                case 4: DebugMode.Safe(Negotiate); break;
                case 5: DebugMode.Safe(ManageTeam); break;
                case 6: ShowClients(); break;
                case 7: ShowRules(); break;
                case 8: EndDay(); break;
                case 0:
                    if (ReadYesNo("Точно здатися? Результат буде підбито зараз"))
                    {
                        _game.Surrender();
                    }

                    break;
            }
        }
    }

    private static void OnNotified(string message) => Console.WriteLine($"• {message}");


    private void PrintStatus()
    {
        DeanOffice dean = _game.DeanOffice;
        PrintHeader($"ДЕНЬ {_game.Day}/{GameSession.SessionDays} · {_game.Today.ToString(DateFormat, CultureInfo.InvariantCulture)}");
        Console.WriteLine($"Бюджет: {_game.Money} грн (зарплати −{_game.DailySalaries}/день) | Репутація: {_game.Reputation}/{GameSession.MaxReputation} | Дій: {_game.ActionsLeft}/{GameSession.ActionsPerDay}");
        Console.WriteLine($"Деканат: суворість {dean.Strictness}, терпіння {dean.Patience}, опір {dean.ResistanceLevel}");
        Console.WriteLine($"Клієнтів: {_game.Department.Clients.Count}, у черзі: {_game.Queue.Count}, дипломатів: {_game.Department.Diplomats.Count}");

        List<string> urgent = _game.Department.Clients
            .SelectMany(c => c.FindDebts(d => d.Status != DebtStatus.Closed && d.Deadline <= _game.Today)
                .Select(d => (Client: c, Debt: d)))
            .Select(x => $"{x.Client.GetFullName()}: «{x.Debt.Subject}»")
            .ToList();
        if (urgent.Count > 0)
        {
            PrintWarning($"Дедлайн сьогодні (завтра — відрахування!): {string.Join("; ", urgent)}");
        }
    }

    private void ShowRules()
    {
        PrintHeader("ПРАВИЛА ГРИ");
        Console.WriteLine($"• Щодня у вас {GameSession.ActionsPerDay} дії. Прийняти клієнта, найняти дипломата, вигадати відмазку і провести переговори — по 1 дії.");
        Console.WriteLine($"• Клієнт платить аванс {GameSession.ClientAdvance} грн. Хто не прийнятий до кінця дня — іде геть.");
        Console.WriteLine("• Якщо дедлайн «хвоста» минув, а його не закрито, студента ВІДРАХОВУЮТЬ.");
        Console.WriteLine($"• Успішні переговори продовжують усі обрані «хвости» на {Negotiation.ExtensionDays} днів і приносять {GameSession.FeePerSeverity} грн × вагу «хвостів»");
        Console.WriteLine("  (лабораторна 1, залік 2, курсова 3, іспит 4). Кожен «хвіст» продовжують не більше 2 разів.");
        Console.WriteLine($"• Переговори: до {Negotiation.MaxRounds} раундів. Сила = ⌊харизма × множник + віра відмазки × 0,5⌋ має бути БІЛЬШОЮ за опір.");
        Console.WriteLine($"  Кожна невдача: терпіння деканату −{Negotiation.PatienceLossPerFailure}, опір зростає. Відмазка після використання втрачає 15 % віри.");
        Console.WriteLine($"• Уночі студенти самі пробують закрити «хвости»: продовжений — шанс {GameSession.SelfCloseChanceExtended:P0}, звичайний — {GameSession.SelfCloseChanceOpen:P0}.");
        Console.WriteLine("  Студент без «хвостів» іде з подякою (+репутація).");
        Console.WriteLine($"• Щоночі деканат відновлює {GameSession.PatienceRecoveryPerDay} терпіння, а кожні 3 дні стає суворішим.");
        Console.WriteLine("• Щоранку платите зарплати. Бюджет < 0 — банкрутство, репутація 0 — департамент закривають.");
        Console.WriteLine("• Дипломата можна підвищити (без витрати дії) після 5 × ранг успіхів: множник і ліміт арсеналу ростуть, але й зарплата теж.");
        Console.WriteLine("• Рахунок: бюджет + репутація × 10 + врятовані × 100 + закриті «хвости» × 20 − відраховані × 50.");
    }


    private void AcceptClient()
    {
        Student? student = Choose("Сьогодні по допомогу прийшли:", _game.Queue, DescribeStudentWithDebts);
        if (student is null)
        {
            return;
        }

        _game.AcceptClient(student);
        PrintSuccess($"{student.GetFullName()} — ваш клієнт. Аванс +{GameSession.ClientAdvance} грн.");
    }

    private void HireDiplomat()
    {
        HireCandidate? candidate = Choose("Кандидати на сьогодні:", _game.HireMarket,
            c => $"{c.Diplomat.GetFullName()} — {c.Diplomat.Rank}, харизма {c.Diplomat.Charisma}, " +
                 $"арсенал до {c.Diplomat.ExcuseLimit?.ToString() ?? "∞"} | ціна {c.Cost} грн, зарплата {c.DailySalary}/день");
        if (candidate is null)
        {
            return;
        }

        ExcuseDiplomat diplomat = _game.Hire(candidate);
        PrintSuccess($"Найнято: {diplomat.GetFullName()} ({diplomat.Rank}). Арсенал порожній — вигадайте йому відмазки.");
    }

    private void InventExcuse()
    {
        ExcuseDiplomat? diplomat = ChooseDiplomat();
        if (diplomat is null)
        {
            return;
        }

        IReadOnlyList<ExcuseOffer> offers = _game.GetExcuseOffers(diplomat);
        ExcuseOffer? offer = Choose($"Ідеї {diplomat.GetFullName()} на сьогодні:", offers,
            o => $"[{o.Type}] {o.Text} (віра {o.Credibility} %)");
        if (offer is null)
        {
            return;
        }

        Excuse excuse = _game.InventExcuse(diplomat, offer);
        PrintSuccess($"До арсеналу додано: {excuse.PrintToDisplay()}");
    }

    private void Negotiate()
    {
        if (_game.ActionsLeft == 0)
        {
            PrintWarning("Дії на сьогодні вичерпано — завершіть день.");
            return;
        }

        List<ExcuseDiplomat> ready = _game.Department.Diplomats.Where(d => d.FindExcuses(e => !e.IsWornOut).Count > 0).ToList();
        ExcuseDiplomat? diplomat = Choose("Хто піде до деканату (лише дипломати з придатними відмазками):", ready, DescribeDiplomat);
        if (diplomat is null)
        {
            return;
        }

        List<Student> clients = _game.Department.Clients
            .Where(c => c.GetOpenDebts().Any(d => d.CanBeExtended))
            .OrderBy(c => c.GetOpenDebts().Min(d => d.Deadline))
            .ToList();
        Student? student = Choose("За кого просимо (спершу найтерміновіші):", clients, DescribeStudentWithDebts);
        if (student is null)
        {
            return;
        }

        List<AcademicDebt> debts = ChooseDebts(student);
        if (debts.Count == 0)
        {
            return;
        }

        Negotiation negotiation = _game.BeginNegotiation(diplomat, student, debts);
        Console.WriteLine($"Переговори #{negotiation.Id} почались. Гонорар у разі успіху: {GameSession.FeeFor(negotiation)} грн.");

        negotiation.RoundCompleted += OnRoundCompleted;
        try
        {
            PlayRounds(negotiation, diplomat);
        }
        finally
        {
            negotiation.RoundCompleted -= OnRoundCompleted;
        }
    }

    private static void OnRoundCompleted(object? sender, NegotiationRoundEventArgs e)
    {
        if (e.Convinced)
        {
            PrintSuccess($"Сила {e.Power} > опір {e.Resistance}. Деканат переконано! «Хвости» продовжено на {Negotiation.ExtensionDays} днів.");
        }
        else
        {
            PrintWarning($"Сила {e.Power} ≤ опір {e.Resistance}. Деканат не повірив і став менш терплячим.");
        }
    }

    private void PlayRounds(Negotiation negotiation, ExcuseDiplomat diplomat)
    {
        while (negotiation.Status == NegotiationStatus.InProgress)
        {
            DeanOffice dean = _game.DeanOffice;
            Console.WriteLine();
            Console.WriteLine($"Раунд {negotiation.RoundsCount + 1}/{Negotiation.MaxRounds} · опір деканату {dean.ResistanceLevel} (терпіння {dean.Patience})");

            List<Excuse> available = diplomat.FindExcuses(e => !negotiation.UsedExcuses.Contains(e)).OrderDescending().ToList();
            Excuse? excuse = Choose("Яку відмазку подати (0 — відступити):", available,
                e => $"{e.PrintToDisplay()} → сила {diplomat.CalculatePersuasionPower(e)}" +
                     (diplomat.CalculatePersuasionPower(e) > dean.ResistanceLevel ? "  ✓ має спрацювати" : string.Empty));
            if (excuse is null)
            {
                _game.Abandon(negotiation);
                PrintWarning($"Ви відступили. Репутація −{GameSession.ReputationForAbandon}.");
                return;
            }

            bool convinced = _game.PlayRound(negotiation, excuse);

            if (convinced)
            {
                Console.WriteLine($"Гонорар +{GameSession.FeeFor(negotiation)} грн, репутація +{GameSession.ReputationForWin}.");
                if (diplomat.IsEligibleForPromotion)
                {
                    PrintSuccess($"{diplomat.GetFullName()} може отримати підвищення (меню «Команда»).");
                }
            }
            else if (negotiation.Status == NegotiationStatus.Failed)
            {
                PrintFailure($"Переговори провалено. Репутація −{GameSession.ReputationForLoss}.");
            }
        }
    }

    private void ManageTeam()
    {
        while (true)
        {
            PrintHeader("КОМАНДА");
            foreach (ExcuseDiplomat diplomat in _game.Department.Diplomats)
            {
                Console.WriteLine($"{DescribeDiplomat(diplomat)}, зарплата {GameSession.SalaryOf(diplomat.Rank)}/день");
                foreach (Excuse excuse in diplomat.Excuses.OrderDescending())
                {
                    Console.WriteLine($"    • {excuse.PrintToDisplay()}");
                }
            }

            Console.WriteLine();
            Console.WriteLine("1. Підвищити дипломата (без витрати дії)");
            Console.WriteLine("2. Прибрати відмазку з арсеналу (звільнити місце)");
            Console.WriteLine("0. Назад");

            switch (ReadInt("Ваш вибір", 0, 2))
            {
                case 1:
                    DebugMode.Safe(() =>
                    {
                        ExcuseDiplomat? diplomat = ChooseDiplomat();
                        if (diplomat is null)
                        {
                            return;
                        }

                        _game.Promote(diplomat);
                    });
                    break;
                case 2:
                    DebugMode.Safe(() =>
                    {
                        ExcuseDiplomat? diplomat = ChooseDiplomat();
                        Excuse? excuse = diplomat is null ? null : Choose("Відмазки:", diplomat.Excuses, e => e.PrintToDisplay());
                        if (diplomat is null || excuse is null)
                        {
                            return;
                        }

                        diplomat.RemoveExcuse(excuse.Text);
                        PrintSuccess($"Відмазку «{excuse.Text}» прибрано.");
                    });
                    break;
                case 0:
                    return;
            }
        }
    }

    private void ShowClients()
    {
        PrintHeader("КЛІЄНТИ");
        if (_game.Department.Clients.Count == 0)
        {
            PrintWarning("Клієнтів поки немає — загляньте в чергу студентів.");
            return;
        }

        foreach (Student client in _game.Department.Clients.Order())
        {
            Console.WriteLine(DescribeStudentWithDebts(client));
        }
    }

    private void EndDay()
    {
        if (_game.ActionsLeft > 0 && !ReadYesNo($"Залишилось дій: {_game.ActionsLeft}. Все одно завершити день?"))
        {
            return;
        }

        PrintHeader($"НІЧ ПІСЛЯ {_game.Day}-ГО ДНЯ");
        _game.EndDay();
    }

    private void ShowSummary()
    {
        string reason = _game.OverReason switch
        {
            GameOverReason.SessionFinished => "Сесію завершено!",
            GameOverReason.Bankrupt => "Департамент збанкрутував.",
            GameOverReason.ReputationLost => "Репутацію втрачено — департамент закрито.",
            GameOverReason.Surrendered => "Ви здалися.",
            _ => "Гру завершено."
        };

        int score = _game.Score;
        string title = score switch
        {
            >= 2500 => "Легенда деканату",
            >= 1500 => "Досвідчений посол відмазок",
            >= 800 => "Перспективний аташе",
            _ => "Стажер на випробувальному терміні"
        };

        PrintHeader("ПІДСУМКИ");
        Console.WriteLine(reason);
        Console.WriteLine($"Днів відпрацьовано: {_game.Day}/{GameSession.SessionDays}");
        Console.WriteLine($"Бюджет: {_game.Money} грн, репутація: {_game.Reputation}");
        Console.WriteLine($"Врятовано студентів: {_game.StudentsSaved}, відраховано: {_game.StudentsExpelled}, закрито «хвостів»: {_game.DebtsClosed}");
        Console.WriteLine($"Переговори: виграно {_game.NegotiationsWon}, програно {_game.NegotiationsLost}");
        Console.WriteLine($"Рахунок: {score} — «{title}»");
    }


    private ExcuseDiplomat? ChooseDiplomat() =>
        Choose("Дипломати:", _game.Department.Diplomats, DescribeDiplomat);

    private static string DescribeDiplomat(ExcuseDiplomat d) =>
        $"{d.GetFullName()} — {d.Rank}, харизма {d.Charisma}, успіхів {d.SuccessfulNegotiations}, " +
        $"відмазок {d.Excuses.Count}/{d.ExcuseLimit?.ToString() ?? "∞"}" +
        (d.IsEligibleForPromotion ? " ★ можна підвищити" : string.Empty);

    private string DescribeStudentWithDebts(Student s)
    {
        IEnumerable<string> debts = s.GetOpenDebts().Select(d =>
        {
            int daysLeft = (d.Deadline - _game.Today).Days;
            string left = daysLeft <= 0 ? "СЬОГОДНІ" : $"{daysLeft} дн.";
            string ext = d.ExtensionsCount > 0 ? $", продовжень {d.ExtensionsCount}/{AcademicDebt.MaxExtensions}" : string.Empty;
            return $"{d.Subject} [{d.Type}, вага {d.GetSeverity()}] — {left}{ext}";
        });

        return $"{s.GetFullName()} ({s.Group}, харизма {s.Charisma})" + Environment.NewLine +
               "       " + string.Join(Environment.NewLine + "       ", debts);
    }

    private List<AcademicDebt> ChooseDebts(Student student)
    {
        List<AcademicDebt> available = student.GetOpenDebts().Where(d => d.CanBeExtended).ToList();
        if (available.Count == 1)
        {
            return available;
        }

        Console.WriteLine("«Хвости», які можна винести на переговори:");
        for (int i = 0; i < available.Count; i++)
        {
            Console.WriteLine($"  {i + 1}. {available[i].Subject} [{available[i].Type}, вага {available[i].GetSeverity()}]");
        }

        if (ReadYesNo("Винести всі?"))
        {
            return available;
        }

        List<AcademicDebt> selected = new();
        string line = ReadText("Номери через кому (наприклад, 1,3): ");
        foreach (string part in line.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (int.TryParse(part, out int n) && n >= 1 && n <= available.Count && !selected.Contains(available[n - 1]))
            {
                selected.Add(available[n - 1]);
            }
        }

        if (selected.Count == 0)
        {
            PrintWarning("Жодного «хвоста» не обрано.");
        }

        return selected;
    }
}
