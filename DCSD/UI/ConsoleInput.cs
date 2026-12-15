using System.Globalization;

namespace SessionDiplomacyApp.UI;

public sealed class EndOfInputException : Exception
{
}

public static class ConsoleInput
{
    public const string DateFormat = "dd.MM.yyyy";

    public static string ReadLine(string prompt)
    {
        Console.Write(prompt);
        string? line = Console.ReadLine();
        if (line is null)
        {
            throw new EndOfInputException();
        }

        return line.Trim();
    }

    public static string ReadText(string prompt)
    {
        while (true)
        {
            string text = ReadLine(prompt);
            if (text.Length > 0)
            {
                return text;
            }

            PrintError("значення не може бути порожнім.");
        }
    }

    public static string ReadValid(string prompt, Func<string, bool> isValid, string errorMessage)
    {
        while (true)
        {
            string text = ReadLine(prompt);
            if (isValid(text))
            {
                return text;
            }

            PrintError(errorMessage);
        }
    }

    public static int ReadInt(string prompt, int min, int max)
    {
        while (true)
        {
            string text = ReadLine($"{prompt} [{min}–{max}]: ");
            if (int.TryParse(text, out int value) && value >= min && value <= max)
            {
                return value;
            }

            PrintError($"введіть ціле число від {min} до {max}.");
        }
    }

    public static DateTime ReadDate(string prompt, DateTime defaultValue)
    {
        while (true)
        {
            string text = ReadLine($"{prompt} ({DateFormat}, Enter — {defaultValue.ToString(DateFormat, CultureInfo.InvariantCulture)}): ");
            if (text.Length == 0)
            {
                return defaultValue;
            }

            if (DateTime.TryParseExact(text, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date))
            {
                return date;
            }

            PrintError($"дата має бути у форматі {DateFormat}.");
        }
    }

    public static bool ReadYesNo(string prompt)
    {
        while (true)
        {
            string text = ReadLine($"{prompt} (т/н): ").ToLowerInvariant();
            if (text is "т" or "так" or "y" or "yes")
            {
                return true;
            }

            if (text is "н" or "ні" or "n" or "no")
            {
                return false;
            }

            PrintError("введіть «т» або «н».");
        }
    }

    public static TEnum ReadEnum<TEnum>(string prompt) where TEnum : struct, Enum
    {
        TEnum[] values = Enum.GetValues<TEnum>();
        Console.WriteLine(prompt);
        for (int i = 0; i < values.Length; i++)
        {
            Console.WriteLine($"  {i + 1}. {values[i]}");
        }

        int choice = ReadInt("Ваш вибір", 1, values.Length);
        return values[choice - 1];
    }

    public static T? Choose<T>(string title, IReadOnlyList<T> items, Func<T, string> describe) where T : class
    {
        if (items.Count == 0)
        {
            PrintWarning($"{title.TrimEnd(':')}: список порожній.");
            return null;
        }

        Console.WriteLine(title);
        for (int i = 0; i < items.Count; i++)
        {
            Console.WriteLine($"  {i + 1}. {describe(items[i])}");
        }

        int choice = ReadInt("Номер (0 — скасувати)", 0, items.Count);
        return choice == 0 ? null : items[choice - 1];
    }

    public static void PrintHeader(string title)
    {
        Console.WriteLine();
        Console.WriteLine($"----- {title} -----");
    }

    public static void PrintSuccess(string message) => WriteColored($"✔ {message}", ConsoleColor.Green);

    public static void PrintWarning(string message) => WriteColored($"! {message}", ConsoleColor.Yellow);

    public static void PrintError(string message) => WriteColored($"✘ Помилка: {message}", ConsoleColor.Red);

    public static void PrintFailure(string message) => WriteColored($"✘ {message}", ConsoleColor.Red);

    public static void PrintEvent(string message) => WriteColored($"  ⚡ {message}", ConsoleColor.Cyan);

    public static string CleanMessage(Exception ex)
    {
        string message = ex.Message;
        int index = message.IndexOf(" (Parameter '", StringComparison.Ordinal);
        if (index < 0)
        {
            index = message.IndexOf(Environment.NewLine, StringComparison.Ordinal);
        }

        return index >= 0 ? message[..index] : message;
    }

    private static void WriteColored(string message, ConsoleColor color)
    {
        ConsoleColor previous = Console.ForegroundColor;
        Console.ForegroundColor = color;
        Console.WriteLine(message);
        Console.ForegroundColor = previous;
    }
}
