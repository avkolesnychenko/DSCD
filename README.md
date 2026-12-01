# SessionDiplomacyApp — Проєкт (частина A)

Практична робота з дисципліни «Об'єктно-орієнтоване програмування».
Тема: **відношення між класами — асоціація, агрегація, композиція, реалізація**.

## Предметна область «Департамент сесійної кризової дипломатії»

Офіційна структура, де **Дипломат по відмазках** веде переговори з **Деканатом** щодо **«хвостів»**
студентів, використовуючи інтерфейс **IПереконливий**. Департамент наймає дипломатів, приймає
студентів-клієнтів і відкриває переговори. Дипломат вигадує власні відмазки й подає їх деканату
раунд за раундом: якщо сила переконання більша за опір деканату — «хвости» продовжуються на 14 днів,
інакше терпіння деканату падає, а опір росте. Після трьох невдалих раундів переговори провалено.

| Тип у коді | У предметній області | Призначення |
|---|---|---|
| `CrisisDiplomacyDepartment` | Департамент сесійної кризової дипломатії | дипломати, клієнти, переговори |
| `ExcuseDiplomat` | Дипломат_по_відмазках | веде переговори, вигадує відмазки |
| `Excuse` | Відмазка | текст, тип, правдоподібність |
| `DeanOffice` | Деканат | суворість, терпіння, опір переконанню |
| `Student` | Студент | клієнт департаменту з «хвостами» |
| `AcademicDebt` | Хвіст | академічна заборгованість |
| `Negotiation` | Переговори | раунди подання відмазок |
| `IConvincing` | IПереконливий | сила переконання, спроба переконати деканат |
| `IPerson`, `IPrintable` | — | людина; виведення на екран |
| `DiplomatRank`, `ExcuseType`, `DebtType`, `DebtStatus`, `NegotiationStatus` | — | перелічення |

## Відношення між класами

| Відношення | Де |
|---|---|
| Композиція | `CrisisDiplomacyDepartment ◆— Negotiation` (створює `OpenNegotiation`), `ExcuseDiplomat ◆— Excuse` (створює `InventExcuse`), `Student ◆— AcademicDebt` (створює `AddDebt`). Конструктори частин — `internal`. |
| Агрегація | `CrisisDiplomacyDepartment ◇— ExcuseDiplomat`, `CrisisDiplomacyDepartment ◇— Student`, `DeanOffice ◇— Student`, `Negotiation ◇— ExcuseDiplomat / DeanOffice / Student` |
| Асоціація | `Negotiation → AcademicDebt` (Debts), `Negotiation → Excuse` (UsedExcuses), властивості типів перелічень |
| Реалізація | `ExcuseDiplomat`, `Student` : `IPerson`, `IConvincing`; 7 класів : `IPrintable` |

## Структура рішення

```
SessionDiplomacyApp.slnx
├── SessionDiplomacyApp/          консольний проєкт (каркас)
│   ├── Enums/                    5 перелічень
│   ├── Interfaces/               IPerson, IConvincing, IPrintable
│   ├── Models/                   7 класів предметної області
│   └── Program.cs                приклад використання
└── SessionDiplomacyApp.Tests/    MSTest-проєкт: TestData.cs + 7 тест-класів
```

## Стан проєкту

Це **каркас** (етап проєктування): властивості, конструктори й методи містять заглушку
`throw new NotImplementedException();`. Unit-тести (134 тест-методи, 187 тест-кейсів) написано
заздалегідь за принципом TDD, тому зараз усі вони мають статус **Failed**.

## Запуск

Потрібен .NET 10 SDK (Visual Studio 2026).

```bash
dotnet build
dotnet test
```
