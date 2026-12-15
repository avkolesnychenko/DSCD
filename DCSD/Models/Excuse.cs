using SessionDiplomacyApp.Enums;
using SessionDiplomacyApp.Interfaces;

namespace SessionDiplomacyApp.Models;

public class Excuse : IPrintable, IComparable<Excuse>
{
    public const int CredibilityLossPerUse = 15;

    public const int WornOutUses = 3;

    public const int MaxTextLength = 200;

    public const int MinCredibility = 1;

    public const int MaxCredibility = 100;

    internal Excuse(string text, ExcuseType type, int credibility)
    {
        Text = ValidateText(text);

        if (!Enum.IsDefined(type))
        {
            throw new ArgumentOutOfRangeException(nameof(type), type, "Невідомий тип відмазки.");
        }

        if (credibility < MinCredibility || credibility > MaxCredibility)
        {
            throw new ArgumentOutOfRangeException(nameof(credibility), credibility,
                $"Правдоподібність має бути в межах {MinCredibility}–{MaxCredibility} %.");
        }

        Type = type;
        Credibility = credibility;
    }

    public string Text { get; }

    public ExcuseType Type { get; }

    public int Credibility { get; private set; }

    public int TimesUsed { get; private set; }

    public bool IsWornOut => TimesUsed >= WornOutUses;

    internal void Use()
    {
        TimesUsed++;
        Credibility = Math.Max(MinCredibility, Credibility - CredibilityLossPerUse);
    }

    public int CompareTo(Excuse? other)
    {
        if (other is null)
        {
            return 1;
        }

        int byCredibility = Credibility.CompareTo(other.Credibility);
        return byCredibility != 0 ? byCredibility : other.TimesUsed.CompareTo(TimesUsed);
    }

    public string PrintToDisplay()
    {
        string text = $"[{Type}] {Text} (віра {Credibility} %)";
        return IsWornOut ? text + " — заїжджена" : text;
    }

    public override string ToString() => PrintToDisplay();

    internal static string ValidateText(string? text)
    {
        string trimmed = text?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            throw new ArgumentException("Текст відмазки не може бути порожнім.", nameof(text));
        }

        if (trimmed.Length > MaxTextLength)
        {
            throw new ArgumentException($"Текст відмазки не може бути довшим за {MaxTextLength} символів.", nameof(text));
        }

        return trimmed;
    }
}
