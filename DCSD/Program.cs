using System.Text;
using SessionDiplomacyApp.Game;
using SessionDiplomacyApp.Models;
using SessionDiplomacyApp.UI;
using static SessionDiplomacyApp.UI.ConsoleInput;

namespace SessionDiplomacyApp;

public static class Program
{
    public static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;

        DebugMode debugMode = new(new CrisisDiplomacyDepartment("Департамент сесійної кризової дипломатії"));

        Console.WriteLine("Ласкаво просимо до «Департаменту сесійної кризової дипломатії»!");

        try
        {
            while (true)
            {
                PrintHeader("ВИБІР РЕЖИМУ");
                Console.WriteLine("1. Ігровий режим — нова сесія (10 днів)");
                Console.WriteLine("2. Режим налагодження — ручне керування об'єктами");
                Console.WriteLine("0. Вихід");

                switch (ReadInt("Ваш вибір", 0, 2))
                {
                    case 1:
                        new GameMode(new GameSession()).Run();
                        break;
                    case 2:
                        debugMode.Run();
                        break;
                    case 0:
                        Console.WriteLine("До зустрічі! Хай сесія буде без «хвостів».");
                        return;
                }
            }
        }
        catch (EndOfInputException)
        {
            Console.WriteLine();
            Console.WriteLine("Введення завершено. Програму закрито.");
        }
    }
}
